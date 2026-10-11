// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the flow document list, its list items, and the block container of a user interface element.</summary>
[NotInParallel]
public sealed class FlowListTests
{
    /// <summary>A new list shows discs, starts at one, and has no list items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListStartsWithDiscMarkersAndNoItems()
    {
        var list = new List();
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        await Assert.That(list.StartIndex).IsEqualTo(1);
        await Assert.That(double.IsNaN(list.MarkerOffset)).IsTrue();
        await Assert.That(list.ListItems.Count).IsEqualTo(0);
    }

    /// <summary>List marker properties use WPF's accepted ranges and layout metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerPropertiesValidateWpfValues()
    {
        const double maximumOffset = 1_000_000;
        const double beyondMaximum = maximumOffset + 1;
        var list = new List();
        foreach (var style in Enum.GetValues<TextMarkerStyle>())
        {
            await Assert.That(List.MarkerStyleProperty.IsValidValue(style)).IsTrue();
        }

        await Assert.That(List.MarkerStyleProperty.IsValidValue((TextMarkerStyle)(-1))).IsFalse();
        await Assert.That(List.StartIndexProperty.IsValidValue(0)).IsFalse();
        await Assert.That(List.StartIndexProperty.IsValidValue(int.MaxValue)).IsTrue();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(double.NaN)).IsTrue();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(-maximumOffset)).IsTrue();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(maximumOffset)).IsTrue();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(-beyondMaximum)).IsFalse();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(beyondMaximum)).IsFalse();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(double.PositiveInfinity)).IsFalse();
        await Assert.That(List.MarkerOffsetProperty.IsValidValue(double.NegativeInfinity)).IsFalse();
        await Assert.That(() => list.StartIndex = 0).Throws<ArgumentException>();
        await Assert.That(() => list.MarkerStyle = (TextMarkerStyle)(-1)).Throws<ArgumentException>();
        await Assert.That(() => list.MarkerOffset = beyondMaximum).Throws<ArgumentException>();
        await Assert.That(list.StartIndex).IsEqualTo(1);
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        await Assert.That(double.IsNaN(list.MarkerOffset)).IsTrue();
        foreach (var property in new[] { List.MarkerStyleProperty, List.MarkerOffsetProperty, List.StartIndexProperty })
        {
            var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(List));
            await Assert.That(metadata.AffectsMeasure).IsTrue();
            await Assert.That(metadata.AffectsRender).IsTrue();
        }
    }

    /// <summary>A list created with an item holds that item, and the item reports its list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListCreatedWithAnItemOwnsIt()
    {
        var item = new ListItem();
        var list = new List(item);
        await Assert.That(list.ListItems.Count).IsEqualTo(1);
        await Assert.That(list.ListItems[0]).IsSameReferenceAs(item);
        await Assert.That(item.List).IsSameReferenceAs(list);
    }

    /// <summary>List items report their neighbours, and the first and last items of the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListItemsNavigateToTheirNeighbours()
    {
        var list = new List();
        var first = new ListItem();
        var second = new ListItem();
        list.ListItems.Add(first);
        list.ListItems.Add(second);

        await Assert.That(first.NextListItem).IsSameReferenceAs(second);
        await Assert.That(second.PreviousListItem).IsSameReferenceAs(first);
        await Assert.That(first.PreviousListItem).IsNull();
        await Assert.That(second.NextListItem).IsNull();
        await Assert.That(list.ListItems.FirstListItem).IsSameReferenceAs(first);
        await Assert.That(list.ListItems.LastListItem).IsSameReferenceAs(second);
    }

    /// <summary>A list item without a list has no neighbours or sibling collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrphanListItemHasNoSiblings()
    {
        var item = new ListItem();
        await Assert.That(item.List).IsNull();
        await Assert.That(item.SiblingListItems).IsNull();
        await Assert.That(item.NextListItem).IsNull();
    }

    /// <summary>A list item has its text defaults and an empty block collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListItemHasDefaultTextSettings()
    {
        var item = new ListItem();
        await Assert.That(item.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(item.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        await Assert.That(item.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
        await Assert.That(item.Margin).IsEqualTo(default(Thickness));
        await Assert.That(item.Blocks.Count).IsEqualTo(0);
    }

    /// <summary>List item layout properties share Block identities and inherited values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListItemSharesBlockLayoutProperties()
    {
        const double lineHeight = 24;
        var paragraph = new Paragraph(new Run("inherited"));
        var item = new ListItem(paragraph);
        var list = new List(item) { FlowDirection = FlowDirection.RightToLeft };
        _ = new FlowDocument(list);
        Block.SetTextAlignment(item, TextAlignment.Center);
        Block.SetLineHeight(item, lineHeight);
        await Assert.That(ListItem.MarginProperty).IsSameReferenceAs(Block.MarginProperty);
        await Assert.That(ListItem.PaddingProperty).IsSameReferenceAs(Block.PaddingProperty);
        await Assert.That(ListItem.BorderBrushProperty).IsSameReferenceAs(Block.BorderBrushProperty);
        await Assert.That(ListItem.BorderThicknessProperty).IsSameReferenceAs(Block.BorderThicknessProperty);
        await Assert.That(ListItem.FlowDirectionProperty).IsSameReferenceAs(Block.FlowDirectionProperty);
        await Assert.That(ListItem.LineHeightProperty).IsSameReferenceAs(Block.LineHeightProperty);
        await Assert.That(ListItem.LineStackingStrategyProperty).IsSameReferenceAs(Block.LineStackingStrategyProperty);
        await Assert.That(ListItem.TextAlignmentProperty).IsSameReferenceAs(Block.TextAlignmentProperty);
        await Assert.That(item.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(item.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(Block.GetLineHeight(paragraph)).IsEqualTo(lineHeight);
        await Assert.That(() => item.Padding = new(-1)).Throws<ArgumentException>();
        await Assert.That(() => item.LineHeight = 0).Throws<ArgumentException>();
    }

    /// <summary>Serialization decisions depend on the manager, not whether blocks exist.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListItemCreatedWithAParagraphHoldsItAsABlock()
    {
        var empty = new ListItem();
        await Assert.That(empty.ShouldSerializeBlocks(null!)).IsFalse();

        var item = new ListItem(new Paragraph());
        await Assert.That(item.Blocks.Count).IsEqualTo(1);
        await Assert.That(item.ShouldSerializeBlocks(null!)).IsFalse();
        var manager = new System.Windows.Markup.XamlDesignerSerializationManager(null!);
        await Assert.That(empty.ShouldSerializeBlocks(manager)).IsTrue();
        await Assert.That(item.ShouldSerializeBlocks(manager)).IsTrue();
        var results = WriterSerializationDecisions(empty, item);
        await Assert.That(results.Empty).IsFalse();
        await Assert.That(results.Populated).IsFalse();
        var attribute = typeof(ListItem).GetMethod(nameof(ListItem.ShouldSerializeBlocks))!.GetCustomAttribute<EditorBrowsableAttribute>();
        await Assert.That(attribute!.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>A block container holds the element it was created with, and an empty one holds none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockContainerHoldsItsElement()
    {
        await Assert.That(new BlockUIContainer().Child).IsNull();

        var child = new Border();
        var container = new BlockUIContainer(child);
        await Assert.That(container.Child).IsSameReferenceAs(child);
    }

    /// <summary>Checks the XML-writer serialization mode for list items.</summary>
    /// <param name="empty">The empty item.</param>
    /// <param name="item">The populated item.</param>
    /// <returns>The two serialization decisions.</returns>
    private static (bool Empty, bool Populated) WriterSerializationDecisions(ListItem empty, ListItem item)
    {
        using var text = new StringWriter();
        using var writer = System.Xml.XmlWriter.Create(text);
        var manager = new System.Windows.Markup.XamlDesignerSerializationManager(writer);
        return (empty.ShouldSerializeBlocks(manager), item.ShouldSerializeBlocks(manager));
    }
}
