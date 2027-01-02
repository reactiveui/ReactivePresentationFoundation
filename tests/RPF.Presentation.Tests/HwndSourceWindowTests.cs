// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a source creates, drives and destroys the native window that the platform factory gives it, and that a shown window is presented by an <see cref="HwndSource"/>.</summary>
[NotInParallel]
public sealed class HwndSourceWindowTests
{
    /// <summary>The handle of the fake native window.</summary>
    private const int NativeHandle = 0x4242;

    /// <summary>The handle that the fake host of a shown window reports.</summary>
    private const int HostHandle = 0x5151;

    /// <summary>The width of the client area in pixels.</summary>
    private const int PixelWidth = 100;

    /// <summary>The height of the client area in pixels.</summary>
    private const int PixelHeight = 50;

    /// <summary>The width of the content.</summary>
    private const double ContentWidth = 40;

    /// <summary>The height of the content.</summary>
    private const double ContentHeight = 20;

    /// <summary>The scale of the fake monitor.</summary>
    private const double Scale = 2;

    /// <summary>The window style that the parameters ask for.</summary>
    private const int Style = 0x10CF0000;

    /// <summary>The class style that the parameters ask for.</summary>
    private const int ClassStyle = 0x0003;

    /// <summary>The parent window that the parameters name.</summary>
    private const int Parent = 0x7777;

    /// <summary>The horizontal position that the parameters ask for.</summary>
    private const int PositionX = 3;

    /// <summary>The vertical position that the parameters ask for.</summary>
    private const int PositionY = 4;

    /// <summary>The top of the rectangle that the system suggests.</summary>
    private const int SuggestedTop = 2;

    /// <summary>The extended style bit WS_EX_LAYERED.</summary>
    private const int Layered = 0x80000;

    /// <summary>The creation parameters reach the platform factory, and the handle of the source is the one of the native window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceCreatesTheNativeWindowFromItsParameters()
    {
        using var scope = new FakeScope();
        var parameters = new HwndSourceParameters("title", PixelWidth, PixelHeight) { WindowStyle = Style, WindowClassStyle = ClassStyle, ParentWindow = new(Parent) };
        parameters.SetPosition(PositionX, PositionY);
        using var source = new HwndSource(parameters);
        await Assert.That(scope.Factory.Parameters.WindowName).IsEqualTo("title");
        await Assert.That(scope.Factory.Parameters.Width).IsEqualTo(PixelWidth);
        await Assert.That(scope.Factory.Parameters.Height).IsEqualTo(PixelHeight);
        await Assert.That(scope.Factory.Parameters.WindowStyle & Style).IsEqualTo(Style);
        await Assert.That(scope.Factory.Parameters.WindowClassStyle).IsEqualTo(ClassStyle);
        await Assert.That(scope.Factory.Parameters.PositionX).IsEqualTo(PositionX);
        await Assert.That(scope.Factory.Parameters.PositionY).IsEqualTo(PositionY);
        await Assert.That(scope.Factory.Parameters.ParentWindow).IsEqualTo(new(Parent));
        await Assert.That(source.Handle).IsEqualTo(new(NativeHandle));
        await Assert.That(HwndSource.FromHwnd(new(NativeHandle))).IsSameReferenceAs(source);
    }

    /// <summary>Disposing the source destroys the native window and raises the event once, and a window destroyed by the platform disposes the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposeDestroysTheWindowAndADestroyedWindowDisposesTheSource()
    {
        using var scope = new FakeScope();
        var source = new HwndSource(new HwndSourceParameters("a"));
        var disposed = 0;
        source.Disposed += (_, _) => disposed++;
        source.Dispose();
        source.Dispose();
        await Assert.That(scope.Factory.Window!.DisposeCount).IsEqualTo(1);
        await Assert.That(disposed).IsEqualTo(1);
        await Assert.That(HwndSource.FromHwnd(new(NativeHandle))).IsNull();

        using var second = new HwndSource(new HwndSourceParameters("b"));
        var secondDisposed = 0;
        second.Disposed += (_, _) => secondDisposed++;
        scope.Factory.Client!.OnWindowDestroyed();
        await Assert.That(second.IsDisposed).IsTrue();
        await Assert.That(secondDisposed).IsEqualTo(1);
        await Assert.That(scope.Factory.Window!.DisposeCount).IsEqualTo(1);
    }

    /// <summary>The root visual is what the window presents, the target takes the resolution of the window, and a new root asks for a new frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootVisualIsPresentedAndTheTargetFollowsTheResolution()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("root", PixelWidth, PixelHeight));
        var invalidated = scope.Factory.Window!.Invalidations;
        var border = new Border();
        source.RootVisual = border;
        await Assert.That(scope.Factory.Client!.RootVisual).IsSameReferenceAs(border);
        await Assert.That(scope.Factory.Window.Invalidations).IsGreaterThan(invalidated);
        await Assert.That(source.CompositionTarget.TransformToDevice.M11).IsEqualTo(Scale);
        await Assert.That(source.CompositionTarget.TransformFromDevice.M22).IsEqualTo(1 / Scale);
        await Assert.That(border.RenderSize).IsEqualTo(new(PixelWidth / Scale, PixelHeight / Scale));
    }

    /// <summary>Size to content measures the content, reports it, and resizes the window in device pixels, as a client size when the source adjusts for the non-client area.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeToContentResizesTheWindowToTheContent()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("auto") { AdjustSizingForNonClientArea = true });
        Size? reported = null;
        var changed = 0;
        source.AutoResized += (_, e) => reported = e.Size;
        source.SizeToContentChanged += (_, _) => changed++;
        await Assert.That(source.SizeToContent).IsEqualTo(SizeToContent.WidthAndHeight);
        source.RootVisual = new Border { Width = ContentWidth, Height = ContentHeight };
        await Assert.That(reported).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(scope.Factory.Window!.Resizes[^1]).IsEqualTo((ContentWidth * Scale, ContentHeight * Scale, true));
        source.SizeToContent = SizeToContent.Manual;
        await Assert.That(changed).IsEqualTo(1);
        scope.Factory.Window.Resizes.Clear();
        source.RootVisual = new Border { Width = ContentWidth };
        await Assert.That(scope.Factory.Window.Resizes.Count).IsEqualTo(0);
    }

    /// <summary>Combining obsolete opacity with modern transparency is rejected before native creation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ConflictingTransparencyFlagsAreRejected()
    {
        using var scope = new FakeScope();
        await Assert.That(static () => new HwndSource(new HwndSourceParameters("conflict")
        {
            UsesPerPixelOpacity = true,
            UsesPerPixelTransparency = true,
        })).Throws<InvalidOperationException>();
    }

    /// <summary>Legacy opacity excludes children while modern transparency keeps them layered.</summary>
    /// <param name="legacy">Whether the obsolete property is requested.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ChildTransparencyUsesTheModernFlag(bool legacy)
    {
        const int childStyle = 0x40000000;
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("child")
        {
            WindowStyle = childStyle,
            UsesPerPixelOpacity = legacy,
            UsesPerPixelTransparency = !legacy,
        });
        await Assert.That(source.UsesPerPixelOpacity).IsEqualTo(!legacy);
        await Assert.That(scope.Factory.Parameters.ExtendedWindowStyle & Layered).IsEqualTo(legacy ? 0 : Layered);
    }

    /// <summary>Per-pixel opacity adds the layered style, reaches the target, and leaves a source without it unlayered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PerPixelOpacityAddsTheLayeredStyle()
    {
        using var scope = new FakeScope();
        using var layered = new HwndSource(new HwndSourceParameters("a") { UsesPerPixelOpacity = true });
        await Assert.That(scope.Factory.Parameters.ExtendedWindowStyle & Layered).IsEqualTo(Layered);
        await Assert.That(layered.UsesPerPixelOpacity).IsTrue();
        await Assert.That(layered.CompositionTarget.UsesPerPixelOpacity).IsTrue();
        using var plain = new HwndSource(new HwndSourceParameters("b") { ExtendedWindowStyle = Layered });
        await Assert.That(scope.Factory.Parameters.ExtendedWindowStyle & Layered).IsEqualTo(0);
        await Assert.That(plain.UsesPerPixelOpacity).IsFalse();
    }

    /// <summary>A change of the resolution raises the event, moves the device transforms, and tells the platform whether a handler took it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolutionChangeRaisesTheEventAndMovesTheTransforms()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("dpi", PixelWidth, PixelHeight));
        HwndDpiChangedEventArgs? received = null;
        source.DpiChanged += (_, e) =>
        {
            received = e;
            e.Handled = true;
        };
        var suggested = new Rect(1, SuggestedTop, PixelWidth, PixelHeight);
        var handled = scope.Factory.Client!.OnDpiChanged(Scale, Scale, 1, 1, suggested);
        await Assert.That(handled).IsTrue();
        await Assert.That(received!.OldDpi.DpiScaleX).IsEqualTo(Scale);
        await Assert.That(received.NewDpi.DpiScaleX).IsEqualTo(1);
        await Assert.That(received.SuggestedRect).IsEqualTo(suggested);
        await Assert.That(source.CompositionTarget.TransformToDevice.M11).IsEqualTo(1);
    }

    /// <summary>The visual tree reads the scale of the window while it connects, and hears about a change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualTreeHasTheScaleOfTheWindow()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("scale"));
        var child = new Border();
        var root = new Grid();
        _ = root.Children.Add(child);
        var connected = 0D;
        PresentationSource.AddSourceChangedHandler(child, (_, _) => connected = VisualTreeHelper.GetDpi(child).DpiScaleX);
        source.RootVisual = root;
        await Assert.That(connected).IsEqualTo(Scale);
        _ = scope.Factory.Client!.OnDpiChanged(Scale, Scale, 1, 1, default);
        await Assert.That(VisualTreeHelper.GetDpi(child).DpiScaleX).IsEqualTo(1);
    }

    /// <summary>The render mode and the background color of the target reach the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetSettingsReachTheWindow()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("target"));
        source.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
        source.CompositionTarget.BackgroundColor = Colors.Red;
        await Assert.That(scope.Factory.Window!.SoftwareOnly).IsTrue();
        await Assert.That(scope.Factory.Window.Background).IsEqualTo(Colors.Red);
        source.CompositionTarget.RenderMode = RenderMode.Default;
        await Assert.That(scope.Factory.Window.SoftwareOnly).IsFalse();
    }

    /// <summary>The pump of the application reaches the window of a live source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeWindowsArePumped()
    {
        using var scope = new FakeScope();
        using var source = new HwndSource(new HwndSourceParameters("pump"));
        HwndSourceRuntime.PumpWindows();
        await Assert.That(scope.Factory.Window!.PumpCount).IsEqualTo(1);
        source.Dispose();
        HwndSourceRuntime.PumpWindows();
        await Assert.That(scope.Factory.Window.PumpCount).IsEqualTo(1);
    }

    /// <summary>A warmed pump of the windows of live sources allocates nothing, so a frame of the application does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AWarmedPumpOfTheSourcesAllocatesNothing()
    {
        const int Pumps = 256;
        using var scope = new FakeScope();
        using var first = new HwndSource(new HwndSourceParameters("first"));
        using var second = new HwndSource(new HwndSourceParameters("second"));
        for (var i = 0; i < Pumps; i++)
        {
            HwndSourceRuntime.PumpWindows();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Pumps; i++)
        {
            HwndSourceRuntime.PumpWindows();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>A shown window is presented by an HwndSource that holds the window and its target, and that is found by the handle of the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShownWindowIsPresentedByAnHwndSource()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var host = new HwndHost();
            PresentationRuntime.HostFactory = new HwndHostFactory(host);
            var window = new Window { Width = ContentWidth, Height = ContentHeight };
            window.Show();
            var source = PresentationSource.FromVisual(window) as HwndSource;
            var found = HwndSource.FromHwnd(new(HostHandle));
            var target = source?.CompositionTarget.RootVisual;
            var root = source?.RootVisual;
            var handle = source?.Handle;
            window.Close();
            return (isSource: source is not null, sameFound: ReferenceEquals(found, source), target, root, handle);
        });

        await Assert.That(result.isSource).IsTrue();
        await Assert.That(result.sameFound).IsTrue();
        await Assert.That(result.handle).IsEqualTo(new(HostHandle));
        await Assert.That(result.root).IsNotNull();
        await Assert.That(result.target).IsSameReferenceAs(result.root);
    }

    /// <summary>A window host that has window messages receives the hook of the source, and loses it when the last hook goes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HooksOfAShownWindowReachItsHost()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var host = new HwndHost();
            PresentationRuntime.HostFactory = new HwndHostFactory(host);
            var window = new Window { Width = ContentWidth, Height = ContentHeight };
            window.Show();
            var source = (HwndSource)PresentationSource.FromVisual(window)!;
            var before = host.Hook is null;
            var seen = 0;
            HwndSourceHook hook = (IntPtr hwnd, int msg, IntPtr wordParameter, IntPtr longParameter, ref bool handled) =>
            {
                seen = msg;
                handled = true;
                return new(HostHandle);
            };
            source.AddHook(hook);
            var connected = host.Hook is not null;
            var handledByHook = false;
            var answer = host.Hook!(new(HostHandle), 0x0F, IntPtr.Zero, IntPtr.Zero, ref handledByHook);
            source.RemoveHook(hook);
            var after = host.Hook is null;
            window.Close();
            return (before, connected, seen, handledByHook, answer, after);
        });

        await Assert.That(result.before).IsTrue();
        await Assert.That(result.connected).IsTrue();
        await Assert.That(result.seen).IsEqualTo(0x0F);
        await Assert.That(result.handledByHook).IsTrue();
        await Assert.That(result.answer).IsEqualTo(new(HostHandle));
        await Assert.That(result.after).IsTrue();
    }

    /// <summary>Installs a fake factory for the duration of a test.</summary>
    internal sealed class FakeScope : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="FakeScope"/> class and installs its factory.</summary>
        internal FakeScope() => HwndSourceRuntime.WindowFactory = Factory;

        /// <summary>Gets the installed factory.</summary>
        internal FakeFactory Factory { get; } = new();

        /// <inheritdoc/>
        public void Dispose() => HwndSourceRuntime.WindowFactory = null;
    }

    /// <summary>Creates fake native windows and keeps what it was asked for.</summary>
    internal sealed class FakeFactory : IHwndSourceWindowFactory
    {
        /// <summary>Gets the parameters of the last window.</summary>
        internal HwndSourceParameters Parameters { get; private set; }

        /// <summary>Gets the last window that was created.</summary>
        internal FakeWindow? Window { get; private set; }

        /// <summary>Gets the client of the last window.</summary>
        internal IHwndSourceWindowClient? Client { get; private set; }

        /// <inheritdoc/>
        public IHwndSourceWindow? Create(HwndSourceParameters parameters, IHwndSourceWindowClient client)
        {
            Parameters = parameters;
            Client = client;
            Window = new(client);
            return Window;
        }
    }

    /// <summary>A native window that records what the source asks of it.</summary>
    /// <param name="client">The source the window belongs to.</param>
    internal sealed class FakeWindow(IHwndSourceWindowClient client) : IHwndSourceWindow
    {
        /// <inheritdoc/>
        nint IHwndSourceWindow.Handle => NativeHandle;

        /// <inheritdoc/>
        public bool SupportsWindowMessages => true;

        /// <inheritdoc/>
        public double DpiScaleX => Scale;

        /// <inheritdoc/>
        public double DpiScaleY => Scale;

        /// <inheritdoc/>
        public int ClientWidth => HwndSourceWindowTests.PixelWidth;

        /// <inheritdoc/>
        public int ClientHeight => HwndSourceWindowTests.PixelHeight;

        /// <summary>Gets how many times the window was invalidated.</summary>
        internal int Invalidations { get; private set; }

        /// <summary>Gets how many times the window was pumped.</summary>
        internal int PumpCount { get; private set; }

        /// <summary>Gets how many times the window was disposed.</summary>
        internal int DisposeCount { get; private set; }

        /// <summary>Gets whether the window is drawn without the graphics processor.</summary>
        internal bool SoftwareOnly { get; private set; }

        /// <summary>Gets the background color.</summary>
        internal Color Background { get; private set; }

        /// <summary>Gets the sizes the window was resized to.</summary>
        internal List<(double Width, double Height, bool IsClientSize)> Resizes { get; } = [];

        /// <summary>Gets or sets the message that the window sends to the hooks while it is destroyed.</summary>
        internal int? DestroyMessage { get; set; }

        /// <inheritdoc/>
        public void Invalidate() => Invalidations++;

        /// <inheritdoc/>
        public void Pump() => PumpCount++;

        /// <inheritdoc/>
        public void Resize(int pixelWidth, int pixelHeight, bool isClientSize) => Resizes.Add((pixelWidth, pixelHeight, isClientSize));

        /// <inheritdoc/>
        public void SetSoftwareOnly(bool softwareOnly) => SoftwareOnly = softwareOnly;

        /// <inheritdoc/>
        public void SetBackgroundColor(Color color) => Background = color;

        /// <inheritdoc/>
        public void Dispose()
        {
            DisposeCount++;
            if (DestroyMessage is { } message && DisposeCount == 1)
            {
                var handled = false;
                _ = client.OnWindowMessage(NativeHandle, message, 0, 0, ref handled);
            }
        }
    }

    /// <summary>A window host that has a native handle and offers its messages to a hook.</summary>
    private sealed class HwndHost : IWin32WindowHost, IHwndMessageHookWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        IntPtr IWin32WindowHost.WindowHandle => IsOpen ? new(HostHandle) : IntPtr.Zero;

        /// <summary>Gets the hook that sees the messages of the host.</summary>
        internal HwndSourceHook? Hook { get; private set; }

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
        public void SetMessageHook(HwndSourceHook? hook) => Hook = hook;

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Gives every window the same host.</summary>
    /// <param name="host">The host.</param>
    private sealed class HwndHostFactory(HwndHost host) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => host;
    }
}
