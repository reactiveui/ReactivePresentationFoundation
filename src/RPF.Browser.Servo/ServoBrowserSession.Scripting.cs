// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides owner-thread JavaScript evaluation.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>The maximum script or result byte count.</summary>
    private const int MaximumScriptBytes = 1_048_576;

    /// <summary>The maximum outstanding script count.</summary>
    private const int MaximumScriptRequests = 64;

    /// <summary>The fixed scripting packet size.</summary>
    private const uint ScriptPacketSize = 40;

    /// <summary>The status for an available mailbox result.</summary>
    private const int ScriptResultAvailable = 1;

    /// <summary>The status for a successful evaluation.</summary>
    private const int ScriptSuccess = 0;

    /// <summary>The status for an evaluation error.</summary>
    private const int ScriptError = 1;

    /// <summary>The status for an unsupported result.</summary>
    private const int ScriptUnsupported = 2;

    /// <summary>The status for an oversized result.</summary>
    private const int ScriptTooLarge = 3;

    /// <summary>The strict text codec.</summary>
    private static readonly UTF8Encoding ScriptEncoding = new(false, true);

    /// <summary>Stores requests accessed only on the owner thread.</summary>
    private readonly Dictionary<ulong, PendingScript> _scripts = new();

    /// <summary>The last issued request identifier.</summary>
    private ulong _scriptRequest;

    /// <summary>Evaluates JavaScript on the current document and returns a primitive value.</summary>
    /// <param name="script">The JavaScript to evaluate.</param>
    /// <returns>The primitive evaluation result.</returns>
    public Task<ServoScriptValue> EvaluateJavaScriptAsync(string script) => EvaluateJavaScriptAsync(script, CancellationToken.None);

    /// <summary>Evaluates JavaScript on the current document and returns a primitive value.</summary>
    /// <remarks>
    /// Call on the session owner thread and keep calling Pump to deliver results.
    /// Cancellation abandons result delivery and does not stop JavaScript execution.
    /// Accepted navigation invalidates pending evaluations.
    /// </remarks>
    /// <param name="script">Strict UTF-8 encodable JavaScript, at most 1 MiB; empty scripts and embedded NUL characters are permitted.</param>
    /// <param name="cancellationToken">Cancels result delivery.</param>
    /// <returns>The primitive evaluation result.</returns>
    /// <exception cref="ArgumentException">The script is too large or cannot be encoded as UTF-8.</exception>
    /// <exception cref="InvalidOperationException">Evaluation fails, the document changes, or the outstanding request limit is reached.</exception>
    /// <exception cref="NotSupportedException">The result is a composite value.</exception>
    /// <exception cref="InvalidDataException">The result exceeds the size limit or its packet is invalid.</exception>
    public Task<ServoScriptValue> EvaluateJavaScriptAsync(string script, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(script);
        VerifyAvailable();
        byte[] bytes;
        try
        {
            if (ScriptEncoding.GetByteCount(script) > MaximumScriptBytes)
            {
                throw new ArgumentException("The script exceeds 1 MiB of UTF-8.", nameof(script));
            }

            bytes = ScriptEncoding.GetBytes(script);
        }
        catch (EncoderFallbackException exception)
        {
            throw new ArgumentException("The script cannot be encoded as strict UTF-8.", nameof(script), exception);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<ServoScriptValue>(cancellationToken);
        }

        PruneCanceledScripts();
        if (_scripts.Count >= MaximumScriptRequests)
        {
            throw new InvalidOperationException("The session already has 64 outstanding script requests.");
        }

        checked
        {
            ++_scriptRequest;
        }

        var request = _scriptRequest;
        var pending = new PendingScript(cancellationToken);
        _scripts.Add(request, pending);
        try
        {
            BeginScript(_handle, request, bytes);
        }
        catch
        {
            if (_scripts.Remove(request))
            {
                pending.Dispose();
            }

            throw;
        }

        return pending.Completion.Task;
    }

    /// <summary>Starts an evaluation with a pinned UTF-8 buffer.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="request">The request identifier.</param>
    /// <param name="bytes">The script bytes.</param>
    private static unsafe void BeginScript(ulong handle, ulong request, byte[] bytes)
    {
        fixed (byte* pointer = bytes)
        {
            ThrowIfFailed(NativeMethods.Evaluate(handle, request, pointer, (nuint)bytes.Length));
        }
    }

    /// <summary>Checks the scripting packet header and payload bounds.</summary>
    /// <param name="status">The native mailbox status.</param>
    /// <param name="packet">The result packet.</param>
    /// <returns>Whether the packet can be consumed safely.</returns>
    private static bool IsScriptPacketValid(int status, in NativeScriptResult packet) =>
        status == ScriptResultAvailable &&
        Marshal.SizeOf<NativeScriptResult>() == ScriptPacketSize &&
        packet.Version == AbiVersion &&
        packet.Request != 0 &&
        IsScriptPayloadValid(packet);

    /// <summary>Checks the result kind, status and payload length.</summary>
    /// <param name="packet">The result packet.</param>
    /// <returns>Whether the payload satisfies the native contract.</returns>
    private static bool IsScriptPayloadValid(in NativeScriptResult packet) =>
        packet.Status is >= ScriptSuccess and <= ScriptTooLarge &&
        packet.Kind <= (uint)ServoScriptValueKind.Text &&
        packet.Boolean <= 1 &&
        packet.ByteLength <= MaximumScriptBytes &&
        (packet.Status != ScriptSuccess || packet.Kind == (uint)ServoScriptValueKind.Text || packet.ByteLength == 0);

    /// <summary>Retires requests whose cancellation completed on another thread.</summary>
    private void PruneCanceledScripts()
    {
        List<ulong>? canceled = null;
        foreach (var entry in _scripts)
        {
            if (entry.Value.Completion.Task.IsCanceled)
            {
                (canceled ??= []).Add(entry.Key);
            }
        }

        if (canceled is null)
        {
            return;
        }

        foreach (var request in canceled)
        {
            ThrowIfFailed(NativeMethods.AbandonScript(_handle, request));
            if (_scripts.Remove(request, out var pending))
            {
                pending.Dispose();
            }
        }
    }

    /// <summary>Drains and decodes the independent scripting mailbox.</summary>
    private void DrainScriptResults()
    {
        PruneCanceledScripts();
        while (true)
        {
            var status = NativeMethods.NextScript(_handle, AbiVersion, ScriptPacketSize, out var packet);
            ThrowIfFailed(status);
            if (status == 0)
            {
                return;
            }

            if (!IsScriptPacketValid(status, packet))
            {
                RejectScriptPacket(packet.Request);
            }

            CompleteScriptPacket(packet);
        }
    }

    /// <summary>Abandons and fails requests addressed by an invalid packet.</summary>
    /// <param name="request">The packet request, or zero for all requests.</param>
    private void RejectScriptPacket(ulong request)
    {
        var error = new InvalidDataException("The native adapter returned an invalid script packet.");
        if (request != 0)
        {
            ThrowIfFailed(NativeMethods.AbandonScript(_handle, request));
            FaultScript(request, error);
            throw error;
        }

        foreach (var entry in _scripts)
        {
            ThrowIfFailed(NativeMethods.AbandonScript(_handle, entry.Key));
            _ = entry.Value.Completion.TrySetException(error);
            entry.Value.Dispose();
        }

        _scripts.Clear();
        throw error;
    }

    /// <summary>Consumes and completes one validated result.</summary>
    /// <param name="packet">The validated packet.</param>
    private void CompleteScriptPacket(in NativeScriptResult packet)
    {
        string text;
        try
        {
            text = ReadScriptText(packet);
        }
        catch (DecoderFallbackException exception)
        {
            FaultScript(packet.Request, new InvalidDataException("The script result is not strict UTF-8.", exception));
            return;
        }
        catch (InvalidDataException exception)
        {
            ThrowIfFailed(NativeMethods.AbandonScript(_handle, packet.Request));
            FaultScript(packet.Request, exception);
            throw;
        }

        if (!_scripts.Remove(packet.Request, out var pending))
        {
            return;
        }

        pending.Dispose();
        if (packet.Status == ScriptSuccess)
        {
            _ = pending.Completion.TrySetResult(new((ServoScriptValueKind)packet.Kind, packet.Boolean == 1, packet.Number, text));
            return;
        }

        Exception error = packet.Status switch
        {
            ScriptError => new InvalidOperationException(text),
            ScriptUnsupported => new NotSupportedException(text),
            _ => new InvalidDataException(text),
        };
        _ = pending.Completion.TrySetException(error);
    }

    /// <summary>Fails and releases a managed request when present.</summary>
    /// <param name="request">The request identifier.</param>
    /// <param name="error">The failure to deliver.</param>
    private void FaultScript(ulong request, Exception error)
    {
        if (!_scripts.Remove(request, out var pending))
        {
            return;
        }

        _ = pending.Completion.TrySetException(error);
        pending.Dispose();
    }

    /// <summary>Copies and consumes the front result before decoding its text.</summary>
    /// <param name="packet">The validated result packet.</param>
    /// <returns>The decoded text.</returns>
    private unsafe string ReadScriptText(in NativeScriptResult packet)
    {
        var bytes = new byte[(int)packet.ByteLength];
        fixed (byte* pointer = bytes)
        {
            var status = NativeMethods.CopyScript(_handle, packet.Request, pointer, (nuint)bytes.Length, out var written);
            ThrowIfFailed(status);
            if (status != ScriptResultAvailable || written != (nuint)bytes.Length)
            {
                throw new InvalidDataException("The script result does not match its packet.");
            }
        }

        return ScriptEncoding.GetString(bytes);
    }

    /// <summary>Fails pending evaluations after an accepted document change.</summary>
    private void InvalidateScripts()
    {
        CancelPendingDialogs();
        foreach (var entry in _scripts)
        {
            ThrowIfFailed(NativeMethods.AbandonScript(_handle, entry.Key));
            _ = entry.Value.Completion.TrySetException(new InvalidOperationException("The document changed before JavaScript evaluation completed."));
            entry.Value.Dispose();
        }

        _scripts.Clear();
    }

    /// <summary>Completes requests after the native session successfully closes.</summary>
    private void CloseScripts()
    {
        foreach (var pending in _scripts.Values)
        {
            _ = pending.Completion.TrySetException(new ObjectDisposedException(nameof(ServoBrowserSession)));
            pending.Dispose();
        }

        _scripts.Clear();
    }

    /// <summary>Owns a completion source and its cancellation registration.</summary>
    private sealed class PendingScript : IDisposable
    {
        /// <summary>The cancellation registration.</summary>
        private readonly CancellationTokenRegistration _registration;

        /// <summary>The token reported by a canceled task.</summary>
        private readonly CancellationToken _token;

        /// <summary>Initializes a new instance of the <see cref="PendingScript"/> class.</summary>
        /// <param name="token">The delivery cancellation token.</param>
        internal PendingScript(CancellationToken token)
        {
            Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _token = token;
            _registration = token.Register(
                static state =>
            {
                if (state is not PendingScript pending)
                {
                    return;
                }

                _ = pending.Completion.TrySetCanceled(pending._token);
            },
                this);
        }

        /// <summary>Gets the asynchronous completion source.</summary>
        internal TaskCompletionSource<ServoScriptValue> Completion { get; }

        /// <summary>Releases the cancellation callback.</summary>
        public void Dispose() => _registration.Dispose();
    }
}
