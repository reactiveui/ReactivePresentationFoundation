// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Tests cancellation of GTK dialog frames when an owner closes.</summary>
[NotInParallel]
public sealed class GtkDialogOwnerLifetimeTests
{
    /// <summary>Closing during a pending Wayland export cancels the wait and releases its lease once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingDuringExportReleasesLeaseOnce()
    {
        var completion = new TaskCompletionSource<(bool Cancelled, bool NoParent, int Disposals)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var previous = PresentationRuntime.HostFactory;
            try
            {
                var host = new ExportHost();
                PresentationRuntime.HostFactory = new HostFactory(host);
                var owner = new Window();
                owner.Show();
                host.CloseOwner = owner.Close;
                using var lifetime = CreateLifetime(owner);
                var type = typeof(CommonDialog).Assembly.GetType("Microsoft.Win32.GtkDialogParent", throwOnError: true)!;
                var method = type.GetMethod("TryCreateWithLifetime", BindingFlags.Static | BindingFlags.NonPublic)!;
                var parent = method.Invoke(null, [owner, lifetime]);
                var result = (IsCancelled(lifetime), parent is null, host.DisposeCount);
                PresentationRuntime.HostFactory = previous;
                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                PresentationRuntime.HostFactory = previous;
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task;

        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.NoParent).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>A dialog without an owner keeps its frame active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullOwnerDoesNotCancelFrames()
    {
        using var lifetime = CreateLifetime(null);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        var cancelled = IsCancelled(lifetime);
        var continues = frame.Continue;

        await Assert.That(cancelled).IsFalse();
        await Assert.That(continues).IsTrue();
    }

    /// <summary>Closing an owner cancels all registered frames but not a removed frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClosingOwnerCancelsRegisteredFrames()
    {
        var owner = new Window();
        using var lifetime = CreateLifetime(owner);
        var first = new DispatcherFrame();
        var second = new DispatcherFrame();
        var removed = new DispatcherFrame();
        AddFrame(lifetime, first);
        AddFrame(lifetime, second);
        AddFrame(lifetime, removed);
        RemoveFrame(lifetime, removed);

        owner.Close();
        var cancelled = IsCancelled(lifetime);
        var firstContinues = first.Continue;
        var secondContinues = second.Continue;
        var removedContinues = removed.Continue;

        await Assert.That(cancelled).IsTrue();
        await Assert.That(firstContinues).IsFalse();
        await Assert.That(secondContinues).IsFalse();
        await Assert.That(removedContinues).IsTrue();
    }

    /// <summary>A lifetime created after close cancels newly registered frames immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlreadyClosedOwnerCancelsNewFrames()
    {
        var owner = new Window();
        owner.Close();
        using var lifetime = CreateLifetime(owner);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        var cancelled = IsCancelled(lifetime);
        var continues = frame.Continue;

        await Assert.That(cancelled).IsTrue();
        await Assert.That(continues).IsFalse();
    }

    /// <summary>Vetoing Closing keeps the lifetime and frames active until a later accepted close.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VetoedCloseDoesNotCancelFrames()
    {
        var owner = new Window();
        using var lifetime = CreateLifetime(owner);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        CancelEventHandler veto = static (_, args) => args.Cancel = true;
        owner.Closing += veto;
        owner.Close();
        var cancelledAfterVeto = IsCancelled(lifetime);
        var continuesAfterVeto = frame.Continue;
        owner.Closing -= veto;
        owner.Close();
        var cancelledAfterClose = IsCancelled(lifetime);
        var continuesAfterClose = frame.Continue;

        await Assert.That(cancelledAfterVeto).IsFalse();
        await Assert.That(continuesAfterVeto).IsTrue();
        await Assert.That(cancelledAfterClose).IsTrue();
        await Assert.That(continuesAfterClose).IsFalse();
    }

    /// <summary>Disposing a lifetime stops it observing subsequent owner close notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedLifetimeDoesNotObserveClose()
    {
        var owner = new Window();
        var lifetime = CreateLifetime(owner);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        lifetime.Dispose();
        owner.Close();
        var cancelled = IsCancelled(lifetime);
        var continues = frame.Continue;

        await Assert.That(cancelled).IsFalse();
        await Assert.That(continues).IsTrue();
    }

    /// <summary>A failing public Closed handler cannot prevent internal cancellation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingClosedHandlerStillCancelsFrames()
    {
        var owner = new Window();
        var expected = new InvalidOperationException("Closed handler failed");
        owner.Closed += (_, _) => throw expected;
        using var lifetime = CreateLifetime(owner);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        Exception? failure = null;
        try
        {
            owner.Close();
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var cancelled = IsCancelled(lifetime);
        var continues = frame.Continue;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(cancelled).IsTrue();
        await Assert.That(continues).IsFalse();
    }

    /// <summary>Creates the internal lifetime without exposing it as public API.</summary>
    /// <param name="owner">The owner to observe.</param>
    /// <returns>The disposable lifetime.</returns>
    private static IDisposable CreateLifetime(Window? owner)
    {
        var type = typeof(CommonDialog).Assembly.GetType("Microsoft.Win32.GtkDialogOwnerLifetime", throwOnError: true)!;
        return (IDisposable)Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null, [owner], null)!;
    }

    /// <summary>Reads the internal cancellation state.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <returns>Whether close has committed.</returns>
    private static bool IsCancelled(IDisposable lifetime) => (bool)lifetime.GetType().GetProperty(nameof(IsCancelled), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(lifetime)!;

    /// <summary>Registers a nested dispatcher frame.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <param name="frame">The frame.</param>
    private static void AddFrame(IDisposable lifetime, DispatcherFrame frame) =>
        lifetime.GetType().GetMethod(nameof(AddFrame), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, [frame]);

    /// <summary>Removes a nested dispatcher frame.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <param name="frame">The frame.</param>
    private static void RemoveFrame(IDisposable lifetime, DispatcherFrame frame) =>
        lifetime.GetType().GetMethod(nameof(RemoveFrame), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, [frame]);

    /// <summary>Attaches a fake exporting host to the owner.</summary>
    /// <param name="host">The fake host.</param>
    private sealed class HostFactory(ExportHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Closes the owner while its compositor export remains pending.</summary>
    private sealed class ExportHost : IWaylandDialogParentHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <summary>Gets or sets the owner close callback.</summary>
        internal Action? CloseOwner { get; set; }

        /// <summary>Gets the number of lease disposal calls.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public IDisposable? TryExportDialogParent(Action<string> handleReady) => new Lease(this);

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Invalidate()
        {
        }

        /// <inheritdoc />
        public void Pump() => CloseOwner?.Invoke();

        /// <summary>Records release of the pending export.</summary>
        /// <param name="host">The exporting host.</param>
        private sealed class Lease(ExportHost host) : IDisposable
        {
            /// <inheritdoc />
            public void Dispose() => host.DisposeCount++;
        }
    }
}
