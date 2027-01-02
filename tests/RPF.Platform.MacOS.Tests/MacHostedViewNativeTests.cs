// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using AppKit;
using CoreAnimation;
using CoreGraphics;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks Cocoa views that an HwndHost places in WPF content, and child sources.</summary>
[NotInParallel]
public sealed class MacHostedViewNativeTests
{
    /// <summary>The size of the client area.</summary>
    private const double ClientSize = 300;

    /// <summary>The distance of the host from the left edge.</summary>
    private const double HostLeft = 40;

    /// <summary>The distance of the host from the top edge.</summary>
    private const double HostTop = 50;

    /// <summary>The width of the host.</summary>
    private const double HostWidth = 120;

    /// <summary>The height of the host.</summary>
    private const double HostHeight = 30;

    /// <summary>The WS_VISIBLE style of a source.</summary>
    private const int VisibleStyle = 0x10000000;

    /// <summary>The key code of the A key.</summary>
    private const ushort KeyA = 0;

    /// <summary>A hosted view has the place WPF gives it and keeps its distance to the top when the window changes its height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedViewFollowsTheLayout()
    {
        const double Larger = 420;
        const double Moved = 90;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, host, canvas) = CreateWindow();
            try
            {
                var native = WpfSession.Show(window);
                var field = host.Field!;
                var first = TopLeft(field, native);
                var parented = ReferenceEquals(field.Superview, native.ContentView) && host.ParentHandle == native.ContentView!.Handle;
                var shown = !field.Hidden;
                window.Height += Larger - ClientSize;
                WpfSession.Pump();
                var taller = TopLeft(field, native);
                Canvas.SetLeft(host, Moved);
                WpfSession.Pump();
                var moved = TopLeft(field, native);
                host.Visibility = Visibility.Collapsed;
                WpfSession.Pump();
                var hidden = field.Hidden;
                host.Visibility = Visibility.Visible;
                WpfSession.Pump();
                var visible = !field.Hidden;
                canvas.Children.Remove(host);
                WpfSession.Pump();
                var parked = field.Superview is null;
                host.Dispose();
                return (first, parented, shown, taller, moved, hidden, visible, parked, host.IsDestroyed);
            }
            finally
            {
                window.Close();
            }
        });

        var expected = new Rect(HostLeft, HostTop, HostWidth, HostHeight);
        await Assert.That(result.first).IsEqualTo(expected);
        await Assert.That(result.parented).IsTrue();
        await Assert.That(result.shown).IsTrue();
        await Assert.That(result.taller).IsEqualTo(expected);
        await Assert.That(result.moved).IsEqualTo(new(Moved, HostTop, HostWidth, HostHeight));
        await Assert.That(result.hidden).IsTrue();
        await Assert.That(result.visible).IsTrue();
        await Assert.That(result.parked).IsTrue();
        await Assert.That(result.IsDestroyed).IsTrue();
    }

    /// <summary>An ancestor that clips its content also clips the hosted view, and a click on the hidden part reaches WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClippedPartIsHiddenAndLeavesClicksToWpf()
    {
        const double ClipWidth = 100;
        const double VisibleWidth = ClipWidth - HostLeft;
        const double Inset = 10;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, host, canvas) = CreateWindow();
            canvas.Width = ClipWidth;
            canvas.HorizontalAlignment = HorizontalAlignment.Left;
            canvas.ClipToBounds = true;
            var presses = 0;
            window.PreviewMouseLeftButtonDown += (_, _) => presses++;
            try
            {
                var native = WpfSession.Show(window);
                var field = host.Field!;
                var mask = (field.Layer?.Mask as CAShapeLayer)?.Path?.BoundingBox ?? default;
                var visible = Hit(native, HostLeft + Inset, HostTop + Inset);
                var hidden = Hit(native, ClipWidth + Inset, HostTop + Inset);
                Click(native, HostLeft + Inset, HostTop + Inset);
                WpfSession.Pump();
                var afterHosted = presses;
                Click(native, ClipWidth + Inset, HostTop + Inset);
                _ = WpfSession.PumpUntil(() => presses > 0);
                var inHost = visible is not null && visible.IsDescendantOf(field);
                return (Mask: new Rect(mask.X, mask.Y, mask.Width, mask.Height), inHost, InContent: ReferenceEquals(hidden, native.ContentView), afterHosted, presses);
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.Mask).IsEqualTo(new(0, 0, VisibleWidth, HostHeight));
        await Assert.That(result.inHost).IsTrue();
        await Assert.That(result.InContent).IsTrue();
        await Assert.That(result.afterHosted).IsEqualTo(0);
        await Assert.That(result.presses).IsEqualTo(1);
    }

    /// <summary>A hosted text field that was clicked receives the keys, and WPF receives them again after a click on its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeysGoToTheViewThatWasClicked()
    {
        const double Inset = 10;
        const double Outside = 200;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, host, canvas) = CreateWindow();
            var box = new TextBox { Width = HostWidth, Height = HostHeight };
            Canvas.SetLeft(box, Outside - Inset);
            Canvas.SetTop(box, Outside - Inset);
            _ = canvas.Children.Add(box);
            try
            {
                var native = WpfSession.Show(window);
                var field = host.Field!;
                Click(native, HostLeft + Inset, HostTop + Inset);
                _ = WpfSession.PumpUntil(() => field.CurrentEditor is not null);
                WpfSession.PostKey(native, "a", KeyA);
                _ = WpfSession.PumpUntil(() => field.StringValue.Length != 0);
                var typed = field.StringValue;
                var hostedText = box.Text;
                Click(native, Outside, Outside);
                WpfSession.Pump();
                WpfSession.PostKey(native, "a", KeyA);
                _ = WpfSession.PumpUntil(() => box.Text.Length != 0);
                return (typed, hostedText, box.Text, Last: field.StringValue);
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.typed).IsEqualTo("a");
        await Assert.That(result.hostedText).IsEmpty();
        await Assert.That(result.Text).IsEqualTo("a");
        await Assert.That(result.Last).IsEqualTo("a");
    }

    /// <summary>An HwndSource hosts a Cocoa view as a window does, and its transforms have the scale of the display.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceHostsViewsAndReportsTheDeviceTransforms()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            _ = WpfSession.Application;
            var host = new HostedTextField(HostWidth, HostHeight);
            var canvas = CreateCanvas(host);
            var scale = MacWindow.SystemScale();
            var size = (int)(ClientSize * scale);
            var parameters = new HwndSourceParameters("Source") { PositionX = 0, PositionY = 0, Width = size, Height = size, WindowStyle = VisibleStyle };
            using var source = new HwndSource(parameters) { RootVisual = canvas };
            WpfSession.Pump();
            var native = MacWindow.FromNativeHandle(source.Handle)!.CocoaWindow;
            var target = source.CompositionTarget!;
            var place = host.Field is { } field ? TopLeft(field, native) : Rect.Empty;
            var unit = target.TransformToDevice.Transform(new Point(1, 1));
            var back = target.TransformFromDevice.Transform(unit);
            host.Dispose();
            return (place, unit, back, Scale: (double)native.BackingScaleFactor);
        });

        await Assert.That(result.place).IsEqualTo(new(HostLeft, HostTop, HostWidth, HostHeight));
        await Assert.That(result.unit).IsEqualTo(new(result.Scale, result.Scale));
        await Assert.That(result.back).IsEqualTo(new(1, 1));
    }

    /// <summary>The composition target of a window has the scale of its display, and points convert to the logical screen position of the Cocoa window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowTargetMatchesTheBackingScale()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, _, _) = CreateWindow();
            try
            {
                var native = WpfSession.Show(window);
                var target = PresentationSource.FromVisual(window)!.CompositionTarget!;
                var client = native.ConvertRectToScreen(native.ContentView!.Frame);
                var origin = new Point(client.X, MacWindow.PrimaryScreenHeight() - client.Y - client.Height);
                return (Forward: target.TransformToDevice, Back: target.TransformFromDevice, Dpi: VisualTreeHelper.GetDpi(window).DpiScaleX, Scale: (double)native.BackingScaleFactor,
                    Screen: ((Visual)window.Content).PointToScreen(default), origin);
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.Forward).IsEqualTo(new(result.Scale, 0, 0, result.Scale, 0, 0));
        await Assert.That(result.Back).IsEqualTo(new(1 / result.Scale, 0, 0, 1 / result.Scale, 0, 0));
        await Assert.That(result.Dpi).IsEqualTo(result.Scale);
        await Assert.That(result.Screen).IsEqualTo(result.origin);
    }

    /// <summary>A child source that reaches outside its parent is cut off there, keeps its place when the parent grows and is whole again once it fits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildSourceIsClippedToItsParent()
    {
        const int ParentSize = 200;
        const int ChildSize = 100;
        const int Offset = 150;
        const int Inside = ParentSize - Offset;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var scale = MacWindow.SystemScale();
            using var parent = MacWindow.Create("Clip parent", ParentSize, ParentSize, show: false);
            var place = (int)(Offset * scale);
            var size = (int)(ChildSize * scale);
            var request = new NativeHwndSourceCreation(0, NativeHwndSourceCreation.ChildStyle, 0, place, place, size, size, "Child", parent.NativeHandle.ToInt64(), false, false);
            using var child = MacWindow.CreateSource(request);
            var mask = Mask(child);
            var clear = !child.CocoaWindow.IsOpaque;
            var before = Distance(parent, child);
            parent.CocoaWindow.SetContentSize(new(ParentSize + ChildSize, ParentSize + ChildSize));
            return (mask, clear, before, after: Distance(parent, child), Whole: child.CocoaWindow.ContentView!.Layer!.Mask is null, child.CocoaWindow.IsOpaque);
        });

        // The layer measures from the bottom, and the top left quarter is the visible part.
        await Assert.That(result.mask).IsEqualTo(new(0, ChildSize - Inside, Inside, Inside));
        await Assert.That(result.clear).IsTrue();
        await Assert.That(result.before).IsEqualTo(new(Offset, Offset));
        await Assert.That(result.after).IsEqualTo(new(Offset, Offset));
        await Assert.That(result.Whole).IsTrue();
        await Assert.That(result.IsOpaque).IsTrue();
    }

    /// <summary>Creates a window with a hosted text field.</summary>
    /// <returns>The window, the host and the panel that holds it.</returns>
    private static (Window Window, HostedTextField Host, Canvas Canvas) CreateWindow()
    {
        var host = new HostedTextField(HostWidth, HostHeight);
        var canvas = CreateCanvas(host);
        var root = new Grid { Width = ClientSize, Background = Brushes.White };
        _ = root.Children.Add(canvas);
        var window = new Window { Title = "Hosted", SizeToContent = SizeToContent.Width, Height = ClientSize + HostHeight, Content = root };
        return (window, host, canvas);
    }

    /// <summary>Creates a panel with a hosted text field.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The panel.</returns>
    private static Canvas CreateCanvas(HostedTextField host)
    {
        var canvas = new Canvas();
        Canvas.SetLeft(host, HostLeft);
        Canvas.SetTop(host, HostTop);
        _ = canvas.Children.Add(host);
        return canvas;
    }

    /// <summary>Queues a click of the left button.</summary>
    /// <param name="window">The Cocoa window.</param>
    /// <param name="left">The distance from the left edge.</param>
    /// <param name="top">The distance from the top edge.</param>
    private static void Click(NSWindow window, double left, double top)
    {
        WpfSession.PostMouse(window, NSEventType.LeftMouseDown, left, top);
        WpfSession.PostMouse(window, NSEventType.LeftMouseUp, left, top);
    }

    /// <summary>Gets the view that receives a click.</summary>
    /// <param name="window">The Cocoa window.</param>
    /// <param name="left">The distance from the left edge.</param>
    /// <param name="top">The distance from the top edge.</param>
    /// <returns>The view.</returns>
    private static NSView? Hit(NSWindow window, double left, double top)
    {
        var content = window.ContentView!;
        return content.HitTest(content.Superview!.ConvertPointFromView(new(left, content.Frame.Height - top), null));
    }

    /// <summary>Gets the place of a view measured from the top-left corner of the client area.</summary>
    /// <param name="view">The view.</param>
    /// <param name="window">The Cocoa window.</param>
    /// <returns>The place in points.</returns>
    private static Rect TopLeft(NSView view, NSWindow window)
    {
        var frame = view.Frame;
        return new(frame.X, window.ContentView!.Frame.Height - frame.Y - frame.Height, frame.Width, frame.Height);
    }

    /// <summary>Gets the visible part of a child source.</summary>
    /// <param name="child">The child source.</param>
    /// <returns>The bounds of the mask.</returns>
    private static Rect Mask(MacWindow child)
    {
        CGRect bounds = (child.CocoaWindow.ContentView!.Layer!.Mask as CAShapeLayer)?.Path?.BoundingBox ?? default;
        return new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    /// <summary>Gets the distance between the top-left corners of two client areas.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="child">The child.</param>
    /// <returns>The distance.</returns>
    private static Point Distance(MacWindow parent, MacWindow child)
    {
        var outer = parent.ClientOrigin();
        var inner = child.ClientOrigin();
        return new(inner.X - outer.X, inner.Y - outer.Y);
    }
}
