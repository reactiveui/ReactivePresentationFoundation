// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TUnit.Core.Enums;

namespace DesktopParity;

/// <summary>Run this fixture alone with RPF_DESKTOP_PARITY=1 in both Windows executables.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[TUnit.Core.Executors.STAThreadExecutor]
public sealed partial class DesktopParityTests
{
    /// <summary>The height of the fixture window.</summary>
    private const int WindowHeight = 180;

    /// <summary>The width of the fixture window.</summary>
    private const int WindowWidth = 260;

    /// <summary>The width of the bitmap used for pixel comparisons.</summary>
    private const int CaptureWidth = 200;

    /// <summary>The height of the bitmap used for pixel comparisons.</summary>
    private const int CaptureHeight = 64;

    /// <summary>The logical dots per inch used by the fixtures.</summary>
    private const int StandardDpi = 96;

    /// <summary>Install desktop services only for an explicit standalone run.</summary>
    [Before(Test)]
    public void RequireDesktop()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive ||
            !string.Equals(Environment.GetEnvironmentVariable("RPF_DESKTOP_PARITY"), "1", StringComparison.Ordinal))
        {
            Skip.Test("Requires an isolated interactive Windows test process.");
        }

#if !WINDOWS
        WindowsWpfBootstrap.Initialize();
#endif
    }

    /// <summary>Compare both device matrices with the HWND DPI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeviceTransform()
    {
        const int PopupVisibleDisabled = unchecked((int)0x98000000);
        using var source = new HwndSource(new HwndSourceParameters("Device", StandardDpi, StandardDpi)
        {
            WindowStyle = PopupVisibleDisabled,
        });
        var target = source.CompositionTarget!;
        var scale = NativeMethods.GetDpiForWindow(source.Handle) / (double)StandardDpi;
        var forward = target.TransformToDevice;
        var inverse = target.TransformFromDevice;
        await Assert.That(scale).IsGreaterThan(0);
        await Assert.That(forward).IsEqualTo(new(scale, 0, 0, scale, 0, 0));
        await Assert.That(inverse).IsEqualTo(new(1 / scale, 0, 0, 1 / scale, 0, 0));
    }

    /// <summary>Check the close command and Fluent theme backdrop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Style", "SST1426", Justification = "The WPF0001 compiler diagnostic requires a pragma.")]
    public async Task Chrome()
    {
        const int SystemBackdropType = 38;
        const uint CloseCommand = 0xF060;
        const uint DisabledMenuFlags = 3;
        const int MainWindowBackdrop = 2;
        var result = Show(new Border(), static window =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            var menu = NativeMethods.GetSystemMenu(handle, 0);

#pragma warning disable WPF0001 // Exercise WPF's experimental theme contract.
            window.ThemeMode = ThemeMode.System;
            Pump();
            var hr = NativeMethods.DwmGetWindowAttribute(handle, SystemBackdropType, out var backdrop, sizeof(int));
            window.ThemeMode = ThemeMode.None;
#pragma warning restore WPF0001
            Pump();
            var reset = NativeMethods.DwmGetWindowAttribute(handle, SystemBackdropType, out var normal, sizeof(int));
            return (Menu: menu, Close: NativeMethods.GetMenuState(menu, CloseCommand, 0), Result: hr, Backdrop: backdrop, Reset: reset, Normal: normal);
        });
        await Assert.That(result.Menu).IsNotEqualTo(0);
        await Assert.That(result.Close & DisabledMenuFlags).IsEqualTo(0U);
        await Assert.That(result.Result).IsEqualTo(0);
        await Assert.That(result.Backdrop).IsEqualTo(MainWindowBackdrop);
        await Assert.That(result.Reset).IsEqualTo(0);
        await Assert.That(result.Normal).IsEqualTo(MainWindowBackdrop);
    }

    /// <summary>Delete a selection, overtype one character and scroll.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Editor()
    {
        const int DeleteLength = 2;
        const int ScrollLines = 80;
        var box = new TextBox { Text = "abcd", AcceptsReturn = true };
        var result = Show(box, window =>
        {
            box.Select(1, DeleteLength);
            EditingCommands.Delete.Execute(null, box);
            var deleted = box.Text;
            EditingCommands.ToggleInsert.Execute(null, box);
            box.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, box, "X"))
            {
                RoutedEvent = TextCompositionManager.TextInputEvent,
            });
            Pump();
            var replaced = box.Text;
            box.Text = new('\n', ScrollLines);
            window.UpdateLayout();
            box.PageDown();
            Pump();
            return (deleted, replaced, box.VerticalOffset);
        });
        await Assert.That(result.deleted).IsEqualTo("ad");
        await Assert.That(result.replaced).IsEqualTo("aX");
        await Assert.That(result.VerticalOffset).IsGreaterThan(0);
    }

    /// <summary>Find disjoint highlight regions across a direction change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSelection()
    {
        const int FontSize = 24;
        const int SelectionStart = 2;
        const int SelectionLength = 3;
        const int MinimumRuns = 2;
        var box = new TextBox
        {
            Text = "abc אבג def",
            IsInactiveSelectionHighlightEnabled = true,
            SelectionBrush = Brushes.Red,
            SelectionOpacity = 1,
            FontSize = FontSize,
        };
        var surface = new AdornerDecorator { Child = box };
        var runs = Show(surface, window =>
        {
            FocusManager.SetFocusedElement(window, box);
            _ = box.Focus();
            Pump();
            var before = Capture(surface);
            box.Select(SelectionStart, SelectionLength);
            Pump();
            surface.UpdateLayout();
            var pixels = Capture(surface);
            var maximum = 0;
            for (var y = 0; y < CaptureHeight; y++)
            {
                var count = 0;
                var inside = false;
                for (var x = 0; x < CaptureWidth; x++)
                {
                    var index = (y * CaptureWidth) + x;
                    var changed = pixels[index] != before[index];
                    if (changed && !inside)
                    {
                        count++;
                    }

                    inside = changed;
                }

                maximum = Math.Max(maximum, count);
            }

            return maximum;
        });
        await Assert.That(runs).IsGreaterThanOrEqualTo(MinimumRuns);
    }

    /// <summary>Measure paragraph offsets around a floater and explicit break.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockLayout()
    {
        const int Margin = 8;
        const int Padding = 4;
        const int Border = 2;
        const int LineHeight = 28;
        const int FloaterWidth = 40;
        var first = new Run("characteristically internationalization");
        var paragraph = new Paragraph(first)
        {
            Margin = new(Margin),
            Padding = new(Padding),
            BorderThickness = new(Border),
            BorderBrush = Brushes.Blue,
            LineHeight = LineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            IsHyphenationEnabled = true,
        };
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new Run("end"));
        var next = new Paragraph(new Run("clear")) { ClearFloaters = WrapDirection.Both, BreakPageBefore = true };
        paragraph.Inlines.InsertBefore(paragraph.Inlines.FirstInline!, new Floater(new Paragraph(new Run("F"))) { Width = FloaterWidth });
        var document = new FlowDocument(paragraph) { PagePadding = new(0) };
        document.Blocks.Add(next);
        var editor = new RichTextBox { Document = document, IsReadOnly = true };
        var result = Show(editor, window =>
        {
            window.UpdateLayout();

            return (
                First: first.ContentStart.GetCharacterRect(LogicalDirection.Forward),
                End: paragraph.ContentEnd.GetCharacterRect(LogicalDirection.Backward),
                Next: next.ContentStart.GetCharacterRect(LogicalDirection.Forward));
        });
        await Assert.That(result.First.IsEmpty).IsFalse();
        await Assert.That(result.End.IsEmpty).IsFalse();
        await Assert.That(result.Next.IsEmpty).IsFalse();
        await Assert.That(result.First.X).IsGreaterThanOrEqualTo(Margin + Padding + Border);
        await Assert.That(result.End.Y - result.First.Y).IsGreaterThanOrEqualTo(LineHeight);
        await Assert.That(result.Next.Y).IsGreaterThan(result.End.Y);
        await Assert.That(result.Next.Y).IsLessThan(WindowHeight);
    }

    /// <summary>Render the visual into a buffer of premultiplied pixels.</summary>
    /// <param name="visual">The visual to render.</param>
    /// <returns>The captured pixels in row order.</returns>
    private static uint[] Capture(Visual visual)
    {
        var bitmap = new RenderTargetBitmap(CaptureWidth, CaptureHeight, StandardDpi, StandardDpi, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new uint[CaptureWidth * CaptureHeight];
        bitmap.CopyPixels(pixels, CaptureWidth * sizeof(uint), 0);
        return pixels;
    }

    /// <summary>Show a temporary window and observe the laid out content.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="content">The content to host.</param>
    /// <param name="observe">The callback to run with the window open.</param>
    /// <returns>The result of the callback.</returns>
    private static T Show<T>(FrameworkElement content, Func<Window, T> observe)
    {
        var window = new Window { Content = content, Width = WindowWidth, Height = WindowHeight, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.UpdateLayout();
            Pump();
#if !WINDOWS
            ((PlatformWpfWindow)window.NativeHost!).Pump();
#endif
            content.UpdateLayout();
            return observe(window);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Drain queued dispatcher work through application idle.</summary>
    /// <param name="dispatcher">The window dispatcher, or null for the current dispatcher.</param>
    private static void Pump(Dispatcher? dispatcher = null) =>
        (dispatcher ?? Dispatcher.CurrentDispatcher).Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
}
