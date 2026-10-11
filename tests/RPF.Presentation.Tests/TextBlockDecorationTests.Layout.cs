// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks decoration updates, wrapping, embedded objects and drawing callback authority.</summary>
public sealed partial class TextBlockDecorationTests
{
    /// <summary>Paints font metrics relative to each run's baseline on wrapped mixed-font lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedMixedSizesAlignDecorationsToEachRunBaseline()
    {
        const double LargeSize = 20;
        const double LineWidth = 30;
        var target = new TextBlock { FontSize = FontSize, TextWrapping = TextWrapping.Wrap, TextDecorations = [new TextDecoration()] };
        target.Inlines.Add(new Run("A"));
        target.Inlines.Add(new Run("B") { FontSize = LargeSize });
        target.Inlines.Add(new Run("C"));
        Layout(target, LineWidth);
        var strokes = CommandsOfType<RectangleDrawCommand>(Draw(target));
        await Assert.That(strokes.Length).IsEqualTo(NestedDecorationCount);
        await Assert.That(strokes[0].Rect).IsEqualTo(new(0, MixedFirstLineUnderlineTop, FontSize, UnderlineThickness));
        await Assert.That(strokes[1].Rect).IsEqualTo(new(FontSize, MixedFirstLineUnderlineTop, LargeSize, UnderlineThickness));
        await Assert.That(strokes[2].Rect).IsEqualTo(new(0, MixedSecondLineUnderlineTop, FontSize, UnderlineThickness));
    }

    /// <summary>Replaces strokes after nested collection and decoration mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveDecorationAndCollectionEditsReplaceRetainedStrokes()
    {
        var decoration = new TextDecoration();
        var span = new Span(new Run("A")) { Foreground = Brushes.Red, TextDecorations = [decoration] };
        var target = new TextBlock(span) { FontSize = FontSize };
        Layout(target);
        var original = SingleCommand<RectangleDrawCommand>(Draw(target));
        decoration.PenOffsetUnit = TextDecorationUnit.Pixel;
        decoration.PenOffset = PixelOffset;
        Layout(target);
        await Assert.That(SingleCommand<RectangleDrawCommand>(Draw(target)).Rect.Y).IsEqualTo(ShiftedUnderlineTop);
        await Assert.That(original.Rect.Y).IsEqualTo(UnderlineTop);
        span.TextDecorations.Add(new TextDecoration() { Location = TextDecorationLocation.Baseline });
        Layout(target);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(target)).Length).IsEqualTo(TwoDecorations);
        span.TextDecorations.Clear();
        Layout(target);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(target)).Length).IsEqualTo(0);
    }

    /// <summary>Paints no decoration area when a text fragment has zero advance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroAdvanceDecoratedTextHasNoStroke()
    {
        var target = new TextBlock { Text = "\u200B", FontSize = FontSize, TextDecorations = [new TextDecoration()] };
        Layout(target);
        await Assert.That(CommandsOfType<RectangleDrawCommand>(Draw(target)).Length).IsEqualTo(0);
    }

    /// <summary>Includes the inline object's actual advance and baseline in text decoration geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedObjectHasItsOwnDecorationExtent()
    {
        var child = new Border { Width = FontSize, Height = FontSize };
        var container = new InlineUIContainer(child) { TextDecorations = [new TextDecoration()] };
        var target = new TextBlock(container) { FontSize = FontSize };
        Layout(target);
        await Assert.That(SingleCommand<RectangleDrawCommand>(Draw(target)).Rect).IsEqualTo(new(0, ShiftedUnderlineTop, FontSize, UnderlineThickness));
        await Assert.That(child.IsArrangeValid).IsTrue();
    }

    /// <summary>Stops decoration publication when the glyph callback supersedes the captured source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphDrawCallbackCannotPublishStaleDecorations()
    {
        var target = new DecorationRenderProbe(new Run("A")) { FontSize = FontSize, TextDecorations = [new TextDecoration()] };
        Layout(target);
        using var drawing = new ReentrantGlyphRecorder(() => target.TextDecorations.Clear());
        target.DrawDirect(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        await Assert.That(drawing.Commands[0]).IsTypeOf<FormattedTextDrawCommand>();
    }

    /// <summary>Stops subsequent strokes after a decoration callback changes the current collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecorationDrawCallbackCannotPublishRemainingStaleStrokes()
    {
        var target = new DecorationRenderProbe(new Run("A")) { FontSize = FontSize, TextDecorations = [new TextDecoration(), new TextDecoration()] };
        Layout(target);
        using var drawing = new ReentrantDecorationRecorder(() => target.TextDecorations.Clear());
        target.DrawDirect(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(GlyphAndFirstStrokeCount);
        await Assert.That(drawing.Commands[1]).IsTypeOf<RectangleDrawCommand>();
    }

    /// <summary>Exposes the production drawing override to a callback-observing context.</summary>
    /// <param name="inline">The initial inline content.</param>
    private sealed class DecorationRenderProbe(Inline inline) : TextBlock(inline)
    {
        /// <summary>Calls the production render callback without retained replay.</summary>
        /// <param name="drawingContext">The observing context.</param>
        internal void DrawDirect(DrawingContext drawingContext) => OnRender(drawingContext);
    }

    /// <summary>Changes formatting from a glyph drawing boundary.</summary>
    /// <param name="callback">The formatting mutation.</param>
    private sealed class ReentrantGlyphRecorder(Action callback) : DrawingRecorder
    {
        /// <summary>Whether the one-shot mutation has already run.</summary>
        private bool _invoked;

        /// <inheritdoc/>
        protected override void VerifyApiNonstructuralChange()
        {
            base.VerifyApiNonstructuralChange();
            if (_invoked)
            {
                return;
            }

            _invoked = true;
            callback();
        }
    }

    /// <summary>Changes formatting from a decoration drawing boundary.</summary>
    /// <param name="callback">The formatting mutation.</param>
    private sealed class ReentrantDecorationRecorder(Action callback) : DrawingRecorder
    {
        /// <inheritdoc/>
        public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle)
        {
            base.DrawRectangle(brush, pen, rectangle);
            callback();
        }
    }
}
