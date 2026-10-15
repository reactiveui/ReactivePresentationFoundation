// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RPF.DesktopMenuValidation;
using RPF.Presentation;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.SeparatorValidation;

/// <summary>Executes the actual portable source-SDK generated page against current product outputs.</summary>
internal static class Program
{
    /// <summary>Runs one bounded shared-page observation and saves actual owned popup rasters.</summary>
    /// <param name="args">The output directory.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ArgumentException("Supply one output directory.", nameof(args));
        }

        var output = Path.GetFullPath(args[0]);
        _ = Directory.CreateDirectory(output);
        var previousHost = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        TextServices.Measurer = new SkiaTextMeasurer();
        var owner = new SeparatorGeometry.MainWindow();
        try
        {
            owner.Show();
            Capture(owner, Path.Combine(output, "sdk-owner.png"));
            var observation = Observe(owner, host, output);
            owner.Close();
            var allHostsClosed = host.Hosts.TrueForAll(static candidate => !candidate.IsOpen);
            if (!allHostsClosed)
            {
                throw new InvalidOperationException("A generated-page host survived owner closure.");
            }

            Console.WriteLine(JsonSerializer.Serialize(new { passed = true, actualGeneratedPage = true, observation, allHostsClosed,
                scope = "Actual local source-SDK Portable Page targets and CPU Skia owned surfaces; no packaged SDK, OS screenshot or Microsoft runtime execution." }));
        }
        finally
        {
            owner.Close();
            _ = Keyboard.Focus(null);
            PresentationRuntime.HostFactory = previousHost;
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Compares the generated menu's real popup extent with and without its default separator.</summary>
    /// <param name="owner">The genuine generated shared window.</param>
    /// <param name="host">The actual deterministic desktop hosts.</param>
    /// <param name="output">The raster directory.</param>
    /// <returns>The actual measured and arranged geometry.</returns>
    private static object Observe(SeparatorGeometry.MainWindow owner, MenuRasterHost host, string output)
    {
        var menu = (Menu)((Grid)owner.Content!).Children[0];
        var branch = (MenuItem)menu.Items[0]!;
        var leaf = (MenuItem)branch.Items[0]!;
        var separator = (Separator)branch.Items[1]!;
        branch.IsSubmenuOpen = true;
        var popup = host.Windows[^1];
        Capture(popup, Path.Combine(output, "sdk-with-separator.png"));
        var width = popup.Width;
        var height = popup.Height;
        var itemHostDesired = ((FrameworkElement)popup.Content!).DesiredSize;
        var leafDesired = leaf.DesiredSize;
        var separatorDesired = separator.DesiredSize;
        var separatorRenderWidth = separator.RenderSize.Width;
        var owned = ReferenceEquals(popup.Owner, owner);
        branch.IsSubmenuOpen = false;
        _ = branch.Items.Remove(separator);
        branch.IsSubmenuOpen = true;
        var without = host.Windows[^1];
        Capture(without, Path.Combine(output, "sdk-without-separator.png"));
        if (!owned || width != without.Width || separatorRenderWidth != width || width >= host.Hosts[0].WorkArea.Width)
        {
            throw new InvalidOperationException("The actual SDK-generated menu did not retain content-sized separator geometry.");
        }

        return new { owned, width, height, itemHostDesired, leafDesired, separatorDesired, separatorRenderWidth,
            withoutSeparatorWidth = without.Width, workArea = host.Hosts[0].WorkArea };
    }

    /// <summary>Renders a real arranged owner or independent popup root to a lossless software-Skia PNG.</summary>
    /// <param name="window">The genuine window.</param>
    /// <param name="path">The screenshot path.</param>
    private static void Capture(Window window, string path)
    {
        const int Quality = 100;
        var width = checked((int)Math.Ceiling(window.Width));
        var height = checked((int)Math.Ceiling(window.Height));
        window.Measure(new(width, height));
        window.Arrange(new(0, 0, width, height));
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, Quality);
        File.WriteAllBytes(path, png.ToArray());
    }
}
