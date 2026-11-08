// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks rendering boundaries for terminal text line guidelines.</summary>
public sealed class TerminalLineDrawingRenderingTests
{
    /// <summary>The output surface extent.</summary>
    private const int SurfaceSize = 16;

    /// <summary>The terminal paragraph width.</summary>
    private const double ParagraphWidth = 100;

    /// <summary>The drawing origin and child geometry extent.</summary>
    private const int OriginX = 4;

    /// <summary>The vertical drawing origin.</summary>
    private const int OriginY = 5;

    /// <summary>The font size and tab width.</summary>
    private const double FontSize = 12;

    /// <summary>The drawing graph depth limit.</summary>
    private const int MaximumDepth = 128;

    /// <summary>Checks a terminal line draws no pixels and leaves the canvas state intact.</summary>
    /// <param name="inversion">The selected axis inversion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InvertAxes.None)]
    [Arguments(InvertAxes.Horizontal)]
    [Arguments(InvertAxes.Vertical)]
    [Arguments(InvertAxes.Horizontal | InvertAxes.Vertical)]
    public async Task TerminalLineDrawsNoPixels(InvertAxes inversion)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), 0, ParagraphWidth, new ParagraphProperties(), null);
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            line.Draw(context, new(OriginX, OriginY), inversion);
        }

        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                await Assert.That(bitmap.GetPixel(x, y)).IsEqualTo(SKColors.White);
            }
        }
    }

    /// <summary>Checks cloned dynamic guidelines permit an empty group, but reject a subsequent child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonedDynamicGuidelinesOnlyPermitEmptyGroups()
    {
        var terminal = CreateTerminalGroup();
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        foreach (var copy in new[]
        {
            terminal.GuidelineSet!.Clone(),
            terminal.GuidelineSet.CloneCurrentValue(),
            (GuidelineSet)terminal.GuidelineSet.GetAsFrozen(),
            (GuidelineSet)terminal.GuidelineSet.GetCurrentValueAsFrozen(),
        })
        {
            DrawingGroup group = new() { GuidelineSet = copy };
            var visual = Record(group);
            canvas.Clear(SKColors.White);
            new SkiaVisualRenderer().Render(visual, canvas);
            await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
            await Assert.That(canvas.SaveCount).IsEqualTo(saved);
            group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new(0, 0, OriginX, OriginX))));
            await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
            await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        }
    }

    /// <summary>Checks public guidelines remain unsupported even on empty groups.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryGuidelinesRemainUnsupported()
    {
        var visual = Record(new DrawingGroup { GuidelineSet = new([0], null) });
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Checks the effective dynamic marker controls guideline acceptance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicGuidelinesUseCurrentMarkerValue()
    {
        var guidelines = CreateTerminalGroup().GuidelineSet!.Clone();
        DependencyProperty? marker = null;
        var values = guidelines.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            if (values.Current.Property.Name == "IsDynamic" && values.Current.Property.OwnerType == typeof(GuidelineSet))
            {
                marker = values.Current.Property;
            }
        }

        await Assert.That(marker).IsNotNull();
        DrawingGroup group = new() { GuidelineSet = guidelines };
        var visual = Record(group);
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        guidelines.SetCurrentValue(marker!, false);
        await Assert.That((bool)guidelines.GetValue(marker!)!).IsFalse();
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        guidelines.SetCurrentValue(marker!, true);
        await Assert.That((bool)guidelines.GetValue(marker!)!).IsTrue();
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Checks empty dynamic groups still validate their vector opacity mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicGroupStillValidatesOpacityMask()
    {
        var group = CreateTerminalGroup();
        group.OpacityMask = new DrawingBrush(new DrawingGroup { GuidelineSet = new([0], null) });
        var visual = Record(group);
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Checks a dynamic group's mask cannot hide a cycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicGroupStillRejectsMaskCycle()
    {
        var group = CreateTerminalGroup();
        group.OpacityMask = new DrawingBrush(group);
        var visual = Record(group);
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Checks the nested drawing limit applies through a dynamic group's mask.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicGroupStillEnforcesMaskDepth()
    {
        var group = CreateTerminalGroup();
        DrawingGroup root = new();
        var current = root;
        for (var i = 0; i < MaximumDepth; i++)
        {
            DrawingGroup child = new();
            current.Children.Add(child);
            current = child;
        }

        group.OpacityMask = new DrawingBrush(root);
        var visual = Record(group);
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        var exception = await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).Throws<NotSupportedException>();
        await Assert.That(exception!.Message).IsEqualTo("Drawing resource graphs cannot exceed 128 nested drawings.");
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Captures the actual terminal formatter's retained dynamic guideline group.</summary>
    /// <returns>The terminal drawing group.</returns>
    private static DrawingGroup CreateTerminalGroup()
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new TerminalSource(), 0, ParagraphWidth, new ParagraphProperties(), null);
        DrawingGroup root = new();
        using (var context = root.Open())
        {
            line.Draw(context, new(OriginX, OriginY), InvertAxes.None);
        }

        return (DrawingGroup)root.Children[0];
    }

    /// <summary>Records a drawing image so validation occurs before bounds evaluation.</summary>
    /// <param name="drawing">The retained drawing.</param>
    /// <returns>The retained visual.</returns>
    private static DrawingVisual Record(Drawing drawing)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawImage(new DrawingImage(drawing), new(0, 0, SurfaceSize, SurfaceSize));
        return visual;
    }

    /// <summary>Provides a paragraph terminator.</summary>
    private sealed class TerminalSource : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Provides supported paragraph defaults.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties { get; } = new RunProperties();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;

        /// <inheritdoc/>
        public override double DefaultIncrementalTab => FontSize;
    }

    /// <summary>Provides supported character defaults.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>The explicit composite baseline in em units.</summary>
        private const double CompositeBaseline = 0.8;

        /// <summary>The explicit composite line spacing in em units.</summary>
        private const double CompositeSpacing = 1.2;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new(
            new FontFamily { Baseline = CompositeBaseline, LineSpacing = CompositeSpacing },
            FontStyles.Normal,
            FontWeights.Normal,
            FontStretches.Normal);

        /// <inheritdoc/>
        public override double FontRenderingEmSize => FontSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => FontSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => null!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }
}
