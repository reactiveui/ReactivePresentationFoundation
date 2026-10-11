// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies observable inherited formatting follows document ownership and precedence.</summary>
public sealed class TextElementInheritanceNotificationTests
{
    /// <summary>The initial inherited font size.</summary>
    private const double InitialSize = 18;

    /// <summary>The changed inherited font size.</summary>
    private const double ChangedSize = 24;

    /// <summary>The explicit child font size.</summary>
    private const double ExplicitSize = 30;

    /// <summary>The replay and first change count.</summary>
    private const int TwoValues = 2;

    /// <summary>The replay and two changes count.</summary>
    private const int ThreeValues = 3;

    /// <summary>The replay and three changes count.</summary>
    private const int FourValues = 4;

    /// <summary>Publishes ancestor font changes through direct and nested inline ownership.</summary>
    /// <param name="nested">Whether the run has two intervening spans.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AncestorFontChangesPublishCurrentInheritedValue(bool nested)
    {
        var run = new Run("text");
        Inline child = nested ? new Span(new Span(run)) : run;
        var paragraph = new Paragraph(child) { FontSize = InitialSize };
        var values = new List<object?>();
        using var subscription = run.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(values[0]).IsEqualTo(InitialSize);
        paragraph.FontSize = ChangedSize;
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(ChangedSize);
        await Assert.That(values[^1]).IsEqualTo(run.GetValue(TextElement.FontSizeProperty));
    }

    /// <summary>Preserves explicit child formatting until clearing resumes the latest inherited value.</summary>
    /// <param name="useStyle">Whether the override is supplied by an explicit style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitChildFormattingShadowsParentUntilClear(bool useStyle)
    {
        var run = new Run("text");
        var paragraph = new Paragraph(new Span(run)) { FontSize = InitialSize };
        if (useStyle)
        {
            var style = new Style(typeof(Run));
            style.Setters.Add(new Setter(TextElement.FontSizeProperty, ExplicitSize));
            run.Style = style;
        }
        else
        {
            run.FontSize = ExplicitSize;
        }

        var values = new List<object?>();
        using var subscription = run.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        paragraph.FontSize = ChangedSize;
        await Assert.That(values.Count).IsEqualTo(1);
        await Assert.That(values[0]).IsEqualTo(ExplicitSize);
        run.ClearValue(useStyle ? FrameworkContentElement.StyleProperty : TextElement.FontSizeProperty);
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(ChangedSize);
        paragraph.FontSize = InitialSize;
        await Assert.That(values.Count).IsEqualTo(ThreeValues);
        await Assert.That(values[^1]).IsEqualTo(InitialSize);
    }

    /// <summary>Publishes detach and reparent transitions without retaining the old ancestor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachAndReparentRefreshNestedObservers()
    {
        var run = new Run("text");
        var span = new Span(run);
        var first = new Paragraph(span) { FontSize = InitialSize };
        var second = new Paragraph { FontSize = ChangedSize };
        var detachedSize = new Run().FontSize;
        var values = new List<object?>();
        using var subscription = run.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(first.Inlines.Remove(span)).IsTrue();
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(detachedSize);
        second.Inlines.Add(span);
        await Assert.That(values.Count).IsEqualTo(ThreeValues);
        await Assert.That(values[^1]).IsEqualTo(ChangedSize);
        first.FontSize = ExplicitSize;
        await Assert.That(values.Count).IsEqualTo(ThreeValues);
        second.FontSize = ExplicitSize;
        await Assert.That(values.Count).IsEqualTo(FourValues);
        await Assert.That(values[^1]).IsEqualTo(ExplicitSize);
    }

    /// <summary>Publishes inherited brushes while hyperlink theme setters shield their descendants.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentForegroundChangesRespectHyperlinkThemePrecedence()
    {
        var inheritedRun = new Run("inherited");
        var linkRun = new Run("link");
        var link = new Hyperlink(linkRun);
        var paragraph = new Paragraph(new Span(inheritedRun)) { Foreground = Brushes.Red };
        paragraph.Inlines.Add(link);
        var inherited = new List<object?>();
        var themed = new List<object?>();
        using var inheritedSubscription = inheritedRun.ObserveValue(TextElement.ForegroundProperty).Subscribe(new Observer<object?>(inherited.Add));
        using var themedSubscription = linkRun.ObserveValue(TextElement.ForegroundProperty).Subscribe(new Observer<object?>(themed.Add));
        var themeColor = ((SolidColorBrush)link.Foreground).Color;
        var replacementForeground = Brushes.White;
        paragraph.Foreground = replacementForeground;
        await Assert.That(inherited.Count).IsEqualTo(TwoValues);
        await Assert.That(inherited[^1]).IsSameReferenceAs(replacementForeground);
        await Assert.That(themed.Count).IsEqualTo(1);
        await Assert.That(((SolidColorBrush)themed[0]!).Color).IsEqualTo(themeColor);
        await Assert.That(((SolidColorBrush)linkRun.Foreground).Color).IsEqualTo(themeColor);
    }

    /// <summary>Publishes enabled and disabled hyperlink theme colors to nested run observers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentEnablementPublishesInheritedHyperlinkColors()
    {
        var run = new Run("link");
        var link = new Hyperlink(new Span(run));
        var editor = new RichTextBox(new FlowDocument(new Paragraph(link)));
        var values = new List<object?>();
        using var subscription = run.ObserveValue(TextElement.ForegroundProperty).Subscribe(new Observer<object?>(values.Add));
        var disabled = ((SolidColorBrush)link.Foreground).Color;
        await Assert.That(((SolidColorBrush)values[0]!).Color).IsEqualTo(disabled);
        editor.IsDocumentEnabled = true;
        var enabled = ((SolidColorBrush)link.Foreground).Color;
        await Assert.That(enabled).IsNotEqualTo(disabled);
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(((SolidColorBrush)values[^1]!).Color).IsEqualTo(enabled);
        editor.IsDocumentEnabled = false;
        await Assert.That(values.Count).IsEqualTo(ThreeValues);
        await Assert.That(((SolidColorBrush)values[^1]!).Color).IsEqualTo(disabled);
    }

    /// <summary>Refreshes children after the parent's observer rejects a committed value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingParentObserverDoesNotLeaveChildStorageStale()
    {
        var run = new Run("text");
        var paragraph = new Paragraph(run) { FontSize = InitialSize };
        var values = new List<object?>();
        using var childSubscription = run.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        using var parentSubscription = paragraph.ObserveChanges(TextElement.FontSizeProperty).Subscribe(
            new Observer<ReactivePropertyChange<object?>>(static _ => throw new InvalidOperationException("Observer rejected the committed value.")));
        await Assert.That(() => paragraph.FontSize = ChangedSize).Throws<InvalidOperationException>();
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(ChangedSize);
        await Assert.That(run.FontSize).IsEqualTo(ChangedSize);
    }

    /// <summary>Retains sibling notifications when a child observer reparents itself during propagation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildReparentingDuringNotificationDoesNotSkipSibling()
    {
        var moving = new Run("moving");
        var remaining = new Run("remaining");
        var first = new Paragraph(moving) { FontSize = InitialSize };
        first.Inlines.Add(remaining);
        var second = new Paragraph { FontSize = ExplicitSize };
        var values = new List<object?>();
        using var remainingSubscription = remaining.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        using var movingSubscription = moving.ObserveChanges(TextElement.FontSizeProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            if (!ReferenceEquals(moving.Parent, first))
            {
                return;
            }

            if (!first.Inlines.Remove(moving))
            {
                throw new InvalidOperationException("The moving inline was no longer attached.");
            }

            second.Inlines.Add(moving);
        }));
        first.FontSize = ChangedSize;
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(ChangedSize);
        await Assert.That(moving.Parent).IsSameReferenceAs(second);
        await Assert.That(moving.FontSize).IsEqualTo(ExplicitSize);
    }

    /// <summary>Exposes current document text while ownership changes publish inherited formatting.</summary>
    /// <param name="operation">The public collection operation to perform.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Add")]
    [Arguments("Remove")]
    [Arguments("Clear")]
    public async Task OwnershipObserversReadCurrentWarmedDocumentText(string operation)
    {
        var moving = new Run("moving");
        var first = new Paragraph { FontSize = InitialSize };
        var second = new Paragraph { FontSize = ChangedSize };
        var oldDocument = new FlowDocument(first);
        var newDocument = new FlowDocument(second);
        if (operation != "Add")
        {
            first.Inlines.Add(moving);
        }

        var warmedOld = new TextRange(oldDocument.ContentStart, oldDocument.ContentEnd).Text;
        var warmedNew = new TextRange(newDocument.ContentStart, newDocument.ContentEnd).Text;
        string? observedOld = null;
        string? observedNew = null;
        using var subscription = moving.ObserveChanges(TextElement.FontSizeProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            observedOld = new TextRange(oldDocument.ContentStart, oldDocument.ContentEnd).Text;
            observedNew = new TextRange(newDocument.ContentStart, newDocument.ContentEnd).Text;
        }));
        if (operation == "Add")
        {
            second.Inlines.Add(moving);
        }
        else if (operation == "Remove")
        {
            await Assert.That(first.Inlines.Remove(moving)).IsTrue();
        }
        else
        {
            first.Inlines.Clear();
        }

        await Assert.That(warmedOld).IsEqualTo(operation == "Add" ? "\r\n" : "moving\r\n");
        await Assert.That(warmedNew).IsEqualTo("\r\n");
        await Assert.That(observedOld).IsEqualTo("\r\n");
        await Assert.That(observedNew).IsEqualTo(operation == "Add" ? "moving\r\n" : "\r\n");
    }

    /// <summary>Commits replacement ownership before publishing an old child's failing observer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementRetainsExclusiveOwnershipWhenOldChildObserverThrows()
    {
        var previous = new Run("previous");
        var replacement = new Run("replacement");
        var paragraph = new Paragraph(previous) { FontSize = InitialSize };
        using var subscription = previous.ObserveChanges(TextElement.FontSizeProperty).Subscribe(
            new Observer<ReactivePropertyChange<object?>>(static _ => throw new InvalidOperationException("Observer rejected detachment.")));
        await Assert.That(() => paragraph.Inlines[0] = replacement).Throws<InvalidOperationException>();
        await Assert.That(previous.Parent).IsNull();
        await Assert.That(replacement.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(replacement);
        await Assert.That(() => new Paragraph().Inlines.Add(replacement)).Throws<InvalidOperationException>();
    }

    /// <summary>Publishes editor context formatting without treating inherited changes as document edits.</summary>
    /// <param name="enableDocument">Whether to change interaction state instead of font size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EditorContextRefreshDoesNotCreateTextChangesOrUndo(bool enableDocument)
    {
        var run = new Run("link");
        var link = new Hyperlink(new Span(run));
        var editor = new RichTextBox(new FlowDocument(new Paragraph(link)));
        var property = enableDocument ? TextElement.ForegroundProperty : TextElement.FontSizeProperty;
        var values = new List<object?>();
        using var subscription = run.ObserveValue(property).Subscribe(new Observer<object?>(values.Add));
        var textChanges = 0;
        editor.TextChanged += (_, _) => textChanges++;
        await Assert.That(editor.CanUndo).IsFalse();
        if (enableDocument)
        {
            editor.IsDocumentEnabled = true;
        }
        else
        {
            editor.FontSize = ChangedSize;
        }

        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(run.GetValue(property));
        await Assert.That(textChanges).IsEqualTo(0);
        await Assert.That(editor.CanUndo).IsFalse();
    }

    /// <summary>Retains real document edits made by inherited formatting observers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalEditDuringContextRefreshRetainsTextChangeAndUndo()
    {
        var run = new Run("before");
        var editor = new RichTextBox(new FlowDocument(new Paragraph(run)));
        using var subscription = run.ObserveChanges(TextElement.FontSizeProperty).Subscribe(
            new Observer<ReactivePropertyChange<object?>>(_ => run.Text = "after"));
        var textChanges = 0;
        editor.TextChanged += (_, _) => textChanges++;
        editor.FontSize = ChangedSize;
        await Assert.That(textChanges).IsEqualTo(1);
        await Assert.That(editor.CanUndo).IsTrue();
        await Assert.That(editor.Undo()).IsTrue();
        var document = editor.Document;
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("before\r\n");
    }

    /// <summary>Completes descendant and sibling refreshes after an observer failure and recovers for later mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiblingObserverFailureDoesNotInterruptPropagationOrLaterChanges()
    {
        var descendant = new Run("descendant");
        var throwingChild = new Span(descendant);
        var sibling = new Run("sibling");
        var paragraph = new Paragraph(throwingChild) { FontSize = InitialSize };
        paragraph.Inlines.Add(sibling);
        var descendantValues = new List<object?>();
        var siblingValues = new List<object?>();
        using var descendantSubscription = descendant.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(descendantValues.Add));
        using var siblingSubscription = sibling.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(siblingValues.Add));
        var observerFailure = new InvalidOperationException("The first child rejected the inherited value.");
        using var throwingSubscription = throwingChild.ObserveChanges(TextElement.FontSizeProperty).Subscribe(
            new Observer<ReactivePropertyChange<object?>>(_ => throw observerFailure));
        Exception? reportedFailure = null;
        try
        {
            paragraph.FontSize = ChangedSize;
        }
        catch (InvalidOperationException exception)
        {
            reportedFailure = exception;
        }

        await Assert.That(reportedFailure).IsSameReferenceAs(observerFailure);
        await Assert.That(descendantValues.Count).IsEqualTo(TwoValues);
        await Assert.That(descendantValues[^1]).IsEqualTo(ChangedSize);
        await Assert.That(siblingValues.Count).IsEqualTo(TwoValues);
        await Assert.That(siblingValues[^1]).IsEqualTo(ChangedSize);
        throwingSubscription.Dispose();
        paragraph.FontSize = ExplicitSize;
        await Assert.That(descendantValues.Count).IsEqualTo(ThreeValues);
        await Assert.That(descendantValues[^1]).IsEqualTo(ExplicitSize);
        await Assert.That(siblingValues.Count).IsEqualTo(ThreeValues);
        await Assert.That(siblingValues[^1]).IsEqualTo(ExplicitSize);
    }

    /// <summary>Skips a stale ownership snapshot entry after an earlier child's observer detaches its sibling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedSiblingDoesNotReceiveObsoleteAncestorValue()
    {
        var first = new Run("first");
        var detached = new Run("detached");
        var paragraph = new Paragraph(first) { FontSize = InitialSize };
        paragraph.Inlines.Add(detached);
        var defaultSize = new Run().FontSize;
        var values = new List<object?>();
        using var detachedSubscription = detached.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        using var firstSubscription = first.ObserveChanges(TextElement.FontSizeProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            if (paragraph.Inlines.Remove(detached))
            {
                return;
            }

            throw new InvalidOperationException("The sibling was already detached.");
        }));
        paragraph.FontSize = ChangedSize;
        await Assert.That(detached.Parent).IsNull();
        await Assert.That(values.Count).IsEqualTo(TwoValues);
        await Assert.That(values[^1]).IsEqualTo(defaultSize);
        await Assert.That(values).DoesNotContain(ChangedSize);
        await Assert.That(detached.FontSize).IsEqualTo(defaultSize);
    }
}
