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
    /// <summary>The denominator used to center a returned content size within its allocated slot.</summary>
    private const int CenterDivisor = 2;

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
        var contentsPassed = CaptureContents(output, out var contentObservations);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            small = smallObservation,
            resized = resizedObservation,
            template = DescribeTemplate(template, templateBitmap, templatePassed),
            contentControls = contentObservations,
            output,
            passed = small && resized && templatePassed && contentsPassed,
        }));
        return small && resized && templatePassed && contentsPassed ? 0 : 1;
    }

    /// <summary>Exports replacement and base-forwarding content and item scenes before and after resizing.</summary>
    /// <param name="output">The PNG destination.</param>
    /// <param name="observations">All actual geometry, callbacks, pixels and hit identities.</param>
    /// <returns>Whether all ten real scenes produce their expected content.</returns>
    private static bool CaptureContents(string output, out object observations)
    {
        IContentLayoutProbe[] scenes =
        [
            new ContentLayoutProbe(), new UserLayoutProbe(), new ContentLayoutProbe(true), new UserLayoutProbe(true),
            new ItemsLayoutProbe(), new ItemsLayoutProbe(true), new HeaderedLayoutProbe(), new HeaderedLayoutProbe(true),
            new HeaderedContentLayoutProbe(), new HeaderedContentLayoutProbe(true),
        ];
        var actual = new List<object>();
        var passed = true;
        foreach (var scene in scenes)
        {
            var name = scene.Element.GetType().Name + (scene.ForwardToBase ? "-base" : "-replace");
            passed &= CaptureContent(scene, output, $"{name}-small.png", out var first);
            scene.Extent = new(G.LargeWidth, G.LargeHeight);
            passed &= CaptureContent(scene, output, $"{name}-resized.png", out var resized);
            actual.Add(new { name, first, resized });
        }

        observations = actual;
        return passed;
    }

    /// <summary>Records actual inherited callback output and checks geometry and hit targets independently.</summary>
    /// <param name="scene">The real content scene.</param>
    /// <param name="output">The PNG destination.</param>
    /// <param name="fileName">The image name.</param>
    /// <param name="observation">Raw inspectable results.</param>
    /// <returns>Whether the selected content mode produced the expected output.</returns>
    private static bool CaptureContent(IContentLayoutProbe scene, string output, string fileName, out object observation)
    {
        var target = scene.Element;
        using var bitmap = Paint(target);
        Save(bitmap, output, fileName);
        var expected = ExpectedContentBounds(scene);
        var point = ContentSamplePoint(scene);
        var expectedHit = scene.ForwardToBase ? CurrentChild(target) : target;
        var insidePixel = bitmap.GetPixel((int)point.X, (int)point.Y);
        var hit = VisualHitTester.HitTest(target, point);
        var outsidePixel = bitmap.GetPixel(G.OutsideX, G.RedSampleY);
        var passed = ContentGeometryMatches(target, scene, expected) &&
            insidePixel == (scene.ForwardToBase ? SKColors.Blue : SKColors.Red) && outsidePixel == SKColors.White &&
            ReferenceEquals(hit, expectedHit) && HeaderMatches(scene, bitmap);
        observation = new
        {
            passed, scene.ForwardToBase, scene.Extent, target.Bounds, target.DesiredSize, target.RenderSize, scene.MeasureCalls, scene.ArrangeCalls,
            insidePixel = insidePixel.ToString(), outsidePixel = outsidePixel.ToString(), hitMatches = ReferenceEquals(hit, expectedHit),
            outsideHit = VisualHitTester.HitTest(target, new(G.OutsideX, G.RedSampleY))?.GetType().Name,
            childRendered = ChildRenderedSize(target),
            headerRendered = HeaderRenderedSize(target),
            headerPixel = HeaderPixel(target, bitmap),
        };
        return passed;
    }

    /// <summary>Independently checks header pixels, size and hit identity when a header scene is selected.</summary>
    /// <param name="scene">The current real scene.</param>
    /// <param name="bitmap">The actual rendered raster.</param>
    /// <returns>Whether header work matches the application's base choice.</returns>
    private static bool HeaderMatches(IContentLayoutProbe scene, SKBitmap bitmap)
    {
        var header = CurrentHeader(scene.Element);
        if (header is null)
        {
            return true;
        }

        var pixel = bitmap.GetPixel(G.TemplateInsideX, G.BackgroundSample);
        return scene.ForwardToBase
            ? pixel == SKColors.Green && header.RenderSize == new Size(scene.Extent.Width, HeaderedLayoutProbe.HeaderHeight) &&
                ReferenceEquals(VisualHitTester.HitTest(scene.Element, new(G.TemplateInsideX, G.BackgroundSample)), header)
            : pixel == SKColors.White && header.RenderSize == default;
    }

    /// <summary>Chooses the same independent item/header-aware sample point.</summary>
    /// <param name="scene">The real scene mode.</param>
    /// <returns>The pixel and pointer sample position.</returns>
    private static Point ContentSamplePoint(IContentLayoutProbe scene) => scene.ForwardToBase
        ? new(G.TemplateInsideX, G.BackgroundSample + (scene is HeaderedLayoutProbe or HeaderedContentLayoutProbe ? HeaderedLayoutProbe.HeaderHeight : 0))
        : new(G.RedInsideX, G.RedSampleY);

    /// <summary>Records the current header's actual rendered extent.</summary>
    /// <param name="target">The real scene control.</param>
    /// <returns>The extent, or null in scenes without the headered probe.</returns>
    private static Size? HeaderRenderedSize(Control target) => CurrentHeader(target)?.RenderSize;

    /// <summary>Reads the retained header from either actual headered scene.</summary>
    /// <param name="target">The real scene control.</param>
    /// <returns>The header or null in scenes without a header.</returns>
    private static FrameworkElement? CurrentHeader(Control target) => target switch
    {
        HeaderedLayoutProbe { Header: FrameworkElement header } => header,
        HeaderedContentLayoutProbe { Header: FrameworkElement header } => header,
        _ => null,
    };

    /// <summary>Records the same independently chosen header raster sample.</summary>
    /// <param name="target">The real scene control.</param>
    /// <param name="bitmap">The actual raster.</param>
    /// <returns>The pixel text, or null outside headered scenes.</returns>
    private static string? HeaderPixel(Control target, SKBitmap bitmap) =>
        CurrentHeader(target) is not null ? bitmap.GetPixel(G.TemplateInsideX, G.BackgroundSample).ToString() : null;

    /// <summary>Computes the same independent returned-size alignment for the selected scene.</summary>
    /// <param name="scene">The actual content scene.</param>
    /// <returns>The expected allocated or centered bounds.</returns>
    private static Rect ExpectedContentBounds(IContentLayoutProbe scene) => scene.ForwardToBase
        ? new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight)
        : new(
            G.SlotX + ((G.SlotWidth - scene.Extent.Width) / CenterDivisor),
            G.SlotY + ((G.SlotHeight - scene.Extent.Height) / CenterDivisor),
            scene.Extent.Width,
            scene.Extent.Height);

    /// <summary>Checks actual desired/bounds geometry and both callback controls.</summary>
    /// <param name="target">The exact scene element.</param>
    /// <param name="scene">Its callback and extent observations.</param>
    /// <param name="expected">The independently calculated bounds.</param>
    /// <returns>Whether all original geometry controls hold.</returns>
    private static bool ContentGeometryMatches(Control target, IContentLayoutProbe scene, in Rect expected) =>
        target.Bounds.Equals(expected) && target.DesiredSize.Equals(scene.Extent) && scene.MeasureCalls > 0 && scene.ArrangeCalls > 0;

    /// <summary>Records the current real content child's render size when present.</summary>
    /// <param name="target">The actual scene control.</param>
    /// <returns>The child's size or null for replacement drawing.</returns>
    private static Size? ChildRenderedSize(Control target) => (CurrentChild(target) as FrameworkElement)?.RenderSize;

    /// <summary>Reads the actual child identity from the selected content or own-item scene.</summary>
    /// <param name="target">The real scene control.</param>
    /// <returns>The current child, or null in replacement scenes.</returns>
    private static object? CurrentChild(Control target) => target switch
    {
        ContentControl content => content.Content,
        ItemsControl items when items.Items.Count > 0 => items.Items[0],
        _ => null,
    };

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
        // Settle queued descendant invalidations before remeasuring the root with its existing constraint.
        target.UpdateLayout();
        target.Measure(new(G.SlotWidth, G.SlotHeight));
        target.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }
}
