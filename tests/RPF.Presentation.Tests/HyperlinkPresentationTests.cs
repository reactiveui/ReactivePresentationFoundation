// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native hyperlink presentation and value precedence.</summary>
public sealed class HyperlinkPresentationTests
{
    /// <summary>The number of replay, assignment, and restoration values.</summary>
    private const int ExpectedValueCount = 3;

    /// <summary>The parent document green channel.</summary>
    private const byte ParentGreenChannel = 128;

    /// <summary>The native enabled hyperlink color.</summary>
    private static readonly Color LinkColor = Color.FromRgb(0, 102, 204);

    /// <summary>The native disabled hyperlink color.</summary>
    private static readonly Color DisabledColor = Color.FromRgb(109, 109, 109);

    /// <summary>The explicit style color.</summary>
    private static readonly Color StyleColor = Color.FromRgb(128, 0, 128);

    /// <summary>Verifies default theme formatting leaves local values unset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultFormattingUsesBlueAndUnderlineWithoutLocalAssignments()
    {
        var link = new Hyperlink(new Run("link"));
        await Assert.That(((SolidColorBrush)link.GetValue(TextElement.ForegroundProperty)!).Color).IsEqualTo(LinkColor);
        var decorations = GetDecorations(link);
        await Assert.That(decorations.Count).IsEqualTo(1);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
        await Assert.That(link.HasLocalValue(TextElement.ForegroundProperty)).IsFalse();
        await Assert.That(link.HasLocalValue(Inline.TextDecorationsProperty)).IsFalse();
    }

    /// <summary>Verifies inherited parent colors cannot override hyperlink theme setters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParentFormattingLeavesHyperlinkThemeColorEffective()
    {
        var link = new Hyperlink(new Run("link"));
        var paragraph = new Paragraph(link) { Foreground = Brushes.Red };
        var document = new FlowDocument(paragraph) { Foreground = new SolidColorBrush(Color.FromRgb(0, ParentGreenChannel, 0)) };
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
        paragraph.Foreground = new SolidColorBrush(StyleColor);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
        await Assert.That(document.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Verifies editor enablement changes the default color while preserving local values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DocumentEnablementAndClearRestoreDefaultColor()
    {
        var link = new Hyperlink(new Run("link"));
        var editor = new RichTextBox(new FlowDocument(new Paragraph(link)));
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(DisabledColor);
        editor.IsDocumentEnabled = true;
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
        link.SetValue(TextElement.ForegroundProperty, Brushes.Red);
        editor.IsDocumentEnabled = false;
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(Colors.Red);
        link.ClearValue(TextElement.ForegroundProperty);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(DisabledColor);
        editor.IsDocumentEnabled = true;
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
    }

    /// <summary>Verifies explicit style setters precede the theme and local assignments precede style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitStyleAndClearRespectThemePrecedence()
    {
        var link = new Hyperlink(new Run("link"));
        var style = new Style(typeof(Hyperlink));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, new SolidColorBrush(StyleColor)));
        style.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Strikethrough));
        link.SetValue(FrameworkElement.StyleProperty, style);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(StyleColor);
        var decorations = GetDecorations(link);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.Strikethrough);
        link.Foreground = Brushes.Red;
        link.SetValue(Inline.TextDecorationsProperty, TextDecorations.OverLine);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(Colors.Red);
        decorations = GetDecorations(link);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.OverLine);
        link.ClearValue(TextElement.ForegroundProperty);
        link.ClearValue(Inline.TextDecorationsProperty);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(StyleColor);
        decorations = GetDecorations(link);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.Strikethrough);
        link.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
        decorations = GetDecorations(link);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Verifies reactive replay and local clear agree with effective dependency-property reads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValueReplaysThemeAndPublishesLocalClear()
    {
        var link = new Hyperlink(new Run("link"));
        var values = new List<object?>();
        using var subscription = link.ObserveValue(TextElement.ForegroundProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(((SolidColorBrush)values[0]!).Color).IsEqualTo(LinkColor);
        link.Foreground = Brushes.Red;
        link.ClearValue(TextElement.ForegroundProperty);
        await Assert.That(values.Count).IsEqualTo(ExpectedValueCount);
        await Assert.That(((SolidColorBrush)values[1]!).Color).IsEqualTo(Colors.Red);
        await Assert.That(((SolidColorBrush)values[2]!).Color).IsEqualTo(LinkColor);
        await Assert.That(values[2]).IsEqualTo(link.GetValue(TextElement.ForegroundProperty));
    }

    /// <summary>Verifies editor state changes publish the effective default color.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValuePublishesDocumentEnablementColors()
    {
        var link = new Hyperlink(new Run("link"));
        var editor = new RichTextBox(new FlowDocument(new Paragraph(link)));
        var values = new List<object?>();
        using var subscription = link.ObserveValue(TextElement.ForegroundProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(((SolidColorBrush)values[0]!).Color).IsEqualTo(DisabledColor);
        editor.IsDocumentEnabled = true;
        editor.IsDocumentEnabled = false;
        await Assert.That(values.Count).IsEqualTo(ExpectedValueCount);
        await Assert.That(((SolidColorBrush)values[1]!).Color).IsEqualTo(LinkColor);
        await Assert.That(((SolidColorBrush)values[2]!).Color).IsEqualTo(DisabledColor);
    }

    /// <summary>Verifies inline decoration getters do not inherit parent decoration ranges.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChildDecorationGetterDoesNotInheritHyperlinkUnderline()
    {
        var run = new Run("link");
        var link = new Hyperlink(run);
        var decorations = run.GetValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        await Assert.That(decorations is null || decorations.Count == 0).IsTrue();
        await Assert.That(link.Inlines.Count).IsEqualTo(1);
    }

    /// <summary>Verifies observing a child does not freeze subsequent inherited font reads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InheritedFontReadRemainsCurrentAfterObservationAndClear()
    {
        const double initialSize = 18;
        const double changedSize = 24;
        const double localSize = 30;
        var run = new Run("link");
        var link = new Hyperlink(run);
        var paragraph = new Paragraph(link) { FontSize = initialSize };
        var values = new List<object?>();
        using var subscription = run.ObserveValue(TextElement.FontSizeProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(values[0]).IsEqualTo(initialSize);
        await Assert.That(run.FontSize).IsEqualTo(initialSize);
        paragraph.FontSize = changedSize;
        await Assert.That(run.FontSize).IsEqualTo(changedSize);
        run.FontSize = localSize;
        run.ClearValue(TextElement.FontSizeProperty);
        await Assert.That(run.FontSize).IsEqualTo(changedSize);
    }

    /// <summary>Verifies local null remains explicit until clearing restores the theme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LocalNullRemainsEffectiveUntilCleared()
    {
        var link = new Hyperlink(new Run("link"));
        link.SetValue(TextElement.ForegroundProperty, null);
        link.SetValue(Inline.TextDecorationsProperty, null);
        await Assert.That(link.GetValue(TextElement.ForegroundProperty)).IsNull();
        await Assert.That(link.GetValue(Inline.TextDecorationsProperty)).IsNull();
        await Assert.That(link.HasLocalValue(TextElement.ForegroundProperty)).IsTrue();
        link.ClearValue(TextElement.ForegroundProperty);
        link.ClearValue(Inline.TextDecorationsProperty);
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
        await Assert.That(GetDecorations(link).Count).IsEqualTo(1);
    }

    /// <summary>Verifies content styles collect inherited setters before overriding setters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentStyleCollectsBasedOnSetters()
    {
        var basedOn = new Style(typeof(Hyperlink));
        basedOn.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
        basedOn.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Strikethrough));
        var style = new Style(typeof(Hyperlink), basedOn);
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, new SolidColorBrush(StyleColor)));
        var link = new Hyperlink(new Run("link")) { Style = style };
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(StyleColor);
        await Assert.That(GetDecorations(link)[0].Location).IsEqualTo(TextDecorationLocation.Strikethrough);
        link.Style = null;
        await Assert.That(((SolidColorBrush)link.Foreground).Color).IsEqualTo(LinkColor);
    }

    /// <summary>Verifies first local and style changes preserve old values and document mutation scopes.</summary>
    /// <param name="useStyle">Whether the first assignment comes from a content style.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstFormattingAssignmentPublishesOldThemeAndCurrentDocument(bool useStyle)
    {
        const string replacementText = "replacement";
        var run = new Run("link");
        var link = new Hyperlink(run);
        var document = new FlowDocument(new Paragraph(link));
        var fullRange = new TextRange(document.ContentStart, document.ContentEnd);
        var warmed = fullRange.Text;
        string? observedText = null;
        using var subscription = link.ObserveChanges(TextElement.ForegroundProperty).Subscribe(new Observer<ReactivePropertyChange<object?>>(_ =>
        {
            run.Text = replacementText;
            observedText = new TextRange(document.ContentStart, document.ContentEnd).Text;
        }));
        if (useStyle)
        {
            var style = new Style(typeof(Hyperlink));
            style.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
            link.Style = style;
        }
        else
        {
            link.Foreground = Brushes.Red;
        }

        await Assert.That(warmed).IsEqualTo("link\r\n");
        await Assert.That(observedText).IsEqualTo($"{replacementText}\r\n");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(observedText);
    }

    /// <summary>Verifies undo snapshots preserve the explicit hyperlink style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UndoPreservesExplicitContentStyle()
    {
        var style = new Style(typeof(Hyperlink));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, new SolidColorBrush(StyleColor)));
        style.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Strikethrough));
        var run = new Run("link");
        var link = new Hyperlink(run) { Style = style };
        var editor = new RichTextBox(new FlowDocument(new Paragraph(link))) { IsDocumentEnabled = true };
        run.Text = "changed";
        await Assert.That(editor.Undo()).IsTrue();
        var restored = (Hyperlink)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        await Assert.That(((SolidColorBrush)restored.Foreground).Color).IsEqualTo(StyleColor);
        await Assert.That(GetDecorations(restored)[0].Location).IsEqualTo(TextDecorationLocation.Strikethrough);
        await Assert.That(restored.Style).IsEqualTo(style);
    }

    /// <summary>Reads the required effective hyperlink decoration collection.</summary>
    /// <param name="link">The hyperlink to inspect.</param>
    /// <returns>The non-null decoration collection.</returns>
    private static TextDecorationCollection GetDecorations(Hyperlink link) =>
        link.GetValue(Inline.TextDecorationsProperty) as TextDecorationCollection ?? throw new InvalidOperationException("The hyperlink requires a decoration collection.");
}
