// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using static RPF.Presentation.Tests.HwndHostFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an <see cref="HwndHost"/> builds, places, clips and destroys its native child window through the native host of its window.</summary>
[NotInParallel]
public sealed class HwndHostTests
{
    /// <summary>The left edge of the host in its canvas.</summary>
    private const double Left = 10;

    /// <summary>The top edge of the host in its canvas.</summary>
    private const double Top = 20;

    /// <summary>The width of the host.</summary>
    private const double HostWidth = 50;

    /// <summary>The height of the host.</summary>
    private const double HostHeight = 30;

    /// <summary>The display scale of the second bounds test.</summary>
    private const double Scale = 1.5;

    /// <summary>The size of the clipping border and of the clipped host.</summary>
    private const double BorderSize = 100;

    /// <summary>Half of <see cref="BorderSize"/>.</summary>
    private const double HalfBorder = 50;

    /// <summary>The size of a window that has room for every layout of the tests.</summary>
    private const double WindowSize = 300;

    /// <summary>The size of the canvas that holds a host.</summary>
    private const double CanvasSize = 200;

    /// <summary>Half of the size of a fake native window.</summary>
    private const double HalfNative = ChildHost.NativeSize / 2.0;

    /// <summary>The message WM_NCDESTROY.</summary>
    private const int NcDestroy = 0x82;

    /// <summary>The message WM_WINDOWPOSCHANGING.</summary>
    private const int WindowPosChanging = 0x46;

    /// <summary>A message that no hook handles.</summary>
    private const int PassMessage = 0x1000;

    /// <summary>A message that the first hook handles.</summary>
    private const int StopMessage = 0x1001;

    /// <summary>The result of the first hook.</summary>
    private const int FirstResult = 11;

    /// <summary>The result of the second hook.</summary>
    private const int SecondResult = 12;

    /// <summary>The flag SWP_NOSIZE.</summary>
    private const uint NoSize = 1;

    /// <summary>The flag SWP_NOMOVE.</summary>
    private const uint NoMove = 2;

    /// <summary>The flag SWP_NOCOPYBITS.</summary>
    private const uint NoCopyBits = 0x100;

    /// <summary>A value for the fields of a window position that the host overwrites.</summary>
    private const int Overwritten = 7;

    /// <summary>The left edge of the rectangle of the geometry test, in device independent units.</summary>
    private const double SampleX = 0.5;

    /// <summary>The top edge of the rectangle of the geometry test.</summary>
    private const double SampleY = 1.25;

    /// <summary>The width of the rectangle of the geometry test.</summary>
    private const double SampleWidth = 10.25;

    /// <summary>The height of the rectangle of the geometry test.</summary>
    private const double SampleHeight = 20.5;

    /// <summary>The expected left edge of the rectangle of the geometry test in device pixels at scale 1.5.</summary>
    private const double DeviceX = 1;

    /// <summary>The expected top edge in device pixels.</summary>
    private const double DeviceY = 2;

    /// <summary>The expected width in device pixels.</summary>
    private const double DeviceWidth = 15;

    /// <summary>The expected height in device pixels.</summary>
    private const double DeviceHeight = 31;

    /// <summary>A small extent of the intersection test.</summary>
    private const double Near = 10;

    /// <summary>A far offset of the intersection test.</summary>
    private const double Far = 20;

    /// <summary>The overlap of the intersection test.</summary>
    private const double Overlap = 5;

    /// <summary>The left edge of the origin of the relative rectangle test.</summary>
    private const double OriginX = 1;

    /// <summary>The top edge of the origin of the relative rectangle test.</summary>
    private const double OriginY = 2;

    /// <summary>The window is built for the handle of the native window when the element gets a source, and the native host attaches it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildsTheChildWindowWhenTheElementGetsAPresentationSource()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            var before = host.Handle;
            Open(window);
            var handle = host.Handle;
            var parents = host.BuiltFor.ToArray();
            var attaches = factory.Hosts[0].Calls.FindAll(static c => c.StartsWith("attach", StringComparison.Ordinal));
            window.Close();
            return (before, handle, parents, attaches);
        });

        await Assert.That(result.before).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.handle).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.parents.Length).IsEqualTo(1);
        await Assert.That(result.parents[0]).IsEqualTo((nint)ChildHost.ParentStep);
        await Assert.That(result.attaches.Count).IsEqualTo(1);
        await Assert.That(result.attaches[0]).IsEqualTo($"attach:{FakeHwndHost.ChildHandle}:{ChildHost.ParentStep}");
    }

    /// <summary>The element asks for the size the window was created with, limited by the available size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasuresToTheSizeTheWindowWasCreatedWith()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var panel = new StackPanel();
            _ = panel.Children.Add(host);
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = panel };
            Open(window);
            var open = host.DesiredSize;
            host.Measure(new(HalfNative, HalfNative));
            var limited = host.DesiredSize;
            window.Close();
            return (open, limited);
        });

        Size expectedOpen = new(ChildHost.NativeSize, ChildHost.NativeSize);
        Size expectedLimited = new(HalfNative, HalfNative);
        await Assert.That(result.open).IsEqualTo(expectedOpen);
        await Assert.That(result.limited).IsEqualTo(expectedLimited);
    }

    /// <summary>The bounds sent to the native window are the layout rectangle in device pixels at scale one and at a larger scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SendsTheBoundsInDevicePixelsAtScaleOneAndOneAndAHalf()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            var native = factory.Hosts[0];
            var atOne = native.LastBounds;
            VisualTreeHelper.SetRootDpi(window, new(Scale, Scale));
            window.UpdateLayout();
            var scaled = native.LastBounds;
            window.Close();
            return (atOne, scaled);
        });

        Rect expectedAtOne = new(Left, Top, HostWidth, HostHeight);
        Rect expectedScaled = new(Left * Scale, Top * Scale, HostWidth * Scale, HostHeight * Scale);
        await Assert.That(result.atOne).IsEqualTo(expectedAtOne);
        await Assert.That(result.scaled).IsEqualTo(expectedScaled);
    }

    /// <summary>An ancestor that clips to its bounds limits the part of the child window that shows, relative to the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipsTheChildWindowToAnAncestorThatClips()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost { Width = BorderSize, Height = BorderSize };
            Canvas.SetLeft(host, HalfBorder);
            var canvas = new Canvas { Width = CanvasSize, Height = CanvasSize };
            _ = canvas.Children.Add(host);
            var border = new Border
            {
                Width = BorderSize,
                Height = BorderSize,
                ClipToBounds = true,
                Child = canvas,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = border };
            Open(window);
            var native = factory.Hosts[0];
            var clipped = native.LastClip;
            border.ClipToBounds = false;
            window.UpdateLayout();
            host.UpdateWindowPos();
            var cleared = native.Calls[^1];
            window.Close();
            return (clipped, cleared);
        });

        Rect expectedClip = new(0, 0, HalfBorder, BorderSize);
        await Assert.That(result.clipped).IsEqualTo(expectedClip);
        await Assert.That(result.cleared).IsEqualTo("clip:none");
    }

    /// <summary>The child window is hidden while the element is collapsed and shown again with it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HidesTheChildWindowWhileTheElementIsCollapsed()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            var native = factory.Hosts[0];
            var shown = native.LastVisible;
            host.Visibility = Visibility.Collapsed;
            var hidden = native.LastVisible;
            host.Visibility = Visibility.Visible;
            window.UpdateLayout();
            var again = native.LastVisible;
            window.Close();
            return (shown, hidden, again);
        });

        await Assert.That(result.shown).IsTrue();
        await Assert.That(result.hidden).IsFalse();
        await Assert.That(result.again).IsTrue();
    }

    /// <summary>Disposing detaches the child window from the native window and destroys it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposeDetachesAndDestroysTheChildWindow()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            host.Dispose();
            host.Dispose();
            var handle = host.Handle;
            var destroyed = host.Destroyed.ToArray();
            var detaches = factory.Hosts[0].Calls.FindAll(static c => c.StartsWith("detach", StringComparison.Ordinal));
            window.Close();
            return (handle, destroyed, detaches);
        });

        await Assert.That(result.handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.destroyed.Length).IsEqualTo(1);
        await Assert.That(result.destroyed[0]).IsEqualTo((nint)FakeHwndHost.ChildHandle);
        await Assert.That(result.detaches.Count).IsEqualTo(1);
    }

    /// <summary>When the element leaves its window the child window is detached and kept, and it moves to the next window without being built again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReparentsTheChildWindowWhenTheSourceChanges()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var first = WindowWith(host, out var canvas);
            Open(first);
            canvas.Children.Remove(host);
            var parkedHandle = host.Handle;
            var parkedDestroyed = host.Destroyed.Count;
            var detaches = factory.Hosts[0].Calls.FindAll(static c => c.StartsWith("detach", StringComparison.Ordinal)).Count;
            var second = new Window { Width = WindowSize, Height = WindowSize, Content = host };
            Open(second);
            var movedHandle = host.Handle;
            var builds = host.BuiltFor.Count;
            var attaches = factory.Hosts[1].Calls.FindAll(static c => c.StartsWith("attach", StringComparison.Ordinal)).Count;
            first.Close();
            second.Close();
            return (parkedHandle, parkedDestroyed, detaches, movedHandle, builds, attaches);
        });

        await Assert.That(result.parkedHandle).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.parkedDestroyed).IsEqualTo(0);
        await Assert.That(result.detaches).IsEqualTo(1);
        await Assert.That(result.movedHandle).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.builds).IsEqualTo(1);
        await Assert.That(result.attaches).IsEqualTo(1);
    }

    /// <summary>A window that is not a child of the right parent is rejected with the exception messages of WPF.</summary>
    /// <param name="attach">The result the native host reports.</param>
    /// <param name="message">The message of the exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(NativeChildAttachResult.NotAWindow, "BuildWindowCore failed to return the hosted child window handle.")]
    [Arguments(NativeChildAttachResult.NotAChildWindow, "Hosted HWND must be a child window.")]
    [Arguments(NativeChildAttachResult.WrongParent, "Hosted HWND must be a child window of the specified parent.")]
    public async Task RejectsAWindowThatIsNotAChildOfTheParent(NativeChildAttachResult attach, string message)
    {
        var rejected = await OnUiThread(factory =>
        {
            factory.NextAttachResult = attach;
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            try
            {
                Open(window);
                return "none";
            }
            catch (InvalidOperationException error)
            {
                return error.Message;
            }
        });

        await Assert.That(rejected).IsEqualTo(message);
    }

    /// <summary>The window procedure runs first, then the hooks in the order they were added until one handles the message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunsTheWindowProcedureAndThenTheHooksUntilOneHandlesTheMessage()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var order = new List<string>();
            var handleSeenByHook = (IntPtr)FakeHwndHost.ChildHandle;
            host.MessageHook += (hwnd, msg, wordParameter, longParameter, ref handled) =>
            {
                order.Add("first");
                if (msg == NcDestroy)
                {
                    handleSeenByHook = host.Handle;
                }

                handled = msg == StopMessage;
                return FirstResult;
            };
            host.MessageHook += (hwnd, msg, wordParameter, longParameter, ref handled) =>
            {
                order.Add("second");
                return SecondResult;
            };
            var window = WindowWith(host, out _);
            Open(window);
            var hook = factory.Hosts[0].Hook!;
            var passedHandled = false;
            var passed = hook(FakeHwndHost.ChildHandle, PassMessage, 0, 0, ref passedHandled);
            var stoppedHandled = false;
            var stopped = hook(FakeHwndHost.ChildHandle, StopMessage, 0, 0, ref stoppedHandled);
            var destroyHandled = false;
            _ = hook(FakeHwndHost.ChildHandle, NcDestroy, 0, 0, ref destroyHandled);
            window.Close();
            return (order: string.Join(",", order), passed, passedHandled, stopped, stoppedHandled, handleSeenByHook);
        });

        await Assert.That(result.order).IsEqualTo("first,second,first,first,second");
        await Assert.That(result.passed).IsEqualTo((IntPtr)SecondResult);
        await Assert.That(result.passedHandled).IsFalse();
        await Assert.That(result.stopped).IsEqualTo((IntPtr)FirstResult);
        await Assert.That(result.stoppedHandled).IsTrue();
        await Assert.That(result.handleSeenByHook).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>A hook that is removed no longer sees messages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedHooksSeeNoMessages()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var calls = 0;
            HwndSourceHook hook = (hwnd, msg, wordParameter, longParameter, ref handled) =>
            {
                calls++;
                return IntPtr.Zero;
            };
            host.MessageHook += hook;
            host.MessageHook -= hook;
            var window = WindowWith(host, out _);
            Open(window);
            var outerHandled = false;
            _ = factory.Hosts[0].Hook!(FakeHwndHost.ChildHandle, PassMessage, 0, 0, ref outerHandled);
            window.Close();
            return calls;
        });

        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>The window procedure of the base class forgets the handle when the window is destroyed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBaseWindowProcedureForgetsTheHandleOnNcDestroy()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            var before = host.Handle;
            _ = host.CallWndProc(NcDestroy, 0);
            var after = host.Handle;
            window.Close();
            return (before, after);
        });

        await Assert.That(result.before).IsEqualTo((IntPtr)FakeHwndHost.ChildHandle);
        await Assert.That(result.after).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>A move or resize of the child window is forced to the rectangle layout assigned and the pixels are not copied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForcesTheAssignedRectangleOnWindowPosChanging()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            var position = new HwndHostWindowPos(0, 0, Overwritten, Overwritten, Overwritten, Overwritten, NoSize | NoMove);
            var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<HwndHostWindowPos>());
            try
            {
                Marshal.StructureToPtr(position, pointer, false);
                _ = host.CallWndProc(WindowPosChanging, pointer);
                var changed = Marshal.PtrToStructure<HwndHostWindowPos>(pointer);
                window.Close();
                return changed;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        });

        await Assert.That(result.X).IsEqualTo((int)Left);
        await Assert.That(result.Y).IsEqualTo((int)Top);
        await Assert.That(result.Width).IsEqualTo((int)HostWidth);
        await Assert.That(result.Height).IsEqualTo((int)HostHeight);
        await Assert.That(result.Flags).IsEqualTo(NoCopyBits);
    }

    /// <summary>Taking focus moves native focus into the child window, and the host reports focus within.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusMovesIntoTheChildWindow()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            var focused = host.Focus();
            var native = factory.Hosts[0].Focused;
            var within = ((IKeyboardInputSink)host).HasFocusWithin();
            window.Close();
            return (focused, native, within);
        });

        await Assert.That(result.focused).IsTrue();
        await Assert.That(result.native).IsTrue();
        await Assert.That(result.within).IsTrue();
    }

    /// <summary>The element follows the enabled state to the child window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisablingTheElementDisablesTheChildWindow()
    {
        var result = await OnUiThread(static factory =>
        {
            var host = new FakeHwndHost();
            var window = WindowWith(host, out _);
            Open(window);
            host.IsEnabled = false;
            var calls = factory.Hosts[0].Calls.FindAll(static c => c.StartsWith("enabled", StringComparison.Ordinal));
            window.Close();
            return calls;
        });

        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result[0]).IsEqualTo("enabled:False");
    }

    /// <summary>The browser renders without a native window and never asks the host to build one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBrowserStaysWindowless()
    {
        var result = await OnUiThread(static factory =>
        {
            var browser = new WebBrowser();
            var window = new Window { Width = WindowSize, Height = WindowSize, Content = browser };
            Open(window);
            var handle = browser.Handle;
            var calls = factory.Hosts[0].Calls.Count;
            window.Close();
            browser.Dispose();
            return (handle, calls);
        });

        await Assert.That(result.handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.calls).IsEqualTo(0);
    }

    /// <summary>The geometry helper rounds each edge half away from zero and intersects without negative sizes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryRoundsEdgesAndIntersects()
    {
        Rect sample = new(SampleX, SampleY, SampleWidth, SampleHeight);
        Rect expectedDevice = new(DeviceX, DeviceY, DeviceWidth, DeviceHeight);
        Rect square = new(0, 0, Near, Near);
        Rect apart = new(Far, Far, Overlap, Overlap);
        Rect shifted = new(Overlap, Overlap, Near, Near);
        Rect expectedOverlap = new(Overlap, Overlap, Overlap, Overlap);
        Rect origin = new(OriginX, OriginY, Far, Far);
        Rect expectedRelative = new(Overlap - OriginX, Overlap - OriginY, Overlap, Overlap);

        await Assert.That(HwndHostGeometry.ToDevice(sample, Scale, Scale)).IsEqualTo(expectedDevice);
        await Assert.That(HwndHostGeometry.Intersect(square, apart).Width).IsEqualTo(0);
        await Assert.That(HwndHostGeometry.Intersect(square, shifted)).IsEqualTo(expectedOverlap);
        await Assert.That(HwndHostGeometry.RelativeTo(expectedOverlap, origin)).IsEqualTo(expectedRelative);
    }

    /// <summary>Shows a window and runs its layout, which builds the hosted windows.</summary>
    /// <param name="window">The window.</param>
    private static void Open(Window window)
    {
        window.Show();
        window.UpdateLayout();
    }

    /// <summary>Builds a window whose content is a canvas that holds the host at a fixed place.</summary>
    /// <param name="host">The host element.</param>
    /// <param name="canvas">Receives the canvas.</param>
    /// <returns>The window, not yet shown.</returns>
    private static Window WindowWith(FakeHwndHost host, out Canvas canvas)
    {
        host.Width = HostWidth;
        host.Height = HostHeight;
        Canvas.SetLeft(host, Left);
        Canvas.SetTop(host, Top);
        canvas = new() { Width = CanvasSize, Height = CanvasSize, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        _ = canvas.Children.Add(host);
        return new() { Width = WindowSize, Height = WindowSize, Content = canvas };
    }
}
