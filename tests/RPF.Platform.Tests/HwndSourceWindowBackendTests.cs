// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Interop;
using RPF.Platform.MacOS;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Tests;

/// <summary>Verifies the native window of a window source against a fake backend: the creation values, the window messages, the pump and the drawing.</summary>
[NotInParallel]
public sealed class HwndSourceWindowBackendTests
{
    /// <summary>The message WM_NCDESTROY.</summary>
    private const uint NonClientDestroy = 0x0082;

    /// <summary>The message WM_SIZE.</summary>
    private const uint Size = 0x0005;

    /// <summary>The message WM_DPICHANGED.</summary>
    private const uint DpiChanged = 0x02E0;

    /// <summary>The message WM_PAINT.</summary>
    private const uint Paint = 0x000F;

    /// <summary>The message WM_SETFOCUS, which no source handles.</summary>
    private const uint SetFocus = 0x0007;

    /// <summary>The client width of the fake window.</summary>
    private const int Width = 64;

    /// <summary>The client height of the fake window.</summary>
    private const int Height = 32;

    /// <summary>The client width after the window doubled.</summary>
    private const int DoubleWidth = Width * 2;

    /// <summary>The client height after the window doubled.</summary>
    private const int DoubleHeight = Height * 2;

    /// <summary>The dots per inch of a monitor at twice the default scale.</summary>
    private const int DoubleDpi = 192;

    /// <summary>The dots per inch of a monitor at the default scale.</summary>
    private const int DefaultDpi = 96;

    /// <summary>The twice default scale.</summary>
    private const double DoubleScale = 2;

    /// <summary>The window style bit WS_CHILD.</summary>
    private const int ChildStyle = 0x40000000;

    /// <summary>The window style bit WS_VISIBLE.</summary>
    private const int VisibleStyle = 0x10000000;

    /// <summary>The number of bits of a word.</summary>
    private const int WordBits = 16;

    /// <summary>The extended window style bit WS_EX_LAYERED.</summary>
    private const int LayeredStyle = 0x80000;

    /// <summary>The class style that the parameters ask for.</summary>
    private const int ClassStyle = 3;

    /// <summary>The parent window that the parameters name.</summary>
    private const int ParentHandle = 9;

    /// <summary>The result that the source gives a handled message.</summary>
    private const int HandledResult = 7;

    /// <summary>The number of messages that the source was offered.</summary>
    private const int OfferedMessages = 2;

    /// <summary>The number of frames after the window grew.</summary>
    private const int Frames = 2;

    /// <summary>The first message parameter.</summary>
    private const int WordValue = 2;

    /// <summary>The second message parameter.</summary>
    private const int LongValue = 3;

    /// <summary>The left of the suggested rectangle.</summary>
    private const int SuggestedLeft = 1;

    /// <summary>The top of the suggested rectangle.</summary>
    private const int SuggestedTop = 2;

    /// <summary>The value of a fully opaque red pixel in the format the frame is drawn in.</summary>
    private const int OpaqueRedPixel = unchecked((int)0xFFFF0000);

    /// <summary>The parameters reach the backend as the creation of a window, with the default position kept as the default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametersBecomeTheCreationOfTheWindow()
    {
        var backend = new FakeBackend();
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        var parameters = new HwndSourceParameters("name", Width, Height)
        {
            WindowStyle = VisibleStyle | ChildStyle,
            WindowClassStyle = ClassStyle,
            ExtendedWindowStyle = LayeredStyle,
            ParentWindow = new(ParentHandle),
            UsesPerPixelOpacity = true,
        };
        using var window = factory.Create(parameters, new FakeClient());
        var creation = backend.Creation!;
        await Assert.That(window).IsNotNull();
        await Assert.That(creation.Name).IsEqualTo("name");
        await Assert.That(creation.Width).IsEqualTo(Width);
        await Assert.That(creation.Height).IsEqualTo(Height);
        await Assert.That(creation.X).IsEqualTo(NativeHwndSourceCreation.UseDefault);
        await Assert.That(creation.Style & (uint)(VisibleStyle | ChildStyle)).IsEqualTo((uint)(VisibleStyle | ChildStyle));
        await Assert.That(creation.ClassStyle).IsEqualTo((uint)ClassStyle);
        await Assert.That(creation.Parent).IsEqualTo((long)ParentHandle);
        await Assert.That(creation.IsChild).IsTrue();
        await Assert.That(creation.UsesPerPixelOpacity).IsTrue();
        await Assert.That(window!.Handle).IsEqualTo((nint)FakeBackend.NativeHandle);
        await Assert.That(window.ClientWidth).IsEqualTo(Width);
        await Assert.That(window.ClientHeight).IsEqualTo(Height);
    }

    /// <summary>A backend that cannot create the window gives no window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoWindowWhenTheBackendCreatesNone()
    {
        var backend = new FakeBackend { Fail = true };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        await Assert.That(factory.Create(new("none"), new FakeClient())).IsNull();
    }

    /// <summary>The hook of the window offers each message to the source first, and a handled message gets the result of the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledMessagesAreAnsweredByTheSource()
    {
        var backend = new FakeBackend();
        var client = new FakeClient { Handles = Paint, Answer = HandledResult };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("hook"), client);
        var hook = backend.Hook!;
        var handled = hook.TryHandle(1, Paint, WordValue, LongValue, out var result);
        await Assert.That(handled).IsTrue();
        await Assert.That(result).IsEqualTo((nint)HandledResult);
        await Assert.That(client.Messages[^1]).IsEqualTo(new(1, (int)Paint, WordValue, LongValue));
        await Assert.That(hook.TryHandle(1, SetFocus, 0, 0, out _)).IsFalse();
        await Assert.That(client.Messages.Count).IsEqualTo(OfferedMessages);
    }

    /// <summary>WM_SIZE reports the client size, once for the same size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeMessageReportsTheClientSize()
    {
        var backend = new FakeBackend();
        var client = new FakeClient();
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("size"), client);
        var packed = (nint)((DoubleHeight << WordBits) | DoubleWidth);
        _ = backend.Hook!.TryHandle(1, Size, 0, packed, out _);
        _ = backend.Hook.TryHandle(1, Size, 0, packed, out _);
        await Assert.That(client.Sizes.Count).IsEqualTo(1);
        await Assert.That(client.Sizes[0]).IsEqualTo(new(DoubleWidth, DoubleHeight));
        await Assert.That(window!.ClientWidth).IsEqualTo(DoubleWidth);
    }

    /// <summary>WM_DPICHANGED reports the new scale and the suggested rectangle, and the source decides whether the host moves the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DpiMessageReportsTheScaleAndTheSuggestedBounds()
    {
        var backend = new FakeBackend();
        var client = new FakeClient { DpiHandled = true };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("dpi"), client);
        var rect = new NativeRect[] { new() { Left = SuggestedLeft, Top = SuggestedTop, Right = SuggestedLeft + Width, Bottom = SuggestedTop + Height } };
        var pinned = GCHandle.Alloc(rect, GCHandleType.Pinned);
        try
        {
            var memory = pinned.AddrOfPinnedObject();
            var handled = backend.Hook!.TryHandle(1, DpiChanged, DoubleDpi, memory, out _);
            await Assert.That(handled).IsTrue();
            await Assert.That(client.Dpi!.NewScale).IsEqualTo(DoubleScale);
            await Assert.That(client.Dpi.OldScale).IsEqualTo(1.0);
            await Assert.That(client.Dpi.Bounds).IsEqualTo(new(SuggestedLeft, SuggestedTop, Width, Height));
            await Assert.That(window!.DpiScaleX).IsEqualTo(DoubleScale);
            client.DpiHandled = false;
            await Assert.That(backend.Hook.TryHandle(1, DpiChanged, DefaultDpi, memory, out _)).IsFalse();
        }
        finally
        {
            pinned.Free();
        }
    }

    /// <summary>The destruction of the window is reported to the source once, also when a hook handled the message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DestroyedWindowIsReportedOnce()
    {
        var backend = new FakeBackend();
        var client = new FakeClient { Handles = NonClientDestroy };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("destroy"), client);
        _ = backend.Hook!.TryHandle(1, NonClientDestroy, 0, 0, out _);
        _ = backend.Hook.TryHandle(1, NonClientDestroy, 0, 0, out _);
        await Assert.That(client.Destroyed).IsEqualTo(1);
    }

    /// <summary>The pump reports a change of the size and of the scale, draws the root visual and reports a closed window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PumpReportsChangesDrawsAndNoticesTheClose()
    {
        var backend = new FakeBackend { Messages = false };
        var border = new Border { Background = Brushes.Red };
        border.Measure(new(Width, Height));
        border.Arrange(new(0, 0, Width, Height));
        var client = new FakeClient { Root = border };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("pump"), client)!;
        window.Pump();
        await Assert.That(backend.Presented.Count).IsEqualTo(1);
        await Assert.That(backend.Presented[0].Width).IsEqualTo(Width);
        await Assert.That(backend.Presented[0].Height).IsEqualTo(Height);
        await Assert.That(backend.Presented[0].FirstPixel).IsEqualTo(OpaqueRedPixel);
        window.Pump();
        await Assert.That(backend.Presented.Count).IsEqualTo(1);
        backend.State = backend.State with { Width = DoubleWidth, Height = DoubleHeight };
        backend.Scale = DoubleScale;
        window.Pump();
        await Assert.That(client.Sizes[^1]).IsEqualTo(new(DoubleWidth, DoubleHeight));
        await Assert.That(client.Dpi!.NewScale).IsEqualTo(DoubleScale);
        await Assert.That(backend.Presented.Count).IsEqualTo(Frames);
        backend.State = backend.State with { Open = 0 };
        window.Pump();
        window.Pump();
        await Assert.That(client.Destroyed).IsEqualTo(1);
    }

    /// <summary>Resizing goes to the backend as a request for the client or the whole window, and disposing closes the window once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResizeAndDisposeReachTheBackend()
    {
        var backend = new FakeBackend();
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        var window = factory.Create(new("resize"), new FakeClient())!;
        window.Resize(Width, Height, isClientSize: true);
        window.Resize(0, Height, isClientSize: false);
        await Assert.That(backend.Resizes.Count).IsEqualTo(1);
        await Assert.That(backend.Resizes[0]).IsEqualTo(new(Width, Height, true));
        window.Dispose();
        window.Dispose();
        await Assert.That(backend.Closed).IsEqualTo(1);
    }

    /// <summary>A platform without window messages gives the window no hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoHookWhenThePlatformHasNoMessages()
    {
        var backend = new FakeBackend { Messages = false };
        var factory = new PlatformHwndSourceWindowFactory(backend, backend);
        using var window = factory.Create(new("none"), new FakeClient());
        await Assert.That(backend.Hook).IsNull();
        await Assert.That(window!.SupportsWindowMessages).IsFalse();
    }

    /// <summary>The style bits of a source become a window with a title bar, a sizing border and no taskbar button when they ask for them, and a child has no chrome.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleBitsBecomeTheChromeOfACocoaWindow()
    {
        var plain = new NativeHwndSourceCreation(0, 0, 0, 0, 0, Width, Height, "n", 0, false, false);
        var framed = plain with
        {
            Style = NativeHwndSourceCreation.CaptionStyle | NativeHwndSourceCreation.ThickFrameStyle,
            ExtendedStyle = NativeHwndSourceCreation.ToolWindowExtendedStyle,
            UsesPerPixelOpacity = true,
        };
        var minimizable = plain with { Style = NativeHwndSourceCreation.MinimizeBoxStyle };
        await Assert.That(MacSourceChrome.Of(plain, false)).IsEqualTo(new(WindowStyle.None, ResizeMode.NoResize, true, false));
        await Assert.That(MacSourceChrome.Of(framed, false)).IsEqualTo(new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, false, true));
        await Assert.That(MacSourceChrome.Of(minimizable, false).ResizeMode).IsEqualTo(ResizeMode.CanMinimize);
        await Assert.That(MacSourceChrome.Of(framed, true)).IsEqualTo(new(WindowStyle.None, ResizeMode.NoResize, false, true));
    }

    /// <summary>A window message that a source was offered.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Msg">The message.</param>
    /// <param name="WordParameter">The first parameter.</param>
    /// <param name="LongParameter">The second parameter.</param>
    private readonly record struct Message(long Window, int Msg, long WordParameter, long LongParameter);

    /// <summary>A size in device pixels.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    private readonly record struct PixelSize(int Width, int Height);

    /// <summary>A request to resize the window.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="IsClientSize">Whether the size is the one of the client area.</param>
    private readonly record struct ResizeRequest(int Width, int Height, bool IsClientSize);

    /// <summary>A frame that was handed to the window.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="FirstPixel">The first pixel.</param>
    private readonly record struct Frame(int Width, int Height, int FirstPixel);

    /// <summary>The source that a fake window reports to.</summary>
    private sealed class FakeClient : IHwndSourceWindowClient
    {
        /// <inheritdoc/>
        public Visual? RootVisual => Root;

        /// <summary>Gets or sets the visual that the window presents.</summary>
        internal Visual? Root { get; set; }

        /// <summary>Gets or sets the message that the source handles.</summary>
        internal uint Handles { get; set; }

        /// <summary>Gets or sets the result of a handled message.</summary>
        internal nint Answer { get; set; }

        /// <summary>Gets or sets whether the source takes a change of the resolution.</summary>
        internal bool DpiHandled { get; set; }

        /// <summary>Gets the messages the source was offered.</summary>
        internal List<Message> Messages { get; } = [];

        /// <summary>Gets the client sizes the source was told.</summary>
        internal List<PixelSize> Sizes { get; } = [];

        /// <summary>Gets the last change of the resolution.</summary>
        internal DpiChange? Dpi { get; private set; }

        /// <summary>Gets how often the window was reported destroyed.</summary>
        internal int Destroyed { get; private set; }

        /// <inheritdoc/>
        public nint OnWindowMessage(nint hwnd, int msg, nint wordParameter, nint longParameter, ref bool handled)
        {
            Messages.Add(new(hwnd, msg, wordParameter, longParameter));
            handled = (uint)msg == Handles;
            return handled ? Answer : 0;
        }

        /// <inheritdoc/>
        public void OnClientSizeChanged(int pixelWidth, int pixelHeight) => Sizes.Add(new(pixelWidth, pixelHeight));

        /// <inheritdoc/>
        public bool OnDpiChanged(double oldScaleX, double oldScaleY, double newScaleX, double newScaleY, Rect suggestedBounds)
        {
            Dpi = new(oldScaleX, newScaleX, suggestedBounds);
            return DpiHandled;
        }

        /// <inheritdoc/>
        public void OnWindowDestroyed() => Destroyed++;
    }

    /// <summary>A backend with one window that records what the host asks of it.</summary>
    private sealed class FakeBackend : InertWindowBackend, INativeHwndSourceBackend
    {
        /// <summary>The native handle the fake window reports.</summary>
        internal const int NativeHandle = 0x1234;

        /// <summary>The identity the fake backend gives its window.</summary>
        private const ulong Identity = 5;

        /// <inheritdoc/>
        public bool SupportsWindowMessages => Messages;

        /// <summary>Gets or sets the state that a poll reports.</summary>
        internal NativeWindowState State { get; set; } = new() { Width = Width, Height = Height, Open = 1 };

        /// <summary>Gets or sets the scale that the geometry reports.</summary>
        internal double Scale { get; set; } = 1;

        /// <summary>Gets or sets whether the backend refuses to create a window.</summary>
        internal bool Fail { get; set; }

        /// <summary>Gets or sets whether the backend has window messages.</summary>
        internal bool Messages { get; set; } = true;

        /// <summary>Gets the last creation.</summary>
        internal NativeHwndSourceCreation? Creation { get; private set; }

        /// <summary>Gets the hook the window was created with.</summary>
        internal INativeWindowMessageHook? Hook { get; private set; }

        /// <summary>Gets the frames that were presented.</summary>
        internal List<Frame> Presented { get; } = [];

        /// <summary>Gets the resizes that were requested.</summary>
        internal List<ResizeRequest> Resizes { get; } = [];

        /// <summary>Gets how often the window was closed.</summary>
        internal int Closed { get; private set; }

        /// <inheritdoc/>
        public override int Poll(ulong handle, out NativeWindowState state)
        {
            state = State;
            return 0;
        }

        /// <inheritdoc/>
        public override int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
        {
            geometry = new() { Scale = Scale };
            return 0;
        }

        /// <inheritdoc/>
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height)
        {
            Presented.Add(new((int)width, (int)height, Marshal.ReadInt32(pixels)));
            return 0;
        }

        /// <inheritdoc/>
        public override int Close(ulong handle)
        {
            Closed++;
            return 0;
        }

        /// <inheritdoc/>
        public ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook)
        {
            Creation = creation;
            Hook = hook;
            return Fail ? 0 : Identity;
        }

        /// <inheritdoc/>
        public nint GetNativeHandle(ulong identity) => NativeHandle;

        /// <inheritdoc/>
        public void SetMessageHook(ulong identity, INativeWindowMessageHook? hook) => Hook = hook;

        /// <inheritdoc/>
        public bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize)
        {
            if (pixelWidth <= 0)
            {
                return false;
            }

            Resizes.Add(new(pixelWidth, pixelHeight, isClientSize));
            return true;
        }
    }

    /// <summary>A change of the resolution that a source was told.</summary>
    /// <param name="OldScale">The scale before.</param>
    /// <param name="NewScale">The scale after.</param>
    /// <param name="Bounds">The rectangle the system suggests.</param>
    private sealed record DpiChange(double OldScale, double NewScale, Rect Bounds);
}
