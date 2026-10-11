// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using RPF.DesktopMenuValidation;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks actual software-rendered menu state and independently owned popup surfaces.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>Defines one fixed menu row's raster width.</summary>
    private const int MenuRowWidth = 160;

    /// <summary>Defines one fixed menu row's raster height.</summary>
    private const int MenuRowHeight = 30;

    /// <summary>Defines a point inside the default checked mark.</summary>
    private const int MenuMarkX = 8;

    /// <summary>Defines the checked mark's vertical center.</summary>
    private const int MenuMarkY = MenuRowHeight / 2;

    /// <summary>Defines the width of the column of the check mark that is searched for pixels.</summary>
    private const int MarkColumnWidth = 28;

    /// <summary>Defines the red channel below which a pixel is the dark check mark and not the tinted box around it.</summary>
    private const int DarkChannel = 0x60;

    /// <summary>Defines the red channel below which a pixel is the gray check mark of a disabled item and not the tinted box around it.</summary>
    private const int LightChannel = 0x90;

    /// <summary>Defines the gray of the background of the popup of a submenu.</summary>
    private const int PopupBackground = 0xF0;

    /// <summary>Checks activation, checked state and disabled state change the pixels of the check mark that the theme template draws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuCheckMarkPixelsTrackActivationAndDisabledState()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var item = new MenuItem { IsCheckable = true, Background = Brushes.White, Foreground = Brushes.Red };
            using var uncheckedImage = Render(item, MenuRowWidth, MenuRowHeight);
            item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });
            using var checkedImage = Render(item, MenuRowWidth, MenuRowHeight);
            item.IsEnabled = false;
            using var disabledImage = Render(item, MenuRowWidth, MenuRowHeight);
            item.IsChecked = false;
            using var clearedImage = Render(item, MenuRowWidth, MenuRowHeight);
            await Assert.That(CountMarkPixels(uncheckedImage, static _ => true)).IsEqualTo(0);
            await Assert.That(CountMarkPixels(checkedImage, static pixel => IsGray(pixel) && pixel.Red < DarkChannel)).IsGreaterThan(0);
            await Assert.That(CountMarkPixels(disabledImage, static pixel => IsGray(pixel) && pixel.Red < DarkChannel)).IsEqualTo(0);
            await Assert.That(CountMarkPixels(disabledImage, static pixel => IsGray(pixel) && pixel.Red is >= DarkChannel and < LightChannel)).IsGreaterThan(0);
            await Assert.That(CountMarkPixels(clearedImage, static _ => true)).IsEqualTo(0);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Checks keyboard navigation transfers visible selection to the newly focused item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuKeyboardNavigationTransfersHighlightPixels()
    {
        const int SecondPixel = MenuRowWidth + MenuMarkX;
        const int SurfaceWidth = MenuRowWidth * 2;
        var menu = new Menu();
        var first = new MenuItem { Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.White };
        var second = new MenuItem { Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.White };
        _ = menu.Items.Add(first);
        _ = menu.Items.Add(second);
        SKColor initialPixel;
        SKColor highlight;
        SKColor movedFirst;
        SKColor movedSecond;
        try
        {
            using var initial = Render(menu, SurfaceWidth, MenuRowHeight);
            first.DispatchPointerEntered(new(MenuMarkX, MenuMarkY));
            using var selected = Render(menu, SurfaceWidth, MenuRowHeight);
            first.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent, Source = first });
            using var moved = Render(menu, SurfaceWidth, MenuRowHeight);
            initialPixel = initial.GetPixel(MenuMarkX, MenuMarkY);
            highlight = selected.GetPixel(MenuMarkX, MenuMarkY);
            movedFirst = moved.GetPixel(MenuMarkX, MenuMarkY);
            movedSecond = moved.GetPixel(SecondPixel, MenuMarkY);
        }
        finally
        {
            _ = Keyboard.Focus(null);
            if (ReferenceEquals(Mouse.Captured, menu))
            {
                menu.ReleaseMouseCapture();
            }
        }

        var capturedMenu = ReferenceEquals(Mouse.Captured, menu);
        await Assert.That(initialPixel).IsEqualTo(SKColors.White);
        await Assert.That(highlight).IsNotEqualTo(SKColors.White);
        await Assert.That(highlight.Blue).IsGreaterThan(highlight.Red);
        await Assert.That(capturedMenu).IsFalse();
        await Assert.That(movedFirst).IsEqualTo(SKColors.White);
        await Assert.That(movedSecond).IsEqualTo(highlight);
    }

    /// <summary>Checks submenu arrow/checked pixels on their real owned windows and complete owner teardown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedMenusPaintOwnedPopupSurfacesAndCloseWithOwner()
    {
        const int SurfaceCount = 3;
        var previousHost = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        TextServices.Measurer = new SkiaTextMeasurer();
        var menu = new Menu();
        var file = new MenuItem { Header = "File", Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.White };
        var recent = new MenuItem { Header = "Recent", Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.White, Foreground = Brushes.Black };
        var leaf = new MenuItem { Header = "Pinned", Width = MenuRowWidth, Height = MenuRowHeight, IsCheckable = true, IsChecked = true, Background = Brushes.White, Foreground = Brushes.Black };
        _ = recent.Items.Add(leaf);
        _ = file.Items.Add(recent);
        _ = menu.Items.Add(file);
        var owner = new Window { Width = MenuRowWidth, Height = MenuRowHeight, Content = menu };
        try
        {
            owner.Show();
            using var ownerImage = Render(owner, MenuRowWidth, MenuRowHeight);
            file.IsSubmenuOpen = true;
            var firstPopup = host.Windows[^1];
            var ownsFirstPopup = ReferenceEquals(firstPopup.Owner, owner);
            using var branchImage = Render(firstPopup, MenuRowWidth, MenuRowHeight);
            CaptureMenuDiagnostic(branchImage, recent);
            var arrowPixels = CountMenuArrowPixels(branchImage);

            recent.IsSubmenuOpen = true;
            var secondPopup = host.Windows[^1];
            using var leafImage = Render(secondPopup, MenuRowWidth, MenuRowHeight);
            var nestedOwner = ReferenceEquals(secondPopup.Owner, firstPopup);
            recent.IsSubmenuOpen = false;
            recent.Items.Clear();
            using var noArrowImage = Render(firstPopup, MenuRowWidth, MenuRowHeight);
            CaptureMenuDiagnostic(noArrowImage, recent, "no-submenu-popup");
            owner.Close();
            await Assert.That(ownsFirstPopup).IsTrue();
            await Assert.That(firstPopup.IsVisible).IsFalse();
            await Assert.That(nestedOwner).IsTrue();
            await Assert.That(host.Windows.Count).IsEqualTo(SurfaceCount);
            await Assert.That(arrowPixels).IsGreaterThan(0);
            await Assert.That(CountMenuArrowPixels(noArrowImage)).IsEqualTo(0);
            await Assert.That(CountMarkPixels(leafImage, static pixel => IsGray(pixel) && pixel.Red < DarkChannel)).IsGreaterThan(0);
            await Assert.That(host.Hosts.TrueForAll(static candidate => !candidate.IsOpen)).IsTrue();
            await Assert.That(file.IsSubmenuOpen || recent.IsSubmenuOpen).IsFalse();
        }
        finally
        {
            try
            {
                CloseMenuOwner(owner);
            }
            finally
            {
                PresentationRuntime.HostFactory = previousHost;
                TextServices.Measurer = previousMeasurer;
            }
        }
    }

    /// <summary>Checks close callbacks can replace a branch and paint its new content without stale pixels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuCloseReentryPaintsReplacementBranch()
    {
        var previous = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        var menu = new Menu();
        var first = new MenuItem();
        var replacement = new MenuItem();
        _ = first.Items.Add(new MenuItem { Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.Red });
        _ = replacement.Items.Add(new MenuItem { Width = MenuRowWidth, Height = MenuRowHeight, Background = Brushes.Blue });
        _ = menu.Items.Add(first);
        var owner = new Window { Width = MenuRowWidth, Height = MenuRowHeight, Content = menu };
        try
        {
            owner.Show();
            using var ownerImage = Render(owner, MenuRowWidth, MenuRowHeight);
            first.IsSubmenuOpen = true;
            using var before = Render(host.Windows[^1], MenuRowWidth, MenuRowHeight);
            first.SubmenuClosed += (_, _) =>
            {
                menu.Items.Clear();
                _ = menu.Items.Add(replacement);
                menu.Measure(new(MenuRowWidth, MenuRowHeight));

                // A popup of the template opens once the menu item is loaded, which the dispatcher completes at the loaded priority.
                owner.UpdateLayout();
                owner.Dispatcher.Invoke(static () => { }, System.Windows.Threading.DispatcherPriority.Background);
                replacement.IsSubmenuOpen = true;
            };
            first.IsSubmenuOpen = false;
            using var after = Render(host.Windows[^1], MenuRowWidth, MenuRowHeight);
            await Assert.That(before.GetPixel(MenuMarkX, MenuMarkY)).IsEqualTo(SKColors.Red);
            await Assert.That(after.GetPixel(MenuMarkX, MenuMarkY)).IsEqualTo(SKColors.Blue);
            await Assert.That(replacement.IsSubmenuOpen).IsTrue();
        }
        finally
        {
            owner.Close();
            _ = Keyboard.Focus(null);
            PresentationRuntime.HostFactory = previous;
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Closes menu surfaces and settles detached text layout before the fixture restores text services.</summary>
    /// <param name="owner">The menu fixture's presentation root.</param>
    private static void CloseMenuOwner(Window owner)
    {
        owner.Close();
        _ = Keyboard.Focus(null);
        owner.UpdateLayout();
    }

    /// <summary>Determines whether a pixel has no hue, as the check mark that the theme draws in a gray text color.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>Whether its channels are equal.</returns>
    private static bool IsGray(SKColor pixel) => pixel.Red == pixel.Green && pixel.Green == pixel.Blue;

    /// <summary>Counts the pixels of the column of the check mark of an item that match a predicate and are not the white background of the item.</summary>
    /// <param name="image">The rendered item.</param>
    /// <param name="match">The predicate.</param>
    /// <returns>The number of matching pixels.</returns>
    private static int CountMarkPixels(SKBitmap image, Func<SKColor, bool> match)
    {
        var pixels = 0;
        for (var y = 0; y < MenuRowHeight; y++)
        {
            for (var x = 0; x < MarkColumnWidth; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel != SKColors.White && match(pixel))
                {
                    pixels++;
                }
            }
        }

        return pixels;
    }

    /// <summary>Counts antialiased foreground glyph pixels in the direction gutter, excluding the gray background of the popup, the header text and colored selection.</summary>
    /// <param name="image">The actual submenu surface.</param>
    /// <param name="diagnostic">Optional exact pixel coordinates and channel values.</param>
    /// <returns>The grayscale direction glyph pixels.</returns>
    private static int CountMenuArrowPixels(SKBitmap image, List<string>? diagnostic = null)
    {
        const int ArrowRegionWidth = 16;
        var pixels = 0;

        // The first row is the border of the popup.
        for (var y = 1; y < MenuRowHeight; y++)
        {
            for (var x = MenuRowWidth - ArrowRegionWidth; x < MenuRowWidth; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel.Red < byte.MaxValue && pixel.Red != PopupBackground && pixel.Red == pixel.Green && pixel.Green == pixel.Blue)
                {
                    pixels++;
                    diagnostic?.Add($"({x},{y}) RGBA={pixel.Red},{pixel.Green},{pixel.Blue},{pixel.Alpha}");
                }
            }
        }

        return pixels;
    }

    /// <summary>Preserves an optional real raster and drawing-command diagnostic for a failed visual regression.</summary>
    /// <param name="image">The actual popup raster.</param>
    /// <param name="item">The actual submenu header.</param>
    /// <param name="name">The diagnostic artifact stem.</param>
    private static void CaptureMenuDiagnostic(SKBitmap image, MenuItem item, string name = "nested-popup")
    {
        const int Quality = 100;
        var output = Environment.GetEnvironmentVariable("RPF_MENU_PIXEL_OUTPUT");
        if (string.IsNullOrEmpty(output))
        {
            return;
        }

        _ = Directory.CreateDirectory(output);
        using var snapshot = SKImage.FromBitmap(image);
        using var png = snapshot.Encode(SKEncodedImageFormat.Png, Quality);
        File.WriteAllBytes(Path.Combine(output, $"{name}.png"), png.ToArray());
        using var drawing = new DrawingRecorder();
        item.RenderDrawing(drawing);
        var commands = new List<string>
        {
            $"Bitmap {image.Width}x{image.Height}",
            item.RenderSize.ToString(System.Globalization.CultureInfo.InvariantCulture),
            item.Bounds.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        var count = CountMenuArrowPixels(image, commands);
        commands.Add($"Grayscale direction gutter pixels: {count}");
        foreach (var command in drawing.Commands)
        {
            commands.Add(command.ToString() ?? string.Empty);
        }

        File.WriteAllLines(Path.Combine(output, $"{name}-drawing.txt"), commands);
    }
}
