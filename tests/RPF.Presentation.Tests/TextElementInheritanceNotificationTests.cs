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
            style.Setters.Add(new(TextElement.FontSizeProperty, ExplicitSize));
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
        paragraph.Foreground = Brushes.White;
        await Assert.That(inherited.Count).IsEqualTo(TwoValues);
        await Assert.That(inherited[^1]).IsSameReferenceAs(Brushes.White);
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
}
