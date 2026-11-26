// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.MouseCaptureProviderContract;

/// <summary>Verifies the optional native provider bridge using hosts that create no desktop windows.</summary>
public sealed partial class MouseCaptureProviderTests
{
    /// <summary>A capable window acquires and releases through its host without requiring a queued loss report.</summary>
    /// <param name="supported">Whether the optional host capability is enabled.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task WindowSourcePreservesOptionalCapability(bool supported) => Run(async () =>
    {
        using var scope = new WindowScope(supported);
        var target = new Border();
        var window = scope.Create(target);
        var host = (CaptureWindowHost)window.NativeHost!;
        await Assert.That(target.CaptureMouse()).IsTrue();
        await Assert.That(host.Acquisitions).IsEqualTo(supported ? 1 : 0);
        await Assert.That(Mouse.PrimaryDevice.ActiveSource).IsSameReferenceAs(PresentationSource.FromVisual(window));
        _ = Mouse.Capture(null);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(host.Releases).IsEqualTo(supported ? 1 : 0);
    });

    /// <summary>Native loss recognizes explicit capture after the captured element leaves the original window's tree.</summary>
    /// <param name="supported">Whether the optional native capability is enabled.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task WindowSourceCancelsDetachedExplicitOwner(bool supported) => Run(async () =>
    {
        using var scope = new WindowScope(supported);
        var target = new Border();
        var window = scope.Create(target);
        _ = target.CaptureMouse();
        window.Content = null;
        await Assert.That(WindowPointerRouter.CaptureCanceled(window)).IsTrue();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(target.IsMouseCaptured).IsFalse();
        await Assert.That(window.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>Unsupported native hosts preserve managed release and lost-capture reentry without invoking native operations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ManagedWindowReleasePreservesLostCaptureReentry() => Run(static async () =>
    {
        using var scope = new WindowScope(supported: false);
        var first = new Border();
        var second = new Border();
        var panel = new Grid();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var window = scope.Create(panel);
        var host = (CaptureWindowHost)window.NativeHost!;
        _ = first.CaptureMouse();
        first.LostMouseCapture += (_, _) => _ = second.CaptureMouse();
        _ = Mouse.Capture(null);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
        await Assert.That(host.Acquisitions).IsEqualTo(0);
        await Assert.That(host.Releases).IsEqualTo(0);
        await Assert.That(window.IsMouseCaptureWithin).IsTrue();
    });

    /// <summary>A host release callback can acquire replacement capture without the outer completion clearing it.</summary>
    /// <param name="sameOwner">Whether the replacement uses the same captured element.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task WindowReleasePreservesReentrantCapture(bool sameOwner) => Run(async () =>
    {
        using var scope = new WindowScope();
        var first = new Border();
        var second = sameOwner ? first : new Border();
        var panel = new Grid();
        _ = panel.Children.Add(first);
        if (!sameOwner)
        {
            _ = panel.Children.Add(second);
        }

        var window = scope.Create(panel);
        var host = (CaptureWindowHost)window.NativeHost!;
        _ = first.CaptureMouse();
        host.Releasing = () =>
        {
            host.Releasing = null;
            _ = second.CaptureMouse();
        };
        _ = Mouse.Capture(null);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
        await Assert.That(second.IsMouseCaptured).IsTrue();
        await Assert.That(window.IsMouseCaptureWithin).IsTrue();
    });

    /// <summary>Custom-host release failure propagates after retiring its matching logical ownership.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task WindowReleaseFailureStillRetiresLogicalCapture() => Run(static async () =>
    {
        using var scope = new WindowScope();
        var target = new Border();
        var window = scope.Create(target);
        var host = (CaptureWindowHost)window.NativeHost!;
        _ = target.CaptureMouse();
        var expected = new InvalidOperationException("The custom host release failed.");
        host.ReleaseFailure = expected;
        Exception? observed = null;
        try
        {
            _ = Mouse.Capture(null);
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(target.IsMouseCaptured).IsFalse();
        await Assert.That(window.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>Closing the provider source retires its capture while preserving another active source.</summary>
    /// <param name="supported">Whether the optional native capability is enabled.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task WindowSourceRetirementPreservesOtherActiveSource(bool supported) => Run(async () =>
    {
        using var scope = new WindowScope(supported);
        var target = new Border();
        var first = scope.Create(target);
        var second = scope.Create(new Border());
        _ = target.CaptureMouse();
        WindowPointerRouter.SourceActivated(second);
        var secondSource = PresentationSource.FromVisual(second);
        first.Close();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(target.IsMouseCaptured).IsFalse();
        await Assert.That(Mouse.PrimaryDevice.ActiveSource).IsSameReferenceAs(secondSource);
    });

    /// <summary>Owns temporary presentation-host registration and windows whose hosts have no desktop surface.</summary>
    private sealed class WindowScope : IDisposable
    {
        /// <summary>The finite layout extent of each test window.</summary>
        private const double Extent = 40;

        /// <summary>The factory restored after the test.</summary>
        private readonly IPresentationHostFactory? _previousFactory = PresentationRuntime.HostFactory;

        /// <summary>The windows this scope must close.</summary>
        private readonly List<Window> _windows = [];

        /// <summary>Initializes a new instance of the <see cref="WindowScope"/> class.</summary>
        /// <param name="supported">Whether the optional native capability is enabled.</param>
        internal WindowScope(bool supported = true) => PresentationRuntime.HostFactory = new CaptureWindowFactory(supported);

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                _ = Mouse.Capture(null);
                foreach (var window in _windows)
                {
                    window.Close();
                }
            }
            finally
            {
                PresentationRuntime.HostFactory = _previousFactory;
            }
        }

        /// <summary>Shows a tree through a host that creates no native window.</summary>
        /// <param name="content">The test content.</param>
        /// <returns>The presented window.</returns>
        internal Window Create(UIElement content)
        {
            var window = new Window { Width = Extent, Height = Extent, Content = content };
            _windows.Add(window);
            window.Show();
            return window;
        }
    }

    /// <summary>Creates optional capture hosts without creating desktop applications.</summary>
    /// <param name="supported">Whether capture is supported.</param>
    private sealed class CaptureWindowFactory(bool supported) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new CaptureWindowHost(supported);
    }

    /// <summary>Supplies deterministic acquisition, reentrant release and host failures.</summary>
    /// <param name="supported">Whether its optional native capability is enabled.</param>
    private sealed class CaptureWindowHost(bool supported) : IWindowHost, IMouseCaptureWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public bool SupportsMouseCapture => supported;

        /// <summary>Gets the acquisition count.</summary>
        internal int Acquisitions { get; private set; }

        /// <summary>Gets the release count.</summary>
        internal int Releases { get; private set; }

        /// <summary>Gets or sets the reentrant native-release callback.</summary>
        internal Action? Releasing { get; set; }

        /// <summary>Gets or sets the custom host release failure.</summary>
        internal Exception? ReleaseFailure { get; set; }

        /// <inheritdoc/>
        public bool TryCaptureMouse()
        {
            Acquisitions++;
            return IsOpen;
        }

        /// <inheritdoc/>
        public void ReleaseMouseCapture()
        {
            Releases++;
            Releasing?.Invoke();
            if (ReleaseFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
