// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo;

/// <content>Provides bounded evaluation on the native owner loop.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Evaluates JavaScript while progressing the native loop on the calling owner thread.</summary>
    /// <param name="script">The JavaScript source.</param>
    /// <param name="timeout">The positive completion deadline, at most one minute.</param>
    /// <returns>The primitive result.</returns>
    /// <remarks>
    /// The deadline is checked between native calls. A native call or nonterminating JavaScript cannot be interrupted by this bridge.
    /// Native frame and load notifications remain queued for the next Pump.
    /// Time spent in a dialog presenter is excluded from the deadline.
    /// </remarks>
    public ServoScriptValue EvaluateJavaScript(string script, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(timeout, TimeSpan.FromMinutes(1));
        VerifyAvailable();
        if (ScriptEncoding.GetByteCount(script) > MaximumScriptBytes)
        {
            throw new ArgumentException("The script exceeds 1 MiB of UTF-8.", nameof(script));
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
        BeginScript(_handle, request, ScriptEncoding.GetBytes(script));
        var started = _timeProvider.GetTimestamp();
        var presentedAtStart = _dialogPresentationTicks;
        _pumping = true;
        try
        {
            while (_timeProvider.GetElapsedTime(started + (_dialogPresentationTicks - presentedAtStart)) < timeout)
            {
                ThrowIfFailed(NativeMethods.Pump(_handle));
                DrainDialogs();
                var completed = TryReadSynchronousScript(request, out var value);
                UpdatePopupClosure();
                if (completed)
                {
                    return value;
                }

                ObjectDisposedException.ThrowIf(IsClosed, this);
                Thread.Sleep(1);
            }

            throw new TimeoutException("JavaScript evaluation did not complete before the owner-loop deadline.");
        }
        catch (Exception error)
        {
            AbandonSynchronousScript(request, error);
            throw;
        }
        finally
        {
            _pumping = false;
        }
    }

    /// <summary>Abandons failed evaluation while preserving any cleanup failure.</summary>
    /// <param name="request">The request identifier.</param>
    /// <param name="error">The evaluation failure.</param>
    private void AbandonSynchronousScript(ulong request, Exception error)
    {
        var cleanup = NativeMethods.AbandonScript(_handle, request);
        if (cleanup >= 0)
        {
            return;
        }

        throw new AggregateException("JavaScript evaluation and native request cleanup failed.", error, new InvalidOperationException($"AbandonScript returned {cleanup}."));
    }

    /// <summary>Drains pending script packets until the synchronous request completes.</summary>
    /// <param name="request">The owner-loop request identifier.</param>
    /// <param name="value">The completed primitive, or its default when pending.</param>
    /// <returns>Whether the requested result was available.</returns>
    private bool TryReadSynchronousScript(ulong request, out ServoScriptValue value)
    {
        while (true)
        {
            var status = NativeMethods.NextScript(_handle, AbiVersion, ScriptPacketSize, out var packet);
            ThrowIfFailed(status);
            if (status == 0)
            {
                value = default;
                return false;
            }

            if (!IsScriptPacketValid(status, packet))
            {
                RejectScriptPacket(packet.Request);
            }

            if (packet.Request != request)
            {
                CompleteScriptPacket(packet);
                continue;
            }

            var text = ReadScriptText(packet);
            value = packet.Status switch
            {
                ScriptSuccess => new((ServoScriptValueKind)packet.Kind, packet.Boolean == 1, packet.Number, text),
                ScriptError => throw new InvalidOperationException(text),
                ScriptUnsupported => throw new NotSupportedException(text),
                _ => throw new InvalidDataException(text),
            };
            return true;
        }
    }
}
