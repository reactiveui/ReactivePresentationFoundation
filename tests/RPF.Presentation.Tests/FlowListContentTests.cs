// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text and layout of flow-document list content.</summary>
[NotInParallel]
public sealed class FlowListContentTests
{
    /// <summary>Captures the active text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>List item and nested list paragraphs participate in document order and layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListParagraphsParticipateInTextAndLayout()
    {
        const double width = 400;
        const double height = 300;
        var first = new Run("first item");
        var nested = new Run("nested item");
        var last = new Run("last item");
        var inner = new List(new ListItem(new Paragraph(nested))) { MarkerStyle = TextMarkerStyle.None };
        var firstItem = new ListItem(new Paragraph(first));
        firstItem.Blocks.Add(inner);
        var outer = new List(firstItem) { MarkerStyle = TextMarkerStyle.None };
        outer.ListItems.Add(new(new Paragraph(last)));
        var document = new FlowDocument(new Paragraph(new Run("before")));
        document.Blocks.Add(outer);
        document.Blocks.Add(new Paragraph(new Run("after")));
        var editor = new RichTextBox(document) { Width = width, Height = height };
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        var firstRect = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var nestedRect = nested.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var lastRect = last.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        await Assert.That(text).IsEqualTo("before\r\nfirst item\r\nnested item\r\nlast item\r\nafter\r\n");
        await Assert.That(firstRect.IsEmpty).IsFalse();
        await Assert.That(nestedRect.Y).IsGreaterThan(firstRect.Y);
        await Assert.That(lastRect.Y).IsGreaterThan(nestedRect.Y);
    }

    /// <summary>Editing list text invalidates the flattened content snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListTextChangesRefreshDocumentText()
    {
        const string original = "original";
        var run = new Run(original);
        var list = new List(new ListItem(new Paragraph(run))) { MarkerStyle = TextMarkerStyle.None };
        var document = new FlowDocument(list);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        await Assert.That(range.Text).Contains(original);
        run.Text = "changed";
        await Assert.That(range.Text).Contains("changed");
        await Assert.That(range.Text).DoesNotContain(original);
    }

    /// <summary>Explicit list and item insets apply to nested and wrapped content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListInsetsApplyToWrappedAndNestedLines()
    {
        const double width = 100;
        const double height = 300;
        const double fontSize = 10;
        const double outerMargin = 3;
        const double outerBorder = 2;
        const double outerPadding = 12;
        const double itemMargin = 4;
        const double itemBorder = 1;
        const double itemPadding = 7;
        const double outerInset = outerMargin + outerBorder + outerPadding;
        const double itemInset = itemMargin + itemBorder + itemPadding;
        const double nestedInset = 6;
        const int wrappedOffset = 6;
        var first = new Run("aa aa aa aa");
        var nestedText = new Run("nested");
        var nested = new List(new ListItem(new Paragraph(nestedText))) { MarkerStyle = TextMarkerStyle.None, Padding = new(0) };
        var item = new ListItem(new Paragraph(first));
        item.Blocks.Add(nested);
        var list = new List(item) { MarkerStyle = TextMarkerStyle.None, Padding = new(0) };
        var document = new FlowDocument(list) { FontSize = fontSize };
        var editor = new RichTextBox(document) { Width = width, Height = height };
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var before = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        list.Margin = new(outerMargin, 0, 0, 0);
        list.BorderThickness = new(outerBorder, 0, 0, 0);
        list.Padding = new(outerPadding, 0, 0, 0);
        item.Margin = new(itemMargin, 0, 0, 0);
        item.BorderThickness = new(itemBorder, 0, 0, 0);
        item.Padding = new(itemPadding, 0, 0, 0);
        nested.Padding = new(nestedInset, 0, 0, 0);
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var after = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var wrapped = first.ContentStart.GetPositionAtOffset(wrappedOffset)!.GetCharacterRect(LogicalDirection.Forward);
        var nestedRect = nestedText.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        await Assert.That(before.IsEmpty).IsFalse();
        await Assert.That(after.X - before.X).IsEqualTo(outerInset + itemInset);
        await Assert.That(wrapped.Y).IsGreaterThan(after.Y);
        await Assert.That(wrapped.X).IsEqualTo(after.X);
        await Assert.That(nestedRect.X - after.X).IsEqualTo(nestedInset);
    }

    /// <summary>Explicit right insets constrain wrapping and alignment, including nested lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightInsetsConstrainListLines()
    {
        const double width = 100;
        const double height = 300;
        const double fontSize = 10;
        const double listMargin = 3;
        const double listBorder = 2;
        const double listPadding = 8;
        const double itemMargin = 4;
        const double itemBorder = 1;
        const double itemPadding = 7;
        const double rightInset = listMargin + listBorder + listPadding + itemMargin + itemBorder + itemPadding;
        const double nestedInset = 5;
        const int thirdWord = 6;
        var wrapping = new Run("aa aa aa");
        var aligned = new Run("right");
        var nestedText = new Run("nested");
        var item = new ListItem(new Paragraph(wrapping));
        item.Blocks.Add(new Paragraph(aligned) { TextAlignment = TextAlignment.Right });
        var nested = new List(new ListItem(new Paragraph(nestedText) { TextAlignment = TextAlignment.Right })) { MarkerStyle = TextMarkerStyle.None, Padding = new(0) };
        item.Blocks.Add(nested);
        var list = new List(item) { MarkerStyle = TextMarkerStyle.None, Padding = new(0) };
        var document = new FlowDocument(list) { FontSize = fontSize };
        var editor = new RichTextBox(document) { Width = width, Height = height };
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var beforeWord = wrapping.ContentStart.GetPositionAtOffset(thirdWord)!.GetCharacterRect(LogicalDirection.Forward);
        var beforeAligned = aligned.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var beforeNested = nestedText.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        list.Margin = new(0, 0, listMargin, 0);
        list.BorderThickness = new(0, 0, listBorder, 0);
        list.Padding = new(0, 0, listPadding, 0);
        item.Margin = new(0, 0, itemMargin, 0);
        item.BorderThickness = new(0, 0, itemBorder, 0);
        item.Padding = new(0, 0, itemPadding, 0);
        nested.Padding = new(0, 0, nestedInset, 0);
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var afterWord = wrapping.ContentStart.GetPositionAtOffset(thirdWord)!.GetCharacterRect(LogicalDirection.Forward);
        var afterAligned = aligned.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var afterNested = nestedText.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        await Assert.That(beforeWord.IsEmpty).IsFalse();
        await Assert.That(afterWord.Y).IsGreaterThan(beforeWord.Y);
        await Assert.That(beforeAligned.X - afterAligned.X).IsEqualTo(rightInset);
        await Assert.That(beforeNested.X - afterNested.X).IsEqualTo(rightInset + nestedInset);
    }

    /// <summary>Explicit vertical padding and borders apply once at each list-box boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalInsetsFollowNestedListBoundaries()
    {
        const double width = 400;
        const double height = 400;
        const double outerTop = 6;
        const double outerBottom = 8;
        const double firstTop = 4;
        const double firstBottom = 6;
        const double nestedTop = 3;
        const double nestedBottom = 5;
        const double secondTop = 5;
        const double secondBottom = 7;
        const double border = 1;
        var first = new Run("first");
        var nestedText = new Run("inner");
        var second = new Run("second");
        var after = new Run("after");
        var nestedItem = new ListItem(new Paragraph(nestedText));
        var nested = new List(nestedItem) { MarkerStyle = TextMarkerStyle.None };
        var firstItem = new ListItem(new Paragraph(first));
        firstItem.Blocks.Add(nested);
        var secondItem = new ListItem(new Paragraph(second));
        var list = new List(firstItem) { MarkerStyle = TextMarkerStyle.None };
        list.ListItems.Add(secondItem);
        var document = new FlowDocument(new Paragraph(new Run("before")));
        document.Blocks.Add(list);
        document.Blocks.Add(new Paragraph(after));
        var editor = new RichTextBox(document) { Width = width, Height = height };
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var firstBefore = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var nestedBefore = nestedText.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var secondBefore = second.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var afterBefore = after.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        list.BorderThickness = new(0, border, 0, border);
        list.Padding = new(0, outerTop - border, 0, outerBottom - border);
        firstItem.BorderThickness = new(0, border, 0, border);
        firstItem.Padding = new(0, firstTop - border, 0, firstBottom - border);
        nested.BorderThickness = new(0, border, 0, border);
        nested.Padding = new(0, nestedTop - border, 0, nestedBottom - border);
        secondItem.BorderThickness = new(0, border, 0, border);
        secondItem.Padding = new(0, secondTop - border, 0, secondBottom - border);
        editor.Measure(new(width, height));
        editor.Arrange(new(0, 0, width, height));
        editor.UpdateLayout();
        var firstAfter = first.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var nestedAfter = nestedText.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var secondAfter = second.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var afterAfter = after.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        await Assert.That(firstAfter.Y - firstBefore.Y).IsEqualTo(outerTop + firstTop);
        await Assert.That(nestedAfter.Y - nestedBefore.Y).IsEqualTo(outerTop + firstTop + nestedTop);
        await Assert.That(secondAfter.Y - secondBefore.Y).IsEqualTo(outerTop + firstTop + nestedTop + nestedBottom + firstBottom + secondTop);
        await Assert.That(afterAfter.Y - afterBefore.Y).IsEqualTo(outerTop + firstTop + nestedTop + nestedBottom + firstBottom + secondTop + secondBottom + outerBottom);
    }

    /// <summary>Undo retains list structure and explicit marker and item properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndoRestoresListStructure()
    {
        const string initialText = "initial item";
        const int startIndex = 4;
        const double padding = 7;
        var run = new Run(initialText);
        var item = new ListItem(new Paragraph(run)) { Padding = new(padding) };
        var list = new List(item) { MarkerStyle = TextMarkerStyle.Decimal, StartIndex = startIndex, Padding = new(padding) };
        var document = new FlowDocument(list);
        var editor = new RichTextBox(document);
        run.Text = "revised";
        _ = editor.Undo();
        var restored = (List)document.Blocks.FirstBlock;
        await Assert.That(restored.MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
        await Assert.That(restored.StartIndex).IsEqualTo(startIndex);
        await Assert.That(restored.Padding).IsEqualTo(new(padding));
        await Assert.That(restored.ListItems.FirstListItem.Padding).IsEqualTo(new(padding));
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).Contains(initialText);
    }
}
