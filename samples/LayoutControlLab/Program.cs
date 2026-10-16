// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using RPF.Wpf.Skia;
using SkiaSharp;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Exports real layout, pixels, pointer checks and callback observations.</summary>
internal static class Program
{
    /// <summary>Runs the shared scenes and writes their actual observations.</summary>
    /// <param name="args">The optional output directory.</param>
    /// <returns>Zero when all geometry and template checks pass.</returns>
    [SuppressMessage("Style", "SST1449", Justification = "JSON on standard output is this headless example's machine-readable result contract.")]
    private static int Main(string[] args)
    {
        var output = args.Length == 0 ? Path.Combine(Environment.CurrentDirectory, "layout-output") : args[0];
        _ = Directory.CreateDirectory(output);
        var control = new LayoutProbeControl();
        var small = Capture(control, output, "small.png", new(G.SmallX, G.SmallY, G.SmallWidth, G.SmallHeight), SKColors.White, out var smallObservation);
        control.Extent = new(G.LargeWidth, G.LargeHeight);
        var resized = Capture(control, output, "resized.png", new(G.LargeX, G.LargeY, G.LargeWidth, G.LargeHeight), SKColors.Red, out var resizedObservation);
        var template = new TemplateProbeControl();
        using var templateBitmap = Paint(template);
        Save(templateBitmap, output, "template.png");
        var templatePassed = CheckTemplate(template, templateBitmap);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            small = smallObservation,
            resized = resizedObservation,
            template = DescribeTemplate(template, templateBitmap, templatePassed),
            output,
            passed = small && resized && templatePassed,
        }));
        return small && resized && templatePassed ? 0 : 1;
    }

    /// <summary>Captures actual red-control geometry and pixels before checking them.</summary>
    /// <param name="target">The real control.</param>
    /// <param name="output">The output directory.</param>
    /// <param name="fileName">The image name.</param>
    /// <param name="expectedBounds">The independently expected returned-size alignment.</param>
    /// <param name="expandedPixel">The expected pixel at the expansion sample.</param>
    /// <param name="observation">The actual measured result.</param>
    /// <returns>Whether the expected scene was painted.</returns>
    private static bool Capture(LayoutProbeControl target, string output, string fileName, in Rect expectedBounds, SKColor expandedPixel, out object observation)
    {
        using var bitmap = Paint(target);
        Save(bitmap, output, fileName);
        var insideHit = ReferenceEquals(VisualHitTester.HitTest(target, new(G.RedInsideX, G.RedSampleY)), target);
        var passed = target.Bounds.Equals(expectedBounds) && bitmap.GetPixel(G.ExpandedX, G.RedSampleY) == expandedPixel &&
            bitmap.GetPixel(G.RedInsideX, G.RedSampleY) == SKColors.Red && insideHit;
        observation = new
        {
            passed, bounds = target.Bounds, desired = target.DesiredSize, rendered = target.RenderSize, target.MeasureCalls, target.ArrangeCalls,
            insidePixel = bitmap.GetPixel(G.RedInsideX, G.RedSampleY).ToString(),
            expandedPixel = bitmap.GetPixel(G.ExpandedX, G.RedSampleY).ToString(),
            outsidePixel = bitmap.GetPixel(G.BackgroundSample, G.BackgroundSample).ToString(),
            insideHit,
            expandedHit = ReferenceEquals(VisualHitTester.HitTest(target, new(G.ExpandedX, G.RedSampleY)), target),
            outsideHit = ReferenceEquals(VisualHitTester.HitTest(target, new(G.OutsideX, G.RedSampleY)), target),
        };
        return passed;
    }

    /// <summary>Checks real template callbacks and independently selected raster samples.</summary>
    /// <param name="template">The actual template owner.</param>
    /// <param name="bitmap">Its raster output.</param>
    /// <returns>Whether automatic template layout produced the expected result.</returns>
    private static bool CheckTemplate(TemplateProbeControl template, SKBitmap bitmap) =>
        template.MeasureCalls == G.TemplateMeasureCalls && template.ArrangeCalls == 1 &&
        template.FactoryCalls == 1 && template.ApplicationCalls == 1 &&
        bitmap.GetPixel(G.TemplateInsideX, G.BackgroundSample) == SKColors.Blue &&
        bitmap.GetPixel(G.RedInsideX, G.BackgroundSample) == SKColors.White;

    /// <summary>Records raw template-child, callback and pixel results.</summary>
    /// <param name="template">The actual template owner.</param>
    /// <param name="bitmap">Its raster output.</param>
    /// <param name="passed">The independently checked outcome.</param>
    /// <returns>The inspectable result.</returns>
    private static object DescribeTemplate(TemplateProbeControl template, SKBitmap bitmap, bool passed) => new
    {
        passed, template.MeasureCalls, template.ArrangeCalls, template.FactoryCalls, template.ApplicationCalls,
        bounds = template.Bounds, desired = template.DesiredSize, rendered = template.RenderSize, childRendered = template.Child.RenderSize,
        insidePixel = bitmap.GetPixel(G.TemplateInsideX, G.BackgroundSample).ToString(),
        outsidePixel = bitmap.GetPixel(G.RedInsideX, G.BackgroundSample).ToString(),
        childHit = ReferenceEquals(VisualHitTester.HitTest(template, new(G.TemplateInsideX, G.BackgroundSample)), template.Child),
    };

    /// <summary>Writes a caller-owned raster as a PNG.</summary>
    /// <param name="bitmap">The raster to encode.</param>
    /// <param name="output">The destination directory.</param>
    /// <param name="fileName">The destination file name.</param>
    private static void Save(SKBitmap bitmap, string output, string fileName)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, G.PngQuality) ?? throw new InvalidOperationException("PNG encoding failed.");
        using var stream = File.Create(Path.Combine(output, fileName));
        encoded.SaveTo(stream);
    }

    /// <summary>Performs actual layout and software rasterization.</summary>
    /// <param name="target">The scene to arrange and paint.</param>
    /// <returns>The caller-owned raster.</returns>
    private static SKBitmap Paint(Control target)
    {
        target.Measure(new(G.SlotWidth, G.SlotHeight));
        target.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }
}
