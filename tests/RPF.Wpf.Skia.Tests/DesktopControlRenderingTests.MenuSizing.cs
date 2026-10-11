// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using RPF.DesktopMenuValidation;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks content-sized submenu geometry through actual owned popup roots.</summary>
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>A default separator fills its arranged row without forcing the popup to fill the work area.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuSeparatorPreservesContentSizedOwnedPopup()
    {
        const int OwnerWidth = 160;
        const int OwnerHeight = 30;
        var previousHost = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        TextServices.Measurer = new SkiaTextMeasurer();
        var branch = new MenuItem { Header = "File" };
        var leaf = new MenuItem { Header = "Longer menu action" };
        var separator = new Separator();
        _ = branch.Items.Add(leaf);
        _ = branch.Items.Add(separator);
        var menu = new Menu();
        _ = menu.Items.Add(branch);
        var owner = new Window { Width = OwnerWidth, Height = OwnerHeight, Content = menu };
        try
        {
            owner.Show();
            using var ownerImage = Render(owner, OwnerWidth, OwnerHeight);
            branch.IsSubmenuOpen = true;
            var withSeparator = host.Windows[^1];
            CaptureMenuSizing(withSeparator, "default-with-separator");
            var separatorWidth = separator.RenderSize.Width;
            var popupWidth = withSeparator.Width;
            branch.IsSubmenuOpen = false;
            branch.Items.Remove(separator);
            branch.IsSubmenuOpen = true;
            var withoutSeparator = host.Windows[^1];
            CaptureMenuSizing(withoutSeparator, "default-without-separator");
            await Assert.That(popupWidth).IsEqualTo(withoutSeparator.Width);
            await Assert.That(separatorWidth).IsEqualTo(leaf.RenderSize.Width);
            await Assert.That(popupWidth).IsGreaterThan(0);
            await Assert.That(popupWidth).IsLessThan(host.Hosts[0].WorkArea.Width);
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

    /// <summary>Records actual popup bounds and every retained visual's measured and arranged size.</summary>
    /// <param name="popup">The genuine independently owned window.</param>
    /// <param name="name">The diagnostic artifact stem.</param>
    private static void CaptureMenuSizing(Window popup, string name)
    {
        const int Quality = 100;
        const int OfferedWidth = 120;
        const int OfferedHeight = 24;
        var output = Environment.GetEnvironmentVariable("RPF_MENU_PIXEL_OUTPUT");
        if (string.IsNullOrEmpty(output))
        {
            return;
        }

        _ = Directory.CreateDirectory(output);
        using var bitmap = Render(popup, checked((int)Math.Ceiling(popup.Width)), checked((int)Math.Ceiling(popup.Height)));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        File.WriteAllBytes(Path.Combine(output, $"{name}.png"), png.ToArray());
        var rows = new List<string> { $"Popup Width={popup.Width}, Height={popup.Height}" };
        var standalone = new Separator();
        standalone.Measure(new(OfferedWidth, OfferedHeight));
        rows.Add($"Standalone separator offered {OfferedWidth}x{OfferedHeight}: Desired={standalone.DesiredSize}");
        AppendMenuSizing(popup, rows);
        File.WriteAllLines(Path.Combine(output, $"{name}.txt"), rows);
    }

    /// <summary>Records the public measured/arranged geometry of the real visual tree.</summary>
    /// <param name="visual">The current actual visual.</param>
    /// <param name="rows">The recorded geometry rows.</param>
    private static void AppendMenuSizing(DependencyObject visual, List<string> rows)
    {
        if (visual is FrameworkElement element)
        {
            rows.Add($"{element.GetType().Name}: Desired={element.DesiredSize}; Render={element.RenderSize}; Bounds={element.Bounds}");
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            AppendMenuSizing(VisualTreeHelper.GetChild(visual, index), rows);
        }
    }
}
