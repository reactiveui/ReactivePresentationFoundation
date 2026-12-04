// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/Dispatcher.cs.
using MS.Internal.WindowsBase;

namespace System.Windows.Threading;

/// <summary>Reacts to a failed request to process the queue according to the application's compatibility preference.</summary>
public sealed partial class Dispatcher
{
    /// <summary>The number of failure entries kept before the middle of the log is trimmed.</summary>
    private const int MaxFailureLogEntries = 1000;

    /// <summary>The number of earliest entries that survive trimming.</summary>
    private const int KeptFailureHeadEntries = 100;

    /// <summary>The number of latest entries that survive trimming.</summary>
    private const int KeptFailureTailEntries = 100;

    /// <summary>Marks that a request to wake the queue was made and not yet satisfied.</summary>
    private bool _wakeRequested;

    /// <summary>Records one failure line per failed request.</summary>
    private List<string>? _requestProcessingFailures;

    /// <summary>Gets whether a request to process the queue has ever failed.</summary>
    internal bool HasRequestProcessingFailed => _requestProcessingFailures is not null;

    /// <summary>Gets the recorded request failures, oldest first.</summary>
    internal IReadOnlyList<string> RequestProcessingFailures => _requestProcessingFailures ?? [];

    /// <summary>Gets whether a request to wake the queue is outstanding.</summary>
    internal bool IsWakeRequested => Volatile.Read(ref _wakeRequested);

    /// <summary>Records a failed request and then applies the request-failure compatibility preference.</summary>
    /// <param name="methodName">The request that failed.</param>
    /// <exception cref="InvalidOperationException">The preference is <c>Throw</c>.</exception>
    internal void OnRequestProcessingFailure(string methodName)
    {
        lock (_gate)
        {
            var log = _requestProcessingFailures ??= [];
            log.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{TimeProvider.GetLocalNow():O} {methodName} failed"));
            if (log.Count > MaxFailureLogEntries)
            {
                // Keep the earliest and latest failures and acknowledge the gap.
                log.RemoveRange(KeptFailureHeadEntries, log.Count - KeptFailureHeadEntries - KeptFailureTailEntries);
                log.Insert(KeptFailureHeadEntries, "... entries removed to conserve memory ...");
            }
        }

        var handling = BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure;
        if (handling == BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailureOptions.Reset)
        {
            Volatile.Write(ref _wakeRequested, false);
            return;
        }

        if (handling != BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailureOptions.Throw)
        {
            return;
        }

        throw new InvalidOperationException(SR.DispatcherRequestProcessingFailed);
    }

    /// <summary>Signals the waiting frame and reports a failure to do so through the compatibility preference.</summary>
    /// <param name="gate">The frame wake gate.</param>
    private void SignalFrameWake(object gate)
    {
        Volatile.Write(ref _wakeRequested, true);
        try
        {
            lock (gate)
            {
                Monitor.PulseAll(gate);
            }

            Volatile.Write(ref _wakeRequested, false);
        }
        catch (SynchronizationLockException)
        {
            OnRequestProcessingFailure(nameof(WakeFrame));
        }
    }
}
