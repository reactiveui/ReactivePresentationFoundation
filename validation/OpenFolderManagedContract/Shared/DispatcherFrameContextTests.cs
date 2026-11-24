// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace RPF.OpenFolderManagedContract;

/// <summary>Observes frame synchronization contexts outside managed dispatcher callbacks.</summary>
public sealed partial class DispatcherFrameContextTests
{
    /// <summary>The private thread message used by the observation.</summary>
    private const int ContextMessage = 0x8052;

    /// <summary>The bounded observation completion time.</summary>
    private const int CompletionSeconds = 12;

    /// <summary>The emergency frame stop time.</summary>
    private const int WatchdogSeconds = 5;

    /// <summary>The native platform requirement.</summary>
    private const string WindowsQueueRequired = "Requires the Windows message queue.";

    /// <summary>A frame installs its context and restores the caller context when it returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PushFrameInstallsAndRestoresSynchronizationContext()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsQueueRequired);
            return;
        }

        var observed = await Observe(false, false);
        await Assert.That(observed.InsideDispatcherContext).IsTrue();
        await Assert.That(observed.RestoredOriginal).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
    }

    /// <summary>A nested frame restores the synchronization context of its outer frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedFrameRestoresOuterSynchronizationContext()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsQueueRequired);
            return;
        }

        var observed = await Observe(true, false);
        await Assert.That(observed.InsideDispatcherContext).IsTrue();
        await Assert.That(observed.NestedDispatcherContext).IsTrue();
        await Assert.That(observed.RestoredOuter).IsTrue();
        await Assert.That(observed.RestoredOriginal).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
    }

    /// <summary>An exception escaping the native message filter restores the caller context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MessageFilterExceptionRestoresOriginalSynchronizationContext()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsQueueRequired);
            return;
        }

        var observed = await Observe(false, true);
        await Assert.That(observed.InsideDispatcherContext).IsTrue();
        await Assert.That(observed.CaughtExpectedException).IsTrue();
        await Assert.That(observed.RestoredOriginal).IsTrue();
        await Assert.That(observed.TimedOut).IsFalse();
    }

    /// <summary>Runs the native filter observation on an isolated bounded STA thread.</summary>
    /// <param name="nested">Whether to enter a nested frame.</param>
    /// <param name="throwFromFilter">Whether the filter throws the sentinel exception.</param>
    /// <returns>The contexts and exception observed.</returns>
    private static async Task<Observation> Observe(bool nested, bool throwFromFilter)
    {
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(ObserveOnThread(nested, throwFromFilter));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
    }

    /// <summary>Uses thread filters so managed operation context changes cannot mask frame behavior.</summary>
    /// <param name="nested">Whether to enter a nested frame.</param>
    /// <param name="throwFromFilter">Whether to throw the sentinel exception.</param>
    /// <returns>The observation.</returns>
    private static Observation ObserveOnThread(bool nested, bool throwFromFilter)
    {
        _ = Dispatcher.CurrentDispatcher;
        var original = new SynchronizationContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(original);
        var outer = new DispatcherFrame();
        var inner = new DispatcherFrame();
        var sentinel = new InvalidOperationException("Frame context sentinel.");
        var observed = new Observation();
        var timedOut = 0;
        var nativeThread = NativeMethods.GetCurrentThreadId();
        var filter = CreateFilter(nested, throwFromFilter, outer, inner, sentinel, observed, nativeThread);
        using var watchdog = new Timer(
            _ =>
            {
                _ = Interlocked.Exchange(ref timedOut, 1);
                inner.Continue = false;
                outer.Continue = false;
            },
            null,
            TimeSpan.FromSeconds(WatchdogSeconds),
            Timeout.InfiniteTimeSpan);
        try
        {
            ComponentDispatcher.ThreadFilterMessage += filter;
            Post(nativeThread);
            try
            {
                Dispatcher.PushFrame(outer);
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, sentinel))
            {
                observed.CaughtExpectedException = true;
            }

            observed.RestoredOriginal = ReferenceEquals(SynchronizationContext.Current, original);
            observed.TimedOut = Volatile.Read(ref timedOut) != 0;
            return observed;
        }
        finally
        {
            ComponentDispatcher.ThreadFilterMessage -= filter;
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Creates the message observation filter.</summary>
    /// <param name="nested">Whether to push an inner frame.</param>
    /// <param name="throwFromFilter">Whether to throw.</param>
    /// <param name="outer">The outer frame.</param>
    /// <param name="inner">The inner frame.</param>
    /// <param name="sentinel">The expected exception.</param>
    /// <param name="observed">The captured observations.</param>
    /// <param name="nativeThread">The queue thread.</param>
    /// <returns>The filter.</returns>
    private static ThreadMessageEventHandler CreateFilter(
        bool nested,
        bool throwFromFilter,
        DispatcherFrame outer,
        DispatcherFrame inner,
        InvalidOperationException sentinel,
        Observation observed,
        uint nativeThread)
    {
        var depth = 0;
        return (ref MSG message, ref bool handled) =>
        {
            if (message.message != ContextMessage)
            {
                return;
            }

            handled = true;
            if (depth != 0)
            {
                observed.NestedDispatcherContext = SynchronizationContext.Current is DispatcherSynchronizationContext;
                inner.Continue = false;
                return;
            }

            observed.InsideDispatcherContext = SynchronizationContext.Current is DispatcherSynchronizationContext;
            if (throwFromFilter)
            {
                throw sentinel;
            }

            if (nested)
            {
                var outerContext = SynchronizationContext.Current;
                depth++;
                Post(nativeThread);
                Dispatcher.PushFrame(inner);
                observed.RestoredOuter = ReferenceEquals(SynchronizationContext.Current, outerContext);
            }

            outer.Continue = false;
        };
    }

    /// <summary>Posts the observation message to an initialized dispatcher thread queue.</summary>
    /// <param name="thread">The native thread identifier.</param>
    private static void Post(uint thread)
    {
        if (NativeMethods.PostThreadMessage(thread, ContextMessage, 0, 0))
        {
            return;
        }

        throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    /// <summary>Native queue entry points for the public dispatcher filter observation.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets the native identifier of the observation thread.</summary>
        /// <returns>The native thread identifier.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetCurrentThreadId();

        /// <summary>Posts the private thread message.</summary>
        [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostThreadMessage(uint thread, uint message, nuint wordParameter, nint longParameter);
    }

    /// <summary>The captured frame behavior.</summary>
    private sealed class Observation
    {
        /// <summary>Gets or sets a value indicating whether InsideDispatcherContext was observed.</summary>
        public bool InsideDispatcherContext { get; set; }

        /// <summary>Gets or sets a value indicating whether NestedDispatcherContext was observed.</summary>
        public bool NestedDispatcherContext { get; set; }

        /// <summary>Gets or sets a value indicating whether RestoredOuter was observed.</summary>
        public bool RestoredOuter { get; set; }

        /// <summary>Gets or sets a value indicating whether RestoredOriginal was observed.</summary>
        public bool RestoredOriginal { get; set; }

        /// <summary>Gets or sets a value indicating whether CaughtExpectedException was observed.</summary>
        public bool CaughtExpectedException { get; set; }

        /// <summary>Gets or sets a value indicating whether TimedOut was observed.</summary>
        public bool TimedOut { get; set; }
    }
}
