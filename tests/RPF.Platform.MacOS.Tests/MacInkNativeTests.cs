// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks ink and stylus input with the mouse and tablet events AppKit delivers.</summary>
[NotInParallel]
public sealed class MacInkNativeTests
{
    /// <summary>The size of the ink surface.</summary>
    private const int Size = 240;

    /// <summary>The start of the stroke on both axes.</summary>
    private const double Start = 40;

    /// <summary>The end of the stroke on both axes.</summary>
    private const double End = 160;

    /// <summary>The distance between two events.</summary>
    private const double Step = 20;

    /// <summary>A mouse drag draws a stroke that is rendered, the eraser removes it and the selection finds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseDrawsSelectsAndErases()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, canvas) = CreateWindow();
            try
            {
                var native = WpfSession.Show(window);
                Drag(native);
                _ = WpfSession.PumpUntil(() => canvas.Strokes.Count != 0);
                var drawn = canvas.Strokes.Count;
                var bounds = drawn == 0 ? Rect.Empty : canvas.Strokes[0].GetBounds();
                var inside = Pixel(canvas, (int)(Start + Step));
                canvas.Select(canvas.Strokes);
                var selected = canvas.GetSelectedStrokes().Count;
                canvas.EditingMode = InkCanvasEditingMode.EraseByStroke;
                Drag(native);
                var erased = WpfSession.PumpUntil(() => canvas.Strokes.Count == 0);
                return (drawn, bounds, inside, selected, erased);
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.drawn).IsEqualTo(1);
        await Assert.That(result.bounds.Contains(new Point(Start, Start))).IsTrue();
        await Assert.That(result.bounds.Contains(new Point(End, End))).IsTrue();
        await Assert.That(result.inside).IsEqualTo(Colors.Red);
        await Assert.That(result.selected).IsEqualTo(1);
        await Assert.That(result.erased).IsTrue();
    }

    /// <summary>Tablet events raise the stylus events with their pressure, and the stroke keeps it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabletEventsBecomeStylusInput()
    {
        const double Pressure = 0.75;
        const double Tilt = 0.5;
        const double Tolerance = 0.01;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var (window, canvas) = CreateWindow();
            List<string> events = [];
            canvas.PreviewStylusDown += (_, args) => events.Add($"down {args.StylusDevice.TabletDevice.Type}");
            canvas.PreviewStylusUp += (_, _) => events.Add("up");
            try
            {
                var native = WpfSession.Show(window);
                var down = TabletEvents.Point(native, CGEventType.LeftMouseDown, Start, Start, Pressure, new(Tilt, 0));
                var target = ReferenceEquals(down.Window, native);
                NSApplication.SharedApplication.PostEvent(down, false);
                for (var at = Start + Step; at <= End; at += Step)
                {
                    NSApplication.SharedApplication.PostEvent(TabletEvents.Point(native, CGEventType.LeftMouseDragged, at, at, Pressure, new(Tilt, 0)), false);
                }

                NSApplication.SharedApplication.PostEvent(TabletEvents.Point(native, CGEventType.LeftMouseUp, End, End, 0, default), false);
                _ = WpfSession.PumpUntil(() => canvas.Strokes.Count != 0);
                var points = canvas.Strokes.Count == 0 ? [] : canvas.Strokes[0].StylusPoints;
                return (target, Events: string.Join(',', events), canvas.Strokes.Count, First: points.Count == 0 ? default : points[0]);
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.target).IsTrue();
        await Assert.That(result.Events).IsEqualTo("down Stylus,up");
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That((double)result.First.PressureFactor).IsEqualTo(Pressure).Within(Tolerance);
        await Assert.That(result.First.X).IsEqualTo(Start).Within(1);
        await Assert.That(result.First.Y).IsEqualTo(Start).Within(1);
    }

    /// <summary>Creates a window with an ink surface.</summary>
    /// <returns>The window and the surface.</returns>
    private static (Window Window, InkCanvas Canvas) CreateWindow()
    {
        const double PenWidth = 6;
        var canvas = new InkCanvas
        {
            Width = Size,
            Height = Size,
            Background = Brushes.White,
            DefaultDrawingAttributes = new() { Color = Colors.Red, Width = PenWidth, Height = PenWidth, IgnorePressure = true },
        };
        return (new() { Title = "Ink", SizeToContent = SizeToContent.WidthAndHeight, Content = canvas }, canvas);
    }

    /// <summary>Queues a drag along the diagonal.</summary>
    /// <param name="window">The Cocoa window.</param>
    private static void Drag(NSWindow window)
    {
        WpfSession.PostMouse(window, NSEventType.LeftMouseDown, Start, Start);
        for (var at = Start + Step; at <= End; at += Step)
        {
            WpfSession.PostMouse(window, NSEventType.LeftMouseDragged, at, at);
        }

        WpfSession.PostMouse(window, NSEventType.LeftMouseUp, End, End);
    }

    /// <summary>Renders the surface and reads a pixel of the diagonal.</summary>
    /// <param name="canvas">The surface.</param>
    /// <param name="at">The position on both axes.</param>
    /// <returns>The color.</returns>
    private static Color Pixel(InkCanvas canvas, int at)
    {
        const double Dpi = 96;
        const int BytesPerPixel = 4;
        var bitmap = new RenderTargetBitmap(Size, Size, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        var pixel = new byte[BytesPerPixel];
        bitmap.CopyPixels(new(at, at, 1, 1), pixel, BytesPerPixel, 0);
        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }
}
