// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Runs explicit nested dispatcher frames using the managed queue.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Counts explicit frames entered on the owner thread.</summary>
    private int _frameDepth;

    /// <summary>Requests all cooperative frames in the current nesting to exit.</summary>
    private bool _exitAllFrames;

    /// <summary>Stores the monitor used only when a frame must wait for work.</summary>
    private object? _frameWakeGate;

    /// <summary>Gets the current owner-thread dispatcher frame nesting depth.</summary>
    internal int FrameDepth
    {
        get
        {
            VerifyAccess();
            return _frameDepth;
        }
    }

    /// <summary>Gets whether cooperative frames should stop.</summary>
    internal bool ShouldExitFrame => Volatile.Read(ref _exitAllFrames) || HasShutdownStarted;

    /// <summary>Processes dispatcher work until the supplied frame exits.</summary>
    /// <param name="frame">The frame owned by the current dispatcher.</param>
#nullable disable annotations
    public static void PushFrame(DispatcherFrame frame)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(frame);
        var dispatcher = CurrentDispatcher;
        if (!ReferenceEquals(frame.Dispatcher, dispatcher))
        {
            throw new InvalidOperationException("The frame belongs to a different dispatcher.");
        }

        dispatcher.PushFrameCore(frame);
    }

    /// <summary>Requests exit from all cooperative frames on this thread.</summary>
    public static void ExitAllFrames()
    {
        var dispatcher = CurrentDispatcher;
        if (dispatcher._frameDepth == 0)
        {
            return;
        }

        Volatile.Write(ref dispatcher._exitAllFrames, true);
        dispatcher.WakeFrame();
    }

    /// <summary>Wakes a frame after a continuation flag changes on any thread.</summary>
    internal void WakeFrame()
    {
        var gate = Volatile.Read(ref _frameWakeGate);
        if (gate is null)
        {
            return;
        }

        lock (gate)
        {
            Monitor.PulseAll(gate);
        }
    }

    /// <summary>Runs a nested loop while retaining the ordinary pump recursion guard.</summary>
    /// <param name="frame">The current owner frame.</param>
    private void PushFrameCore(DispatcherFrame frame)
    {
        VerifyAccess();
        VerifyProcessingEnabled();
        if (HasShutdownFinished)
        {
            throw new InvalidOperationException(ShutdownMessage);
        }

        var wasPumping = _pumping;
        var previousContext = SynchronizationContext.Current;
        _pumping = true;
        _frameDepth++;
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(this));
            ProcessFrame(frame);
        }
        finally
        {
            try
            {
                if (_frameDepth == 1 && _shutdownCompletionDeferrals == 0 && HasShutdownStarted)
                {
                    CompleteShutdown();
                }
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previousContext);
                _pumping = wasPumping;
                _frameDepth--;
                if (_frameDepth == 0)
                {
                    Volatile.Write(ref _exitAllFrames, false);
                }
            }
        }
    }

    /// <summary>Interleaves native messages with managed dispatcher work.</summary>
    /// <param name="frame">The active frame.</param>
    private void ProcessFrame(DispatcherFrame frame)
    {
        while (frame.Continue)
        {
            PromoteDueOperations();
            if (!frame.Continue)
            {
                break;
            }

            var nativeMessage = OperatingSystem.IsWindows() ? PumpWindowsMessage() : WindowsMessageResult.None;
            if (nativeMessage == WindowsMessageResult.Quit || !frame.Continue)
            {
                break;
            }

            if (TryDequeueOperation(out var operation))
            {
                ExecuteOperation(operation);
            }
            else if (nativeMessage == WindowsMessageResult.None)
            {
                WaitForFrameWork(frame);
            }
        }
    }

    /// <summary>Waits briefly for new work without losing a concurrent exit signal.</summary>
    /// <param name="frame">The frame whose flag guards the wait.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "An explicit dispatcher frame must wait synchronously on its owner thread when the queue is idle.")]
    private void WaitForFrameWork(DispatcherFrame frame)
    {
        var gate = LazyInitializer.EnsureInitialized(ref _frameWakeGate);
        lock (gate)
        {
            if (frame.IsContinuationRequested)
            {
                _ = Monitor.Wait(gate, 1);
            }
        }
    }
}
