// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.Servo.Native;

/// <summary>Implements the native Servo adapter state.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Stores the ScriptLimit value.</summary>
    private const nuint ScriptLimit = 1024 * 1024;

    /// <summary>Stores the ScriptUtf8 value.</summary>
    private static readonly UTF8Encoding ScriptUtf8 = new(false, true);

    /// <summary>Stores the ScriptRegistryLock value.</summary>
    private static readonly object ScriptRegistryLock = new();

    /// <summary>Stores the ScriptRegistry value.</summary>
    private static readonly Dictionary<ulong, ScriptRegistration> ScriptRegistry = [];

    /// <summary>Executes the CloseScripts operation.</summary>
    /// <param name = "mailbox">The mailbox argument.</param>
    private static void CloseScripts(ScriptMailbox mailbox)
    {
        ulong[] tokens;
        lock (mailbox)
        {
            mailbox.Closed = true;
            mailbox.Results.Clear();
            tokens = [..mailbox.Requests.Values];
            mailbox.Requests.Clear();
        }

        lock (ScriptRegistryLock)
        {
            foreach (var token in tokens)
            {
                _ = ScriptRegistry.Remove(token);
                NativeMethods.UntrackNative(token, ScriptResource);
            }
        }
    }

    /// <summary>Executes the Evaluate operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "request">The request argument.</param>
    /// <param name = "script">The script argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_evaluate", CallConvs = [typeof(CallConvCdecl)])]
    private static int Evaluate(
        ulong handle,
        ulong request,
        byte* script,
        nuint length) => Boundary(() => WithSession(
        handle,
        s =>
    {
        if (request == 0 || length > ScriptLimit || (script is null && length != 0))
        {
            throw Fail(ExtensionInvalidArgument, "Script request, pointer or length is invalid");
        }

        try
        {
            _ = ScriptUtf8.GetCharCount(new ReadOnlySpan<byte>(script, (int)length));
        }
        catch (DecoderFallbackException)
        {
            throw Fail(ExtensionInvalidArgument, "Script must be valid UTF-8");
        }

        var call = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, ulong, delegate* unmanaged[Cdecl]<ulong, int, uint, uint, double, byte*, nuint, void>, int>)
                Extension(s.Api.Evaluate, "rpf_servo_engine_evaluate");
        var token = RegisterScriptRequest(s.Scripts, request);
        var status = call(
            s.View,
            script,
            length,
            token,
            (delegate* unmanaged[Cdecl]<ulong, int, uint, uint, double, byte*, nuint, void>)GuardedScript);
        if (status != 0)
        {
            RetireScriptRequest(s.Scripts, request);
            throw Fail(status, "Servo JavaScript evaluation submission failed");
        }

        return 0;
    }));

    /// <summary>Executes the NextScript operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "version">The version argument.</param>
    /// <param name = "size">The size argument.</param>
    /// <param name = "output">The output argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_next_script", CallConvs = [typeof(CallConvCdecl)])]
    private static int NextScript(
        ulong handle,
        uint version,
        uint size,
        ScriptResult* output) => Boundary(() => WithSessionAny(
        handle,
        s =>
    {
        if (version != 1 || size != sizeof(ScriptResult) || output is null)
        {
            throw Fail(ExtensionInvalidArgument, "Script packet ABI or output is invalid");
        }

        lock (s.Scripts)
        {
            if (!s.Scripts.Results.TryPeek(out var result))
            {
                return 0;
            }

            Unsafe.WriteUnaligned(output, result.Packet);
            return 1;
        }
    }));

    /// <summary>Executes the CopyScript operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "request">The request argument.</param>
    /// <param name = "output">The output argument.</param>
    /// <param name = "capacity">The capacity argument.</param>
    /// <param name = "written">The written argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_copy_script", CallConvs = [typeof(CallConvCdecl)])]
    private static int CopyScript(
        ulong handle,
        ulong request,
        byte* output,
        nuint capacity,
        nuint* written) => Boundary(() => WithSessionAny(
        handle,
        s =>
    {
        if (written is null || (output is null && capacity != 0) || capacity > (nuint)nint.MaxValue)
        {
            throw Fail(ExtensionInvalidArgument, "Script output pointers or capacity are invalid");
        }

        Unsafe.WriteUnaligned(written, (nuint)0);
        lock (s.Scripts)
        {
            if (!s.Scripts.Results.TryPeek(out var result))
            {
                return 0;
            }

            if (result.Packet.Request != request)
            {
                throw Fail(ExtensionInvalidArgument, "Script request does not match front result");
            }

            Unsafe.WriteUnaligned(written, (nuint)result.Bytes.Length);
            if (capacity < (nuint)result.Bytes.Length)
            {
                throw Fail(ExtensionBufferTooSmall, "Script buffer is too small");
            }

            if (result.Bytes.Length != 0)
            {
                result.Bytes.CopyTo(new Span<byte>(output, result.Bytes.Length));
            }

            _ = s.Scripts.Results.Dequeue();
            _ = s.Scripts.Requests.Remove(request);
            return 1;
        }
    }));

    /// <summary>Executes the AbandonScript operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "request">The request argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_abandon_script", CallConvs = [typeof(CallConvCdecl)])]
    private static int AbandonScript(ulong handle, ulong request) => Boundary(() => WithSessionAny(
        handle,
        s =>
    {
        RetireScriptRequest(s.Scripts, request);
        return 0;
    }));

    /// <summary>Registers a script request before submission.</summary>
    /// <param name = "mailbox">The session script mailbox.</param>
    /// <param name = "request">The caller request identifier.</param>
    /// <returns>The callback token.</returns>
    private static ulong RegisterScriptRequest(ScriptMailbox mailbox, ulong request)
    {
        var token = AllocateHandle();
        lock (mailbox)
        {
            if (mailbox.Requests.ContainsKey(request))
            {
                throw Fail(ExtensionInvalidArgument, "Duplicate script request");
            }

            if (mailbox.Requests.Count >= MaximumScriptRequests)
            {
                throw Fail(ScriptRequestLimitStatus, "Script request limit reached");
            }

            Track(token, ScriptResource);
            mailbox.Requests.Add(request, token);
        }

        lock (ScriptRegistryLock)
        {
            ScriptRegistry.Add(token, new(new(mailbox), request));
        }

        return token;
    }

    /// <summary>Executes the CompleteScript operation.</summary>
    /// <param name = "token">The token argument.</param>
    /// <param name = "status">The status argument.</param>
    /// <param name = "kind">The kind argument.</param>
    /// <param name = "boolean">The boolean argument.</param>
    /// <param name = "number">The number argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void CompleteScript(
        ulong token,
        int status,
        uint kind,
        uint boolean,
        double number,
        byte* text,
        nuint length)
    {
        // A callback failure is isolated from the caller's last-error slot, like the Rust unwind guard.
        var previousError = _error;
        _ = Boundary(() =>
        {
            CompleteScriptCore(
                token,
                status,
                kind,
                boolean,
                number,
                text,
                length);
            return 0;
        });
        _error = previousError;
    }

    /// <summary>Executes the CompleteScriptCore operation.</summary>
    /// <param name = "token">The token argument.</param>
    /// <param name = "status">The status argument.</param>
    /// <param name = "kind">The kind argument.</param>
    /// <param name = "boolean">The boolean argument.</param>
    /// <param name = "number">The number argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    private static void CompleteScriptCore(
        ulong token,
        int status,
        uint kind,
        uint boolean,
        double number,
        byte* text,
        nuint length)
    {
        ScriptRegistration? registration;
        lock (ScriptRegistryLock)
        {
            _ = ScriptRegistry.Remove(token, out registration);
            NativeMethods.UntrackNative(token, ScriptResource);
        }

        if (registration is null || !registration.Mailbox.TryGetTarget(out var mailbox))
        {
            return;
        }

        lock (mailbox)
        {
            if (mailbox.Closed || !mailbox.Requests.TryGetValue(registration.Request, out var current) || current != token)
            {
                return;
            }

            mailbox.Results.Enqueue(NormalizeScriptResult(
                registration.Request,
                status,
                kind,
                boolean,
                number,
                text,
                length));
        }
    }

    /// <summary>Executes the NormalizeScriptResult operation.</summary>
    /// <param name = "request">The request argument.</param>
    /// <param name = "status">The status argument.</param>
    /// <param name = "kind">The kind argument.</param>
    /// <param name = "boolean">The boolean argument.</param>
    /// <param name = "number">The number argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    private static CompletedScript NormalizeScriptResult(
        ulong request,
        int status,
        uint kind,
        uint boolean,
        double number,
        byte* text,
        nuint length)
    {
        var valid = status is >= 0 and <= ScriptMaximumStatus && (status != 0 || (kind <= ScriptMaximumKind && boolean <= 1));
        byte[] bytes;
        if (length > ScriptLimit)
        {
            status = ScriptMaximumStatus;
            kind = 0;
            bytes = "JavaScript result exceeds 1 MiB"u8.ToArray();
        }
        else if (!valid || (length != 0 && text is null))
        {
            status = 1;
            kind = 0;
            bytes = "Invalid engine JavaScript completion"u8.ToArray();
        }
        else
        {
            bytes = CopyBytes(text, length);
            try
            {
                _ = ScriptUtf8.GetCharCount(bytes);
            }
            catch (DecoderFallbackException)
            {
                status = 1;
                kind = 0;
                bytes = "Engine JavaScript completion is not UTF-8"u8.ToArray();
            }
        }

        return new(
            new()
        {
            Version = 1,
            Kind = kind,
            Request = request,
            Status = status,
            Boolean = boolean,
            Number = number,
            ByteLength = (ulong)bytes.Length
        },
            bytes);
    }

    /// <summary>Executes the AbandonScript operation.</summary>
    /// <param name = "mailbox">The mailbox argument.</param>
    /// <param name = "request">The request argument.</param>
    private static void RetireScriptRequest(ScriptMailbox mailbox, ulong request)
    {
        ulong token;
        bool found;
        lock (mailbox)
        {
            var remaining = mailbox.Results.Count;
            while (remaining > 0)
            {
                remaining--;
                var result = mailbox.Results.Dequeue();
                if (result.Packet.Request != request)
                {
                    mailbox.Results.Enqueue(result);
                }
            }

            found = mailbox.Requests.Remove(request, out token);
        }

        if (!found)
        {
            return;
        }

        lock (ScriptRegistryLock)
        {
            _ = ScriptRegistry.Remove(token);
            NativeMethods.UntrackNative(token, ScriptResource);
        }
    }

    /// <summary>Stores script completion data.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct ScriptResult
    {
        /// <summary>Gets or sets the Version value.</summary>
        internal uint Version { get; set; }

        /// <summary>Gets or sets the Kind value.</summary>
        internal uint Kind { get; set; }

        /// <summary>Gets or sets the Request value.</summary>
        internal ulong Request { get; set; }

        /// <summary>Gets or sets the Status value.</summary>
        internal int Status { get; set; }

        /// <summary>Gets or sets the Boolean value.</summary>
        internal uint Boolean { get; set; }

        /// <summary>Gets or sets the Number value.</summary>
        internal double Number { get; set; }

        /// <summary>Gets or sets the ByteLength value.</summary>
        internal ulong ByteLength { get; set; }
    }

    /// <summary>Implements the native ScriptMailbox adapter state.</summary>
    internal sealed class ScriptMailbox
    {
        /// <summary>Gets or sets the Closed value.</summary>
        internal bool Closed { get; set; }

        /// <summary>Gets the Requests value.</summary>
        internal Dictionary<ulong, ulong> Requests { get; } = [];

        /// <summary>Gets the Results value.</summary>
        internal Queue<CompletedScript> Results { get; } = [];
    }

    /// <summary>Stores script completion data.</summary>
    /// <param name = "Packet">The Packet argument.</param>
    /// <param name = "Bytes">The Bytes argument.</param>
    internal sealed record CompletedScript(ScriptResult Packet, byte[] Bytes);

    /// <summary>Stores script completion data.</summary>
    /// <param name = "Mailbox">The Mailbox argument.</param>
    /// <param name = "Request">The Request argument.</param>
    private sealed record ScriptRegistration(WeakReference<ScriptMailbox> Mailbox, ulong Request);
}
