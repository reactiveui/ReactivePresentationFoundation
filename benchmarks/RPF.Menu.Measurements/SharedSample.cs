// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RPF.DesktopMenuValidation;
using RPF.Presentation;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.DesktopMenuMeasurements;

/// <summary>Renders the actual unchanged shared lab sources rather than a reconstructed menu scene.</summary>
internal static partial class Program
{
    /// <summary>Defines the lossless PNG encoder quality argument.</summary>
    private const int PngQuality = 100;

    /// <summary>Captures the actual shared sample, its actual popup roots and a live checkable action.</summary>
    /// <param name="output">The fresh process artifact directory.</param>
    /// <returns>The observed example behavior and host teardown.</returns>
    private static object CaptureSharedSample(string output)
    {
        var previous = PresentationRuntime.HostFactory;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        var owner = new DesktopControlLab.MainWindow();
        try
        {
            owner.Show();
            Capture(owner, Path.Combine(output, "shared-lab.closed.png"));
            var menu = FindMenu(owner) ?? throw new InvalidOperationException("The actual lab menu was not created.");
            var lab = FindHeader(menu, "Lab");
            var view = FindHeader(menu, "View");
            lab.IsSubmenuOpen = true;
            var firstPopup = host.Windows[^1];
            Capture(firstPopup, Path.Combine(output, "shared-lab.lab-menu.png"));
            var run = FindHeader(lab, "Run");
            run.IsSubmenuOpen = true;
            var nestedPopup = host.Windows[^1];
            Capture(nestedPopup, Path.Combine(output, "shared-lab.run-menu.png"));
            var ownsNested = ReferenceEquals(firstPopup.Owner, owner) && ReferenceEquals(nestedPopup.Owner, firstPopup);
            lab.IsSubmenuOpen = false;
            view.IsSubmenuOpen = true;
            var viewPopup = host.Windows[^1];
            Capture(viewPopup, Path.Combine(output, "shared-lab.view-checked.png"));
            var activity = FindHeader(view, "Show activity");
            var visibility = new Dictionary<FrameworkElement, Visibility>();
            CaptureVisibility(owner, visibility);
            activity.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = activity });
            var collapsedVisuals = CountCollapsedByAction(visibility);
            Capture(viewPopup, Path.Combine(output, "shared-lab.view-unchecked.png"));
            using var checkedPixels = SKBitmap.Decode(Path.Combine(output, "shared-lab.view-checked.png"));
            using var uncheckedPixels = SKBitmap.Decode(Path.Combine(output, "shared-lab.view-unchecked.png"));
            var changedPixels = CountChangedPixels(checkedPixels, uncheckedPixels);
            var toggledInPlace = !activity.IsChecked && view.IsSubmenuOpen && viewPopup.IsVisible;
            owner.Close();
            var allHostsClosed = host.Hosts.TrueForAll(static candidate => !candidate.IsOpen);
            if (!ownsNested || !toggledInPlace || !allHostsClosed || changedPixels == 0 || collapsedVisuals != 1)
            {
                throw new InvalidOperationException("The actual shared example failed menu ownership, toggle or teardown checks.");
            }

            return new
            {
                actualSharedMainWindow = true, actualGeneratedInteractionPage = true, ownsNested, toggledInPlace, changedPixels, collapsedVisuals, allHostsClosed,
                renderingScope = "Actual window and independent owned popup roots rendered with CPU Skia and fixed host geometry. No OS screenshot or Microsoft pixel oracle.",
            };
        }
        finally
        {
            owner.Close();
            _ = Keyboard.Focus(null);
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Finds an actual retained item by its visible shared sample header.</summary>
    /// <param name="owner">The actual menu or submenu owner.</param>
    /// <param name="header">The visible expected header.</param>
    /// <returns>The actual shared item.</returns>
    private static MenuItem FindHeader(ItemsControl owner, string header)
    {
        foreach (var item in owner.Items)
        {
            if (item is MenuItem menuItem && Equals(menuItem.Header, header))
            {
                return menuItem;
            }
        }

        throw new InvalidOperationException($"The shared menu header is missing: {header}");
    }

    /// <summary>Compares the actual encoded shared-example pixels before and after its checkable action.</summary>
    /// <param name="before">The checked view surface.</param>
    /// <param name="after">The unchecked view surface.</param>
    /// <returns>The number of changed pixels.</returns>
    private static int CountChangedPixels(SKBitmap before, SKBitmap after)
    {
        if (before.Width != after.Width || before.Height != after.Height)
        {
            throw new InvalidOperationException("The in-place check action changed popup dimensions.");
        }

        var changed = 0;
        for (var y = 0; y < before.Height; y++)
        {
            for (var x = 0; x < before.Width; x++)
            {
                if (before.GetPixel(x, y) != after.GetPixel(x, y))
                {
                    changed++;
                }
            }
        }

        return changed;
    }

    /// <summary>Records actual owner visuals before executing the shared application's checkable action.</summary>
    /// <param name="root">The current actual retained visual.</param>
    /// <param name="observed">The original actual visibility states.</param>
    private static void CaptureVisibility(DependencyObject root, Dictionary<FrameworkElement, Visibility> observed)
    {
        if (root is FrameworkElement element)
        {
            observed.Add(element, element.Visibility);
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            CaptureVisibility(VisualTreeHelper.GetChild(root, index), observed);
        }
    }

    /// <summary>Checks the real application click handler collapsed one previously visible owner visual.</summary>
    /// <param name="observed">The actual owner visuals and original states.</param>
    /// <returns>The actual visible-to-collapsed transitions.</returns>
    private static int CountCollapsedByAction(Dictionary<FrameworkElement, Visibility> observed)
    {
        var collapsed = 0;
        foreach (var pair in observed)
        {
            if (pair.Value == Visibility.Visible && pair.Key.Visibility == Visibility.Collapsed)
            {
                collapsed++;
            }
        }

        return collapsed;
    }

    /// <summary>Finds the real menu through the actual retained visual tree.</summary>
    /// <param name="root">The actual shared sample visual.</param>
    /// <returns>The first actual menu.</returns>
    private static Menu? FindMenu(DependencyObject root)
    {
        if (root is Menu menu)
        {
            return menu;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (FindMenu(VisualTreeHelper.GetChild(root, index)) is { } result)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>Captures a genuine arranged window root with explicit CPU rendering attribution.</summary>
    /// <param name="window">The actual owner or owned popup window.</param>
    /// <param name="path">The resulting PNG.</param>
    private static void Capture(Window window, string path)
    {
        var width = checked((int)Math.Ceiling(window.Width));
        var height = checked((int)Math.Ceiling(window.Height));
        window.Measure(new(width, height));
        window.Arrange(new(0, 0, width, height));
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        File.WriteAllBytes(path, png.ToArray());
    }
}
