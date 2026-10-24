// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks effect invalidation, structural edits, undo and reentrant measurement.</summary>
public sealed partial class RichTextBoxTextEffectRenderingTests
{
    /// <summary>Collection edits replace cached partitions and restore contextual measurement after clearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveRangeCollectionAndReplacementRefreshCachedLayout()
    {
        var effect = Effect(FirstTextStart, 1, Brushes.Red);
        var run = new Run("AV") { TextEffects = [effect] };
        var editor = Create(new(run));
        var before = Glyphs(Draw(editor));
        await Assert.That(ColorOf(before[0])).IsEqualTo(Colors.Red);
        effect.PositionStart++;
        Layout(editor);
        var moved = Glyphs(Draw(editor));
        await Assert.That(ColorOf(moved[0])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(moved[1])).IsEqualTo(Colors.Red);
        run.TextEffects.Add(Effect(FirstTextStart, 1, Brushes.Blue));
        Layout(editor);
        await Assert.That(ColorOf(Glyphs(Draw(editor))[0])).IsEqualTo(Colors.Blue);
        run.TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Blue)];
        Layout(editor);
        var replaced = Glyphs(Draw(editor));
        await Assert.That(replaced.Length).IsEqualTo(1);
        await Assert.That(ColorOf(replaced[0])).IsEqualTo(Colors.Blue);
        run.TextEffects.Clear();
        Layout(editor);
        var cleared = Glyphs(Draw(editor));
        await Assert.That(cleared.Length).IsEqualTo(1);
        await Assert.That(cleared[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(cleared[0])).IsEqualTo(Colors.Green);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + PairWidth);
        await Assert.That(ColorOf(before[0])).IsEqualTo(Colors.Red);
    }

    /// <summary>Child resource mutations replace snapshots without changing prior captured drawing state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableTransformClipAndForegroundRefreshCapturedDrawing()
    {
        const double ChangedTranslation = 9;
        var transform = new TranslateTransform(TranslationX, TranslationY);
        var clip = new RectangleGeometry(new(0, 0, FontSize, FontSize));
        var foreground = new SolidColorBrush(Colors.Red);
        var editor = Create(new(new Run("A") { TextEffects = [new(transform, foreground, clip, FirstTextStart, 1)] }));
        var original = Draw(editor);
        transform.X = ChangedTranslation;
        clip.Rect = new(1, 1, FontSize, FontSize);
        foreground.Color = Colors.Blue;
        Layout(editor);
        var changed = Draw(editor);
        var originalEffect = CommandsOfType<TransformDrawCommand>(original)[^1];
        var changedEffect = CommandsOfType<TransformDrawCommand>(changed)[^1];
        await Assert.That(((TranslateTransform)originalEffect.Transform!).X).IsEqualTo(TranslationX);
        await Assert.That(((TranslateTransform)changedEffect.Transform!).X).IsEqualTo(ChangedTranslation);
        await Assert.That(CommandsOfType<ClipDrawCommand>(original)[^1].CurrentRect).IsEqualTo(new(0, 0, FontSize, FontSize));
        await Assert.That(CommandsOfType<ClipDrawCommand>(changed)[^1].CurrentRect).IsEqualTo(clip.Rect);
        await Assert.That(ColorOf(Glyphs(original)[0])).IsEqualTo(Colors.Red);
        await Assert.That(ColorOf(Glyphs(changed)[0])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Inserting and removing preceding run text shifts absolute effect coverage through structural symbols.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrecedingRunInsertionAndRemovalShiftAbsoluteEffectCoverage()
    {
        const int SecondRunTextStart = 5;
        var first = new Run("X");
        var second = new Run("AB") { TextEffects = [Effect(SecondRunTextStart, 1, Brushes.Red)] };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        var editor = Create(paragraph);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(second.ContentStart)).IsEqualTo(SecondRunTextStart);
        await Assert.That(ColorOf(Glyphs(Draw(editor))[1])).IsEqualTo(Colors.Red);
        first.ContentEnd.InsertTextInRun("Y");
        Layout(editor);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(second.ContentStart)).IsEqualTo(SecondRunTextStart + 1);
        var inserted = Glyphs(Draw(editor));
        await Assert.That(inserted.Length).IsEqualTo(PairCount);
        await Assert.That(inserted[1].Text.Text).IsEqualTo("AB");
        await Assert.That(ColorOf(inserted[1])).IsEqualTo(Colors.Green);
        var deleted = first.ContentEnd.DeleteTextInRun(-1);
        Layout(editor);
        await Assert.That(deleted).IsEqualTo(-1);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(second.ContentStart)).IsEqualTo(SecondRunTextStart);
        await Assert.That(ColorOf(Glyphs(Draw(editor))[1])).IsEqualTo(Colors.Red);
    }

    /// <summary>Undo restores local effect collections and their structural source positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoRestoresNestedRunEffectsAndContainerPositions()
    {
        var run = new Run("AB") { TextEffects = [Effect(NestedTextStart, 1, Brushes.Red)] };
        var editor = Create(new(new Span(run)));
        var original = Glyphs(Draw(editor));
        editor.Selection.Select(run.ContentStart, run.ContentEnd);
        editor.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("Z") { RoutedEvent = UIElement.TextInputEvent });
        Layout(editor);
        await Assert.That(new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text).IsEqualTo("Z\r\n");
        var undone = editor.Undo();
        Layout(editor);
        await Assert.That(undone).IsTrue();
        var restoredParagraph = (Paragraph)editor.Document.Blocks[0];
        var restoredSpan = (Span)restoredParagraph.Inlines[0];
        var restoredRun = (Run)restoredSpan.Inlines[0];
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(restoredRun.ContentStart)).IsEqualTo(NestedTextStart);
        await Assert.That(restoredRun.TextEffects.Count).IsEqualTo(1);
        await Assert.That(restoredRun.TextEffects[0].PositionStart).IsEqualTo(NestedTextStart);
        var restored = Glyphs(Draw(editor));
        await Assert.That(restored.Length).IsEqualTo(PairCount);
        await Assert.That(restored[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(restored[0])).IsEqualTo(Colors.Red);
        await Assert.That(ColorOf(restored[1])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(original[0])).IsEqualTo(Colors.Red);
    }

    /// <summary>Stable layout queries reuse measurement until an effect range changes the partition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectMutationInvalidatesWarmedGeometryAndStableQueriesReuseIt()
    {
        var effect = Effect(FirstTextStart, PairCount, Brushes.Red);
        var editor = Create(new(new Run("AV") { TextEffects = [effect] }));
        var original = editor.GetCharacterRect(1);
        var calls = _measurer!.Measured.Count;
        _ = editor.GetCharacterRect(1);
        _ = Draw(editor);
        await Assert.That(_measurer.Measured.Count).IsEqualTo(calls);
        effect.PositionCount = 1;
        var current = editor.GetCharacterRect(1);
        await Assert.That(current.X).IsEqualTo(Inset + FontSize);
        await Assert.That(current.X).IsGreaterThan(original.X);
        await Assert.That(_measurer.Measured.Count).IsGreaterThan(calls);
        var warmed = _measurer.Measured.Count;
        _ = editor.GetCharacterRect(1);
        await Assert.That(_measurer.Measured.Count).IsEqualTo(warmed);
    }

    /// <summary>A measurement callback cannot publish chunks built against the previous effect partition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasurementMutationRestartsWithTheCurrentPartition()
    {
        var effect = Effect(FirstTextStart + 1, 1, Brushes.Red);
        _measurer!.Callback = () =>
        {
            effect.PositionStart = FirstTextStart;
            effect.PositionCount = PairCount;
        };
        var editor = Create(new(new Run("AV") { TextEffects = [effect] }));
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + PairFirstWidth);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + PairWidth);
    }

    /// <summary>Geometry observers can read committed text while the owning document's mutation is still active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActiveTextMutationPermitsTransientGeometryAndRefreshesFinalLayout()
    {
        var run = new Run("AV") { TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Red)] };
        var editor = Create(new(run));
        var before = editor.GetCharacterRect(1);
        var revision = editor.Document.Revision;
        Rect observed = default;
        long observedRevision = -1;
        using var observation = run.ObserveChanges(Run.TextProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            observed = editor.GetCharacterRect(1);
            observedRevision = editor.Document.Revision;
        }));
        run.Text = "AB";
        var after = editor.GetCharacterRect(1);
        await Assert.That(observedRevision).IsEqualTo(revision);
        await Assert.That(observed.X).IsEqualTo(Inset + FontSize);
        await Assert.That(observed.X).IsGreaterThan(before.X);
        await Assert.That(after).IsEqualTo(observed);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AB");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
    }

    /// <summary>Replacing the measurement service during measurement cannot cache advances from the previous service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackendReplacementDuringMeasurementRestartsAgainstTheCurrentService()
    {
        const double ReplacementScale = 2;
        var replacement = new EffectMeasurer { Scale = ReplacementScale };
        _measurer!.Callback = () => TextServices.Measurer = replacement;
        var editor = Create(new(new Run("AV") { TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Red)] }));
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + (PairWidth * ReplacementScale));
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + (PairFirstWidth * ReplacementScale));
        await Assert.That(replacement.Measured.Contains("AV")).IsTrue();
        await Assert.That(replacement.Shaped.Contains("AV")).IsTrue();
    }

    /// <summary>Replacing the document from a measurer callback cannot publish the detached document's chunks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentReplacementDuringMeasurementPublishesOnlyTheCurrentDocument()
    {
        var original = new FlowDocument(new Paragraph(new Run("AV") { TextEffects = [Effect(FirstTextStart, PairCount, Brushes.Red)] }));
        var replacement = new FlowDocument(new Paragraph(new Run("Z") { TextEffects = [Effect(FirstTextStart, 1, Brushes.Blue)] }));
        var editor = new RichTextBox(original)
        {
            FontSize = FontSize,
            Foreground = Brushes.Green,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        _measurer!.Callback = () => editor.Document = replacement;
        Layout(editor);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(ReferenceEquals(editor.Document, replacement)).IsTrue();
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("Z");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + FontSize);
    }

    /// <summary>A long-token shape callback cannot measure another fragment from a detached document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LongTokenShapeSupersessionStopsBeforeMeasuringAnotherOldFragment()
    {
        const int OldCharacterCount = 3;
        var original = new FlowDocument(new Paragraph(new Run("ABC") { TextEffects = [Effect(FirstTextStart, OldCharacterCount, Brushes.Red)] }));
        var replacement = new FlowDocument(new Paragraph(new Run("Z") { TextEffects = [Effect(FirstTextStart, 1, Brushes.Blue)] }));
        var editor = new RichTextBox(original)
        {
            FontSize = FontSize,
            Foreground = Brushes.Green,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        var firstShaped = string.Empty;
        _measurer!.ShapeCallback = () =>
        {
            firstShaped = _measurer.Shaped[^1];
            _measurer.RequiredMeasurementText = "Z";
            editor.Document = replacement;
        };
        Layout(editor, FontSize + Inset + Inset);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(firstShaped).IsEqualTo("A");
        await Assert.That(ReferenceEquals(editor.Document, replacement)).IsTrue();
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("Z");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + FontSize);
    }

    /// <summary>Undo preserves the local ownership distinction between unset, null and empty effect collections.</summary>
    /// <param name="ownershipKind">The original local ownership kind.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task UndoPreservesUnsetNullAndEmptyLocalEffectOwnership(int ownershipKind)
    {
        const int EmptyCollectionKind = 2;
        var run = new Run("AB");
        TextEffectCollection? originalCollection = null;
        if (ownershipKind == 1)
        {
            run.TextEffects = null;
        }
        else if (ownershipKind == EmptyCollectionKind)
        {
            originalCollection = [];
            run.TextEffects = originalCollection;
        }

        var editor = Create(new(run));
        editor.Selection.Select(run.ContentEnd, run.ContentEnd);
        editor.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("X") { RoutedEvent = UIElement.TextInputEvent });
        var undone = editor.Undo();
        await Assert.That(undone).IsTrue();
        var restored = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        var localValue = restored.ReadLocalValue(TextElement.TextEffectsProperty);
        if (ownershipKind == 0)
        {
            await Assert.That(ReferenceEquals(localValue, DependencyProperty.UnsetValue)).IsTrue();
            await Assert.That(restored.TextEffects.Count).IsEqualTo(0);
            await Assert.That(ReferenceEquals(restored.ReadLocalValue(TextElement.TextEffectsProperty), DependencyProperty.UnsetValue)).IsTrue();
        }
        else if (ownershipKind == 1)
        {
            await Assert.That(localValue).IsNull();
            await Assert.That(restored.TextEffects).IsNull();
        }
        else
        {
            await Assert.That(localValue).IsTypeOf<TextEffectCollection>();
            await Assert.That(restored.TextEffects.Count).IsEqualTo(0);
            await Assert.That(ReferenceEquals(originalCollection, restored.TextEffects)).IsFalse();
        }
    }

    /// <summary>Undo and redo own independent effect collections and independent mutable child resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoRedoSnapshotsCloneEffectCollectionsAndMutableResources()
    {
        const double ChangedTranslation = 9;
        var foreground = new SolidColorBrush(Colors.Red);
        var transform = new TranslateTransform(TranslationX, TranslationY);
        var clip = new RectangleGeometry(new(0, 0, FontSize, FontSize));
        var effect = new TextEffect(transform, foreground, clip, FirstTextStart, 1);
        var run = new Run("AB") { TextEffects = [effect] };
        var editor = Create(new(run));
        run.Text = "ABX";
        var undone = editor.Undo();
        await Assert.That(undone).IsTrue();
        var restored = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        var restoredEffect = restored.TextEffects[0];
        effect.PositionStart++;
        foreground.Color = Colors.Blue;
        transform.X = ChangedTranslation;
        clip.Rect = new(1, 1, FontSize, FontSize);
        await Assert.That(ReferenceEquals(restored.TextEffects, run.TextEffects)).IsFalse();
        await Assert.That(ReferenceEquals(restoredEffect, effect)).IsFalse();
        await Assert.That(ReferenceEquals(restoredEffect.Foreground, foreground)).IsFalse();
        await Assert.That(ReferenceEquals(restoredEffect.Transform, transform)).IsFalse();
        await Assert.That(ReferenceEquals(restoredEffect.Clip, clip)).IsFalse();
        await Assert.That(restoredEffect.PositionStart).IsEqualTo(FirstTextStart);
        await Assert.That(((SolidColorBrush)restoredEffect.Foreground!).Color).IsEqualTo(Colors.Red);
        await Assert.That(((TranslateTransform)restoredEffect.Transform!).X).IsEqualTo(TranslationX);
        await Assert.That(((RectangleGeometry)restoredEffect.Clip!).Rect).IsEqualTo(new(0, 0, FontSize, FontSize));
        var redone = editor.Redo();
        await Assert.That(redone).IsTrue();
        var repeated = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        var repeatedEffect = repeated.TextEffects[0];
        ((SolidColorBrush)restoredEffect.Foreground!).Color = Colors.Green;
        ((TranslateTransform)restoredEffect.Transform!).X = 0;
        ((RectangleGeometry)restoredEffect.Clip!).Rect = new(0, 0, 1, 1);
        await Assert.That(repeated.Text).IsEqualTo("ABX");
        await Assert.That(repeatedEffect.PositionStart).IsEqualTo(FirstTextStart);
        await Assert.That(((SolidColorBrush)repeatedEffect.Foreground!).Color).IsEqualTo(Colors.Red);
        await Assert.That(((TranslateTransform)repeatedEffect.Transform!).X).IsEqualTo(TranslationX);
        await Assert.That(((RectangleGeometry)repeatedEffect.Clip!).Rect).IsEqualTo(new(0, 0, FontSize, FontSize));
    }
}
