// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the TextBlock inline ownership used by generated nonvisual compiled bindings.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks WPF whitespace materialization differs from replacing an existing inline graph.</summary>
    /// <param name="existingGraph">Whether Text replaces a previously materialized inline graph.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TextBlockWhitespaceTextSurvivesInlineMaterialization(bool existingGraph)
    {
        var target = new TextBlock();
        if (existingGraph)
        {
            target.Inlines.Add(new Run(ChangedText));
        }

        target.Text = " ";
        var assigned = target.Text;
        var materializedCount = target.Inlines.Count;
        target.Inlines.Add(new Run(InitialText));
        var appended = target.Text;
        await Assert.That(assigned).IsEqualTo(" ");
        await Assert.That(materializedCount).IsEqualTo(existingGraph ? 0 : 1);
        await Assert.That(appended).IsEqualTo(" ");
    }

    /// <summary>Checks inherited compiled Run values update the TextBlock's rendered text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task TextBlockInlineCompiledBindingTracksContextAndRenderedText()
    {
        var source = new Model { Text = InitialText };
        var replacement = new Model { Text = ReplacementText };
        var target = new TextBlock { DataContext = source };
        var run = new Run();
        using var expression = BindingOperations.SetBinding(run, Run.TextProperty, CreateDefinition());
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        target.Inlines.Add(run);
        var initial = target.Text;
        var attached = source.ListenerCount;
        source.Text = ChangedText;
        var changed = target.Text;
        target.DataContext = replacement;
        var replaced = target.Text;
        var retired = source.ListenerCount;
        var current = replacement.ListenerCount;
        target.Inlines.Clear();
        var cleared = target.Text;
        var parent = run.Parent;
        var detached = replacement.ListenerCount;
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(attached).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(replaced).IsEqualTo(ReplacementText);
        await Assert.That(retired).IsEqualTo(0);
        await Assert.That(current).IsEqualTo(1);
        await Assert.That(cleared).IsEqualTo(string.Empty);
        await Assert.That(parent).IsNull();
        await Assert.That(detached).IsEqualTo(0);
    }

    /// <summary>Checks collection replacement, removal and clearing update text and release old owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task TextBlockInlineCollectionMutationsMaintainRenderedText()
    {
        var target = new TextBlock();
        var first = new Run(InitialText);
        var last = new Run(ChangedText);
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        target.Inlines.Add(first);
        target.Inlines.Add(last);
        var appended = target.Text;
        var replacement = new Run(ReplacementText);
        target.Inlines[0] = replacement;
        var replaced = target.Text;
        var retiredParent = first.Parent;
        first.Text = FallbackText;
        var afterRetiredMutation = target.Text;
        _ = target.Inlines.Remove(last);
        var removed = target.Text;
        var lastParent = last.Parent;
        target.Inlines.Clear();
        var cleared = target.Text;
        var replacementParent = replacement.Parent;
        replacement.Text = InitialText;
        var afterClearMutation = target.Text;
        await Assert.That(appended).IsEqualTo(InitialText + ChangedText);
        await Assert.That(replaced).IsEqualTo(ReplacementText + ChangedText);
        await Assert.That(retiredParent).IsNull();
        await Assert.That(afterRetiredMutation).IsEqualTo(ReplacementText + ChangedText);
        await Assert.That(removed).IsEqualTo(ReplacementText);
        await Assert.That(lastParent).IsNull();
        await Assert.That(cleared).IsEqualTo(string.Empty);
        await Assert.That(replacementParent).IsNull();
        await Assert.That(afterClearMutation).IsEqualTo(string.Empty);
    }

    /// <summary>Checks nested spans and line breaks remain reactive without retaining detached branches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task TextBlockNestedInlineChangesAndLineBreaksUpdateRenderedText()
    {
        var nested = new Run(InitialText);
        var span = new Span(nested);
        span.Inlines.Add(new LineBreak());
        var target = new TextBlock();
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        target.Inlines.Add(span);
        target.Inlines.Add(new Run(ChangedText));
        var initial = target.Text;
        nested.Text = ReplacementText;
        var changed = target.Text;
        span.Inlines.Add(new Run(FallbackText));
        var appended = target.Text;
        _ = target.Inlines.Remove(span);
        var removed = target.Text;
        nested.Text = InitialText;
        var detachedMutation = target.Text;
        await Assert.That(initial).IsEqualTo(InitialText + Environment.NewLine + ChangedText);
        await Assert.That(changed).IsEqualTo(ReplacementText + Environment.NewLine + ChangedText);
        await Assert.That(appended).IsEqualTo(ReplacementText + Environment.NewLine + FallbackText + ChangedText);
        await Assert.That(removed).IsEqualTo(ChangedText);
        await Assert.That(detachedMutation).IsEqualTo(ChangedText);
    }

    /// <summary>Checks assigning Text replaces and detaches the previous inline binding graph.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBlockTextAssignmentReplacesInlineGraphAndReleasesBindingContext()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { Text = InitialText, DataContext = source };
        var original = (Run)target.Inlines[0];
        var initialCount = target.Inlines.Count;
        using var expression = BindingOperations.SetBinding(original, Run.TextProperty, CreateDefinition());
        target.Text = ReplacementText;
        var count = target.Inlines.Count;
        var replacement = (Run)target.Inlines[0];
        var value = replacement.Text;
        var originalParent = original.Parent;
        var listeners = source.ListenerCount;
        source.Text = ChangedText;
        var retained = target.Text;
        await Assert.That(initialCount).IsEqualTo(1);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(replacement).IsNotSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(ReplacementText);
        await Assert.That(originalParent).IsNull();
        await Assert.That(listeners).IsEqualTo(0);
        await Assert.That(retained).IsEqualTo(ReplacementText);
    }

    /// <summary>Checks rejecting shared inline ownership leaves both collections unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBlockInlineSingleOwnerAdmissionIsTransactional()
    {
        var run = new Run(InitialText);
        var first = new TextBlock();
        var second = new TextBlock();
        first.Inlines.Add(run);
        var rejected = false;
        try
        {
            second.Inlines.Add(run);
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        var firstCount = first.Inlines.Count;
        var secondCount = second.Inlines.Count;
        var parent = run.Parent;
        var firstText = first.Text;
        var secondText = second.Text;
        await Assert.That(rejected).IsTrue();
        await Assert.That(firstCount).IsEqualTo(1);
        await Assert.That(secondCount).IsEqualTo(0);
        await Assert.That(parent).IsSameReferenceAs(first);
        await Assert.That(firstText).IsEqualTo(string.Empty);
        await Assert.That(run.Text).IsEqualTo(InitialText);
        await Assert.That(secondText).IsEqualTo(string.Empty);
    }

    /// <summary>Checks logical inline formatting inherits through spans and honors explicit child precedence.</summary>
    /// <param name="nested">Whether the run is nested inside a span.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TextBlockInlineFormattingInheritsAndRestoresPrecedence(bool nested)
    {
        const double InitialFontSize = 18;
        const double ChangedFontSize = 24;
        const double ExplicitFontSize = 30;
        var first = new SolidColorBrush(Colors.Red);
        var second = new SolidColorBrush(Colors.Blue);
        var run = new Run(InitialText);
        Inline child = nested ? new Span(run) : run;
        var target = new TextBlock { FontSize = InitialFontSize, Foreground = first };
        target.Inlines.Add(child);
        var initialFont = run.FontSize;
        var initialForeground = run.Foreground;
        target.FontSize = ChangedFontSize;
        target.Foreground = second;
        var changedFont = run.FontSize;
        var changedForeground = run.Foreground;
        run.FontSize = ExplicitFontSize;
        run.Foreground = first;
        target.FontSize = InitialFontSize;
        var explicitFont = run.FontSize;
        run.ClearValue(TextElement.FontSizeProperty);
        run.ClearValue(TextElement.ForegroundProperty);
        var restoredFont = run.FontSize;
        var restoredForeground = run.Foreground;
        await Assert.That(initialFont).IsEqualTo(InitialFontSize);
        await Assert.That(initialForeground).IsSameReferenceAs(first);
        await Assert.That(changedFont).IsEqualTo(ChangedFontSize);
        await Assert.That(changedForeground).IsSameReferenceAs(second);
        await Assert.That(explicitFont).IsEqualTo(ExplicitFontSize);
        await Assert.That(restoredFont).IsEqualTo(InitialFontSize);
        await Assert.That(restoredForeground).IsSameReferenceAs(second);
    }

    /// <summary>Checks observing inline content does not replace an ordinary compiled Text target binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBlockInlineProjectionPreservesCompiledTextExpression()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock { DataContext = source };
        using var expression = target.SetBinding(TextBlock.TextProperty, CreateDefinition());
        var initial = ((Run)target.Inlines[0]).Text;
        source.Text = ChangedText;
        var changed = ((Run)target.Inlines[0]).Text;
        var retained = BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty);
        var listeners = source.ListenerCount;
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(retained).IsSameReferenceAs(expression);
        await Assert.That(listeners).IsEqualTo(1);
    }
}
