// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises native queued loss through the real presentation host and source.</summary>
[NotInParallel]
public sealed class WindowsMouseCaptureBridgeTests
{
    /// <summary>The native window width.</summary>
    private const int WindowWidth = 80;

    /// <summary>The native window height.</summary>
    private const int WindowHeight = 60;

    /// <summary>Native theft clears current ownership but an old queued theft cannot clear reacquired ownership.</summary>
    /// <param name="reacquire">Whether explicit capture is reacquired before queued loss is pumped.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task QueuedNativeTheftHonorsCurrentCapture(bool reacquire)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Win32 mouse capture.");
            return;
        }

        // Complete all thread-affine native and dispatcher operations before awaiting assertions.
        var observed = ObserveTheft(reacquire);
        await Assert.That(observed.Acquired).IsTrue();
        await Assert.That(observed.NativeOwned).IsTrue();
        await Assert.That(observed.TheftSucceeded).IsTrue();
        await Assert.That(observed.Reacquired).IsTrue();
        await Assert.That(observed.CapturedAfterPump).IsEqualTo(reacquire);
        await Assert.That(observed.CaptureWithinAfterPump).IsEqualTo(reacquire);
        await Assert.That(observed.NativeOwnerPreserved).IsTrue();
        await Assert.That(observed.LostEvents).IsEqualTo(reacquire ? 0 : 1);
        await Assert.That(observed.SourceAttached).IsTrue();
        await Assert.That(observed.Cancellations).IsEqualTo(1);
        await Assert.That(observed.CancellationDispatches).IsEqualTo(1);
        await Assert.That(observed.CancellationGeneration).IsGreaterThan(0UL);
        await Assert.That(observed.CancellationWasCurrent).IsEqualTo(!reacquire);
    }

    /// <summary>Runs hidden HWND creation, theft, queue draining and cleanup synchronously.</summary>
    /// <param name="reacquire">Whether to refresh capture before processing native loss.</param>
    /// <returns>Observations from the complete bridge.</returns>
    private static (
        bool Acquired, bool NativeOwned, bool TheftSucceeded, bool Reacquired, bool CapturedAfterPump,
        bool CaptureWithinAfterPump, bool NativeOwnerPreserved, int LostEvents, bool SourceAttached,
        int Cancellations, int CancellationDispatches, ulong CancellationGeneration, bool CancellationWasCurrent) ObserveTheft(bool reacquire)
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        var hiddenBackend = new HiddenBackend(backend);
        var factory = new HiddenFactory(hiddenBackend);
        PresentationRuntime.HostFactory = factory;
        var target = new Border();
        var window = new Window { Width = WindowWidth, Height = WindowHeight, Content = target };
        try
        {
            window.Show();
            var host = factory.Host ?? throw new InvalidOperationException("The window did not create its hidden host.");
            var owner = backend.GetWindowHandle(host.GetBackendHandle(hiddenBackend));
            using var thief = WindowsWindow.Create("capture thief", WindowWidth, WindowHeight, show: false);
            var sourceAttached = ReferenceEquals(PresentationSource.FromVisual(target)?.RootVisual, window);
            var lost = 0;
            target.LostMouseCapture += (_, _) => lost++;
            var acquired = target.CaptureMouse();
            var nativeOwned = UnsafeNativeMethods.GetCapture() == owner;
            var theftSucceeded = thief.TryCaptureMouse() && UnsafeNativeMethods.GetCapture() == thief.Handle;
            var reacquired = !reacquire || target.CaptureMouse();
            host.Pump();
            var captured = ReferenceEquals(Mouse.Captured, target) && target.IsMouseCaptured;
            var within = window.IsMouseCaptureWithin;
            var preserved = UnsafeNativeMethods.GetCapture() == (reacquire ? owner : thief.Handle);
            host.Pump();
            return (acquired, nativeOwned, theftSucceeded, reacquired, captured, within, preserved, lost, sourceAttached,
                hiddenBackend.Cancellations, hiddenBackend.CancellationDispatches, hiddenBackend.CancellationGeneration, hiddenBackend.CancellationWasCurrent);
        }
        finally
        {
            try
            {
                _ = Mouse.Capture(null);
                window.Close();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
            }
        }
    }

    /// <summary>Creates a real platform host while keeping its native HWND hidden.</summary>
    /// <param name="backend">The real native backend.</param>
    private sealed class HiddenFactory(HiddenBackend backend) : IPresentationHostFactory
    {
        /// <summary>Gets the platform host whose native event queue the test drains.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            Host = new(window, backend);
            Host.PrepareHidden();
            return Host;
        }
    }

    /// <summary>Delegates native operations unchanged except prepared show, keeping real HWNDs hidden.</summary>
    /// <param name="backend">The real Win32 backend.</param>
    private sealed class HiddenBackend(WindowsNativeWindowBackend backend) : INativeWindowBackend, IHiddenNativeWindowBackend, INativeMouseCaptureBackend
    {
        /// <summary>Whether the current event is a real native cancellation.</summary>
        private bool _cancellationDequeued;

        /// <summary>Gets the number of native cancellation packets actually drained by the host.</summary>
        internal int Cancellations { get; private set; }

        /// <summary>Gets how often host dispatch checked a dequeued cancellation's ownership.</summary>
        internal int CancellationDispatches { get; private set; }

        /// <summary>Gets the generation carried by the cancellation being dispatched.</summary>
        internal ulong CancellationGeneration { get; private set; }

        /// <summary>Gets whether the cancellation generation matched the latest capture generation.</summary>
        internal bool CancellationWasCurrent { get; private set; }

        /// <inheritdoc/>
        public int IsMainThread() => backend.IsMainThread();

        /// <inheritdoc/>
        public ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => CreateHidden(title, width, height);

        /// <inheritdoc/>
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height) => backend.CreateHidden(title, width, height);

        /// <inheritdoc/>
        public int ShowPrepared(ulong handle) => 0;

        /// <inheritdoc/>
        public int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => backend.SetIconPath(handle, path);

        /// <inheritdoc/>
        public int Poll(ulong handle, out NativeWindowState state) => backend.Poll(handle, out state);

        /// <inheritdoc/>
        public int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => backend.Present(handle, pixels, count, width, height);

        /// <inheritdoc/>
        public int Close(ulong handle) => backend.Close(handle);

        /// <inheritdoc/>
        public int SetTopmost(ulong handle, uint topmost) => backend.SetTopmost(handle, topmost);

        /// <inheritdoc/>
        public int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input)
        {
            var status = backend.NextEvent(handle, version, size, out input);
            _cancellationDequeued = status == 1 && input.Category == InputPacket.PointerCategory && input.Kind == InputPacket.PointerCanceled;
            if (_cancellationDequeued)
            {
                Cancellations++;
            }

            return status;
        }

        /// <inheritdoc/>
        public int IsActive(ulong handle) => backend.IsActive(handle);

        /// <inheritdoc/>
        public int SupportsPopup(ulong owner) => backend.SupportsPopup(owner);

        /// <inheritdoc/>
        public int CreatePopup(ulong owner, ReadOnlySpan<byte> title, uint version, uint size, NativePopupConfiguration configuration, out ulong handle) =>
            backend.CreatePopup(owner, title, version, size, configuration, out handle);

        /// <inheritdoc/>
        public int ConfigurePopup(ulong handle, uint version, uint size, NativePopupConfiguration configuration) => backend.ConfigurePopup(handle, version, size, configuration);

        /// <inheritdoc/>
        public int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry) => backend.GetGeometry(handle, version, size, out geometry);

        /// <inheritdoc/>
        public int GetSystemScale(out double pixelsPerDip) => backend.GetSystemScale(out pixelsPerDip);

        /// <inheritdoc/>
        public int GetClipboard(out byte[]? packet) => backend.GetClipboard(out packet);

        /// <inheritdoc/>
        public int SetClipboard(ReadOnlySpan<byte> packet, bool persist) => backend.SetClipboard(packet, persist);

        /// <inheritdoc/>
        public int ClearClipboard() => backend.ClearClipboard();

        /// <inheritdoc/>
        public bool TryCaptureMouse(ulong handle) => backend.TryCaptureMouse(handle);

        /// <inheritdoc/>
        public void ReleaseMouseCapture(ulong handle) => backend.ReleaseMouseCapture(handle);

        /// <inheritdoc/>
        public NativeMouseInputProvenance GetMouseInputProvenance(ulong handle) => backend.GetMouseInputProvenance(handle);

        /// <inheritdoc/>
        public bool IsCurrentMouseCapture(ulong handle, ulong generation)
        {
            var current = backend.IsCurrentMouseCapture(handle, generation);
            if (_cancellationDequeued)
            {
                CancellationDispatches++;
                CancellationGeneration = generation;
                CancellationWasCurrent = current;
            }

            return current;
        }
    }
}
