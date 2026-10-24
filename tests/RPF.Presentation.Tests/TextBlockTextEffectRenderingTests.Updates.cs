// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks live effect changes and callback authority during measurement and drawing.</summary>
public sealed partial class TextBlockTextEffectRenderingTests
{
    /// <summary>Replaces glyph partitions and foregrounds after collection and effect edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveCollectionAndEffectEditsReplaceRetainedGlyphs()
    {
        var effect = Effect(0, 1, Brushes.Red);
        var target = new TextBlock { Text = "ABC", FontSize = FontSize, Foreground = Brushes.Green, TextEffects = [effect] };
        Layout(target);
        var original = Glyphs(Draw(target));
        effect.PositionStart = 1;
        effect.PositionCount = PairCount;
        effect.Foreground = Brushes.Blue;
        Layout(target);
        var changed = Glyphs(Draw(target));
        await Assert.That(changed.Length).IsEqualTo(PairCount);
        await Assert.That(changed[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(changed[0])).IsEqualTo(Colors.Green);
        await Assert.That(changed[1].Text.Text).IsEqualTo("BC");
        await Assert.That(ColorOf(changed[1])).IsEqualTo(Colors.Blue);
        await Assert.That(original[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(original[0])).IsEqualTo(Colors.Red);
        target.TextEffects.Add(Effect(PairCount, 1, Brushes.Red));
        Layout(target);
        await Assert.That(ColorOf(Glyphs(Draw(target))[2])).IsEqualTo(Colors.Red);
        target.TextEffects.Clear();
        Layout(target);
        var cleared = Glyphs(Draw(target));
        await Assert.That(cleared.Length).IsEqualTo(1);
        await Assert.That(cleared[0].Text.Text).IsEqualTo("ABC");
        await Assert.That(ColorOf(cleared[0])).IsEqualTo(Colors.Green);
    }

    /// <summary>Relays live leaf changes and collection replacement through a nested Run's actual owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRunEffectAndCollectionReplacementInvalidateTheOwnedGlyphs()
    {
        var effect = Effect(NestedTextStart, 1, Brushes.Red);
        var run = new Run("AB") { TextEffects = [effect] };
        var target = new TextBlock(new Span(run)) { FontSize = FontSize, Foreground = Brushes.Green };
        Layout(target);
        await Assert.That(ColorOf(Glyphs(Draw(target))[0])).IsEqualTo(Colors.Red);
        effect.PositionStart++;
        Layout(target);
        var changed = Glyphs(Draw(target));
        await Assert.That(ColorOf(changed[0])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(changed[1])).IsEqualTo(Colors.Red);
        run.TextEffects = [Effect(NestedTextStart, PairCount, Brushes.Blue)];
        Layout(target);
        var replacement = Glyphs(Draw(target));
        await Assert.That(replacement.Length).IsEqualTo(1);
        await Assert.That(replacement[0].Text.Text).IsEqualTo("AB");
        await Assert.That(ColorOf(replacement[0])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Captures new transform and clip values after in-place child-resource edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveTransformClipAndForegroundChildrenReplaceDrawingSnapshots()
    {
        const double ChangedTranslation = 9;
        var transform = new TranslateTransform(TranslationX, TranslationY);
        var clip = new RectangleGeometry(new(0, 0, FontSize, FontSize));
        var foreground = new SolidColorBrush(Colors.Red);
        var target = new TextBlock
        {
            Text = "A",
            FontSize = FontSize,
            TextEffects = [new(transform, foreground, clip, 0, 1)],
        };
        Layout(target);
        var original = Draw(target);
        transform.X = ChangedTranslation;
        clip.Rect = new(1, 1, FontSize, FontSize);
        foreground.Color = Colors.Blue;
        Layout(target);
        var changed = Draw(target);
        await Assert.That(((TranslateTransform)((TransformDrawCommand)changed[0]).Transform!).X).IsEqualTo(ChangedTranslation);
        await Assert.That(((ClipDrawCommand)changed[1]).CurrentRect).IsEqualTo(clip.Rect);
        await Assert.That(ColorOf(Glyphs(changed)[0])).IsEqualTo(Colors.Blue);
        await Assert.That(((TranslateTransform)((TransformDrawCommand)original[0]).Transform!).X).IsEqualTo(TranslationX);
        await Assert.That(((ClipDrawCommand)original[1]).CurrentRect).IsEqualTo(new(0, 0, FontSize, FontSize));
        await Assert.That(ColorOf(Glyphs(original)[0])).IsEqualTo(Colors.Red);
    }

    /// <summary>Restarts measurement when a callback changes the active source partition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasurementEffectMutationPublishesOnlyTheNewPartition()
    {
        var effect = Effect(1, 1, Brushes.Red);
        var target = new TextBlock { Text = "AV", FontSize = FontSize, TextEffects = [effect] };
        _measurer!.Callback = () =>
        {
            effect.PositionStart = 0;
            effect.PositionCount = PairCount;
        };
        Layout(target);
        var glyphs = Glyphs(Draw(target));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(PairWidth);
    }

    /// <summary>Aborts stale glyph publication and restores committed pushes when a push callback removes the effect.</summary>
    /// <param name="mutationPoint">The callback operation after its state push commits.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CallbackPoint.Transform)]
    [Arguments(CallbackPoint.Clip)]
    public async Task PushMutationAbortsStaleGlyphsAndPopsCommittedScopes(CallbackPoint mutationPoint)
    {
        var target = CreateProbe();
        Layout(target);
        using var drawing = new EffectCallbackRecorder(mutationPoint, () => target.TextEffects.Clear());
        target.DrawDirect(drawing);
        await Assert.That(Glyphs(drawing.Commands).Length).IsEqualTo(0);
        await Assert.That(CountCommands<TransformDrawCommand>(drawing.Commands)).IsEqualTo(1);
        await Assert.That(CountCommands<ClipDrawCommand>(drawing.Commands)).IsEqualTo(mutationPoint == CallbackPoint.Clip ? 1 : 0);
        await Assert.That(CountCommands<PopDrawCommand>(drawing.Commands)).IsEqualTo(mutationPoint == CallbackPoint.Clip ? PairCount : 1);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        Layout(target);
        var current = Glyphs(Draw(target));
        await Assert.That(current.Length).IsEqualTo(1);
        await Assert.That(current[0].Text.Text).IsEqualTo("AB");
    }

    /// <summary>Stops later glyphs after an effect edit during the first glyph callback and unwinds both scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphMutationStopsRemainingStaleGlyphsAndRestoresState()
    {
        var target = CreateProbe();
        Layout(target);
        using var drawing = new EffectCallbackRecorder(CallbackPoint.Glyph, () => target.TextEffects[0].Foreground = Brushes.Blue);
        target.DrawDirect(drawing);
        var glyphs = Glyphs(drawing.Commands);
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(CountCommands<PopDrawCommand>(drawing.Commands)).IsEqualTo(PairCount);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        Layout(target);
        await Assert.That(ColorOf(Glyphs(Draw(target))[0])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Allows a callback to replace and lay out the source while the outer draw releases its old scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantLayoutAndDrawCannotResumeTheOldGlyphSequence()
    {
        var target = CreateProbe();
        Layout(target);
        IReadOnlyList<DrawCommand>? reentrant = null;
        using var drawing = new EffectCallbackRecorder(CallbackPoint.Glyph, () =>
        {
            target.Text = "Z";
            target.TextEffects.Clear();
            Layout(target);
            using var nested = new DrawingRecorder();
            target.DrawDirect(nested);
            reentrant = [.. nested.Commands];
        });
        target.DrawDirect(drawing);
        var outer = Glyphs(drawing.Commands);
        await Assert.That(outer.Length).IsEqualTo(1);
        await Assert.That(outer[0].Text.Text).IsEqualTo("A");
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        await Assert.That(reentrant).IsNotNull();
        var current = Glyphs(reentrant!);
        await Assert.That(current.Length).IsEqualTo(1);
        await Assert.That(current[0].Text.Text).IsEqualTo("Z");
    }
}
