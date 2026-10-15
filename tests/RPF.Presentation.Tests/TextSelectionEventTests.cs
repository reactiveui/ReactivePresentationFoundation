// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies selection event compatibility and inline insertion ownership.</summary>
public sealed class TextSelectionEventTests
{
    /// <summary>The identical selection request count.</summary>
    private const int RepeatedSelections = 2;

    /// <summary>The repeated selections plus the final text or range change.</summary>
    private const int TotalSelections = 3;

    /// <summary>The inline position inside the original run.</summary>
    private const int ContainerOffset = 2;

    /// <summary>The link position after the inserted inline.</summary>
    private const int LinkOffset = 3;

    /// <summary>Verifies selection notifications bubble, repeat, and remove typed handlers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainSelectionRoutesAndRepeats()
    {
        var parent = new Grid();
        var box = new TextBox { Text = "abc" };
        _ = parent.Children.Add(box);
        var calls = 0;
        var bubbled = 0;
        object? source = null;
        RoutedEventHandler handler = (_, _) => calls++;
        box.SelectionChanged += handler;
        parent.AddHandler(TextBoxBase.SelectionChangedEvent, new RoutedEventHandler((_, args) =>
        {
            bubbled++;
            source = args.Source;
        }));
        box.Select(1, 1);
        box.Select(1, 1);
        box.SelectionChanged -= handler;
        box.Text = "x";
        await Assert.That(calls).IsEqualTo(RepeatedSelections);
        await Assert.That(bubbled).IsEqualTo(TotalSelections);
        await Assert.That(source).IsSameReferenceAs(box);
    }

    /// <summary>Verifies formatting alone does not publish a selection event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RichSelectionRepeatsButFormattingDoesNotNotify()
    {
        var document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("abc")));
        var box = new RichTextBox(document);
        var calls = 0;
        box.SelectionChanged += (_, _) => calls++;
        box.Selection.Select(document.ContentStart, document.ContentStart);
        box.Selection.Select(document.ContentStart, document.ContentStart);
        box.Selection.ApplyPropertyValue(System.Windows.Documents.TextElement.FontWeightProperty, FontWeights.Bold);
        box.SelectAll();
        box.Selection.ApplyPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty, FontStyles.Italic);
        await Assert.That(calls).IsEqualTo(TotalSelections);
    }

    /// <summary>Verifies insertion splits a run inside its formatted span without rebuilding siblings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InlineConstructorsInsertInsideExistingOwner()
    {
        var run = new System.Windows.Documents.Run("abcd");
        var span = new System.Windows.Documents.Bold(run);
        var paragraph = new System.Windows.Documents.Paragraph(span);
        var document = new System.Windows.Documents.FlowDocument(paragraph);
        var button = new Button();
        var position = document.ContentStart.GetPositionAtOffset(ContainerOffset) ?? throw new InvalidOperationException();
        var container = new System.Windows.Documents.InlineUIContainer(button, position);
        var linkPosition = document.ContentStart.GetPositionAtOffset(LinkOffset) ?? throw new InvalidOperationException();
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("link"), linkPosition);
        var text = new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(text).IsEqualTo("ab\uFFFClinkcd\r\n");
        await Assert.That(paragraph.Inlines.FirstElement).IsSameReferenceAs(span);
        await Assert.That(span.Inlines.FirstElement).IsSameReferenceAs(run);
        await Assert.That(container.Child).IsSameReferenceAs(button);
        await Assert.That(container.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(link.FontWeight).IsEqualTo(FontWeights.Bold);
    }
}
