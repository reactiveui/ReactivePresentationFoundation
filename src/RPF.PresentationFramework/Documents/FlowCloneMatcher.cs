// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// Compares two independent copies of a flow document block by block and pairs their elements, which lets a layout of the older copy
/// stand in for the layout of the blocks at the start of the newer one that did not change.
/// </summary>
/// <remarks>
/// The comparison covers everything the layout of a block reads from the copy: the type of every element, its local property values, the text of its runs
/// and the order and number of its children. A value that cannot be compared exactly counts as a difference, so the match is conservative.
/// </remarks>
internal static class FlowCloneMatcher
{
    /// <summary>Finds the blocks at the start of two copies of a document that are the same, and pairs the elements of those blocks.</summary>
    /// <param name="older">The copy whose layout is available.</param>
    /// <param name="newer">The copy that is laid out now.</param>
    /// <param name="pairs">Receives the element of the newer copy for each element of the older copy, for the elements of the blocks that match.</param>
    /// <returns>The number of blocks at the start of both documents that are the same, which is zero when the documents themselves differ.</returns>
    internal static int MatchBlocks(FlowDocument older, FlowDocument newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (!HaveSameDocumentValues(older, newer, false))
        {
            return 0;
        }

        var olderBlocks = older.Blocks;
        var newerBlocks = newer.Blocks;
        var count = Math.Min(olderBlocks.Count, newerBlocks.Count);
        for (var index = 0; index < count; index++)
        {
            if (!MatchBlock(olderBlocks[index], newerBlocks[index], pairs))
            {
                return index;
            }
        }

        return count;
    }

    /// <summary>Compares a block of a document, or of an older copy, with a block of a copy, without pairing the elements; a block container may hold its element or its stand-in.</summary>
    /// <param name="older">The block of the document or of an older copy.</param>
    /// <param name="newer">The block of the copy.</param>
    /// <returns>Whether the blocks are the same.</returns>
    internal static bool MatchBlock(Block older, Block newer) => MatchBlock(older, newer, null);

    /// <summary>Compares the local property values of two copies of a document, including the properties that decide the height of its pages, their margin and their columns.</summary>
    /// <param name="older">The first document.</param>
    /// <param name="newer">The second document.</param>
    /// <returns>Whether both set the same properties to values that are the same.</returns>
    internal static bool HaveSameValues(FlowDocument older, FlowDocument newer) => HaveSameDocumentValues(older, newer, true);

    /// <summary>Compares two blocks and the elements inside them.</summary>
    /// <param name="older">The block of the older copy.</param>
    /// <param name="newer">The block of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the blocks are the same.</returns>
    private static bool MatchBlock(Block older, Block newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older.GetType() != newer.GetType() || !HaveSameLocalValues(older, newer))
        {
            return false;
        }

        pairs?[older] = newer;
        return (older, newer) switch
        {
            (Paragraph first, Paragraph second) => MatchInlines(first.InlineItems, second.InlineItems, pairs),
            (Section first, Section second) => MatchBlocks(first.BlockItems, second.BlockItems, pairs),
            (List first, List second) => MatchListItems(first.ListItems, second.ListItems, pairs),
            (Table first, Table second) => MatchTable(first, second, pairs),
            (BlockUIContainer first, BlockUIContainer second) => MatchContainer(first, second, pairs),
            _ => false,
        };
    }

    /// <summary>Checks whether a run holds a retained physical shell, which a copy keeps and the comparison does not look into.</summary>
    /// <param name="run">The run.</param>
    /// <returns>Whether the run holds a shell.</returns>
    private static bool IsSplit(Run run) => run.EditingSplitChild is not null;

    /// <summary>Compares two collections of blocks.</summary>
    /// <param name="older">The blocks of the older copy.</param>
    /// <param name="newer">The blocks of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the blocks are the same.</returns>
    private static bool MatchBlocks(BlockCollection older, BlockCollection newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older.Count != newer.Count)
        {
            return false;
        }

        for (var index = 0; index < older.Count; index++)
        {
            if (!MatchBlock(older[index], newer[index], pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two collections of inlines.</summary>
    /// <param name="older">The inlines of the older copy.</param>
    /// <param name="newer">The inlines of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the inlines are the same.</returns>
    private static bool MatchInlines(InlineCollection older, InlineCollection newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older.Count != newer.Count)
        {
            return false;
        }

        for (var index = 0; index < older.Count; index++)
        {
            if (!MatchInline(older[index], newer[index], pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two inlines and the elements inside them.</summary>
    /// <param name="older">The inline of the older copy.</param>
    /// <param name="newer">The inline of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the inlines are the same.</returns>
    private static bool MatchInline(Inline older, Inline newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older.GetType() != newer.GetType() || !HaveSameLocalValues(older, newer))
        {
            return false;
        }

        pairs?[older] = newer;
        return (older, newer) switch
        {
            (Run first, Run second) => !IsSplit(first) && !IsSplit(second) && string.Equals(first.Text, second.Text, StringComparison.Ordinal),
            (LineBreak, LineBreak) => true,
            (Span first, Span second) => MatchInlines(first.InlineItems, second.InlineItems, pairs),
            (AnchoredBlock first, AnchoredBlock second) => MatchBlocks(first.Blocks, second.Blocks, pairs),
            (InlineUIContainer first, InlineUIContainer second) => MatchChild(first.Child, second.Child, pairs),
            _ => false,
        };
    }

    /// <summary>Compares two collections of list items.</summary>
    /// <param name="older">The items of the older copy.</param>
    /// <param name="newer">The items of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the items are the same.</returns>
    private static bool MatchListItems(ListItemCollection older, ListItemCollection newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older.Count != newer.Count)
        {
            return false;
        }

        for (var index = 0; index < older.Count; index++)
        {
            var first = older[index];
            var second = newer[index];
            if (!HaveSameLocalValues(first, second))
            {
                return false;
            }

            pairs?[first] = second;
            if (!MatchBlocks(first.Blocks, second.Blocks, pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two tables: their columns, row groups, rows and cells.</summary>
    /// <param name="older">The table of the older copy.</param>
    /// <param name="newer">The table of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the tables are the same.</returns>
    private static bool MatchTable(Table older, Table newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        var olderColumns = older.Columns;
        var newerColumns = newer.Columns;
        if (olderColumns.Count != newerColumns.Count)
        {
            return false;
        }

        for (var index = 0; index < olderColumns.Count; index++)
        {
            if (!HaveSameLocalValues(olderColumns[index], newerColumns[index]))
            {
                return false;
            }

            pairs?[olderColumns[index]] = newerColumns[index];
        }

        var olderGroups = older.RowGroups;
        var newerGroups = newer.RowGroups;
        if (olderGroups.Count != newerGroups.Count)
        {
            return false;
        }

        for (var index = 0; index < olderGroups.Count; index++)
        {
            if (!MatchRowGroup(olderGroups[index], newerGroups[index], pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two row groups.</summary>
    /// <param name="older">The row group of the older copy.</param>
    /// <param name="newer">The row group of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the row groups are the same.</returns>
    private static bool MatchRowGroup(TableRowGroup older, TableRowGroup newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        var olderRows = older.Rows;
        var newerRows = newer.Rows;
        if (!HaveSameLocalValues(older, newer) || olderRows.Count != newerRows.Count)
        {
            return false;
        }

        pairs?[older] = newer;
        for (var index = 0; index < olderRows.Count; index++)
        {
            if (!MatchRow(olderRows[index], newerRows[index], pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two rows.</summary>
    /// <param name="older">The row of the older copy.</param>
    /// <param name="newer">The row of the newer copy.</param>
    /// <param name="pairs">Receives the pairs of elements.</param>
    /// <returns>Whether the rows are the same.</returns>
    private static bool MatchRow(TableRow older, TableRow newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        var olderCells = older.Cells;
        var newerCells = newer.Cells;
        if (!HaveSameLocalValues(older, newer) || olderCells.Count != newerCells.Count)
        {
            return false;
        }

        pairs?[older] = newer;
        for (var index = 0; index < olderCells.Count; index++)
        {
            var first = olderCells[index];
            var second = newerCells[index];
            if (!HaveSameLocalValues(first, second))
            {
                return false;
            }

            pairs?[first] = second;
            if (!MatchBlocks(first.Blocks, second.Blocks, pairs))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two block containers: they are the same when both hold no element, or the stand-ins in both measure the same element.</summary>
    /// <param name="older">The container of the older copy.</param>
    /// <param name="newer">The container of the newer copy.</param>
    /// <param name="pairs">Receives the pair of stand-ins.</param>
    /// <returns>Whether the containers are the same.</returns>
    private static bool MatchContainer(BlockUIContainer older, BlockUIContainer newer, Dictionary<DependencyObject, DependencyObject>? pairs) => MatchChild(older.Child, newer.Child, pairs);

    /// <summary>Compares the elements of two user interface containers: the same when both hold none, or both stand for the same element.</summary>
    /// <param name="older">The element of the container of the older copy.</param>
    /// <param name="newer">The element of the container of the newer copy.</param>
    /// <param name="pairs">Receives the pair of stand-ins.</param>
    /// <returns>Whether the elements are the same.</returns>
    private static bool MatchChild(UIElement? older, UIElement? newer, Dictionary<DependencyObject, DependencyObject>? pairs)
    {
        if (older is null || newer is null)
        {
            return older is null && newer is null;
        }

        if (!ReferenceEquals(older is FlowMeasureProxy standIn ? standIn.Target : older, newer is FlowMeasureProxy other ? other.Target : newer))
        {
            return false;
        }

        if (older is FlowMeasureProxy first && newer is FlowMeasureProxy second)
        {
            pairs?[first] = second;
        }

        return true;
    }

    /// <summary>Compares the local property values of two copies of a document, apart from the properties that decide the height of its pages, their margin and their columns.</summary>
    /// <param name="older">The first document.</param>
    /// <param name="newer">The second document.</param>
    /// <param name="includeGeometry">Whether the properties that decide the pages are compared too.</param>
    /// <returns>Whether both set the same other properties to values that are the same.</returns>
    /// <remarks>
    /// The layout of the blocks reads the width of the columns from its inputs, not from these properties, so blocks that were laid out for one page geometry
    /// stand in for blocks of another geometry that gives the columns the same width. The widths of the page stay compared because tables read them.
    /// </remarks>
    private static bool HaveSameDocumentValues(FlowDocument older, FlowDocument newer, bool includeGeometry)
    {
        var first = older.GetLocalValueEnumerator();
        var second = newer.GetLocalValueEnumerator();
        var counted = 0;
        while (first.MoveNext())
        {
            var entry = first.Current;
            if (!includeGeometry && IsPageGeometry(entry.Property))
            {
                continue;
            }

            counted++;
            if (!TryFindValue(ref second, entry.Property, out var other) || !AreValuesEqual(entry.Value, other))
            {
                return false;
            }
        }

        second.Reset();
        while (second.MoveNext())
        {
            if (includeGeometry || !IsPageGeometry(second.Current.Property))
            {
                counted--;
            }
        }

        return counted == 0;
    }

    /// <summary>Checks whether a property of a document only decides the height of its pages, the margin of its pages or its columns.</summary>
    /// <param name="property">The property.</param>
    /// <returns>Whether the property is one of them.</returns>
    private static bool IsPageGeometry(DependencyProperty property) =>
        ReferenceEquals(property, FlowDocument.PageHeightProperty) || ReferenceEquals(property, FlowDocument.MinPageHeightProperty)
        || ReferenceEquals(property, FlowDocument.MaxPageHeightProperty) || ReferenceEquals(property, FlowDocument.PagePaddingProperty)
        || ReferenceEquals(property, FlowDocument.ColumnWidthProperty) || ReferenceEquals(property, FlowDocument.ColumnGapProperty)
        || ReferenceEquals(property, FlowDocument.IsColumnWidthFlexibleProperty) || ReferenceEquals(property, FlowDocument.ColumnRuleWidthProperty)
        || ReferenceEquals(property, FlowDocument.ColumnRuleBrushProperty);

    /// <summary>Compares the local property values of two elements.</summary>
    /// <param name="older">The first element.</param>
    /// <param name="newer">The second element.</param>
    /// <returns>Whether both set the same properties to values that are the same; the text of runs, which a physical edit projects, is compared by the caller.</returns>
    private static bool HaveSameLocalValues(DependencyObject older, DependencyObject newer)
    {
        var excluded = older is Run ? Run.TextProperty : null;
        if (older.TryGetStoredLocalValues(out var stored, excluded) && newer.TryGetStoredLocalValues(out var storedNewer, excluded))
        {
            return HaveSameStoredValues(stored, storedNewer, excluded);
        }

        var first = older.GetLocalValueEnumerator();
        var second = newer.GetLocalValueEnumerator();
        if (first.Count != second.Count)
        {
            return false;
        }

        while (first.MoveNext())
        {
            var entry = first.Current;
            if (!TryFindValue(ref second, entry.Property, out var other) || !AreValuesEqual(entry.Value, other))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares the stored local assignments of two elements, which are their local values.</summary>
    /// <param name="older">The assignments of the first element, or null when it has none.</param>
    /// <param name="newer">The assignments of the second element, or null when it has none.</param>
    /// <param name="excluded">A property that is not compared, or null.</param>
    /// <returns>Whether both set the same other properties to values that are the same.</returns>
    private static bool HaveSameStoredValues(Dictionary<DependencyProperty, object?>? older, Dictionary<DependencyProperty, object?>? newer, DependencyProperty? excluded)
    {
        var counted = 0;
        if (older is not null)
        {
            foreach (var pair in older)
            {
                if (ReferenceEquals(pair.Value, DependencyProperty.UnsetValue) || ReferenceEquals(pair.Key, excluded))
                {
                    continue;
                }

                counted++;
                if (!HasStoredValue(newer, pair.Key, pair.Value))
                {
                    return false;
                }
            }
        }

        return counted == CountStoredValues(newer, excluded);
    }

    /// <summary>Checks whether stored local assignments set a property to a value that is the same as another one.</summary>
    /// <param name="values">The assignments, or null when there are none.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The other value.</param>
    /// <returns>Whether the property is set to a value that is the same.</returns>
    private static bool HasStoredValue(Dictionary<DependencyProperty, object?>? values, DependencyProperty property, object? value) =>
        values is not null && values.TryGetValue(property, out var stored) && !ReferenceEquals(stored, DependencyProperty.UnsetValue) && AreValuesEqual(value, stored);

    /// <summary>Counts the stored local assignments that are local values.</summary>
    /// <param name="values">The assignments, or null when there are none.</param>
    /// <param name="excluded">A property that is not counted, or null.</param>
    /// <returns>The number of assignments of other properties that do not hold <see cref="DependencyProperty.UnsetValue"/>.</returns>
    private static int CountStoredValues(Dictionary<DependencyProperty, object?>? values, DependencyProperty? excluded)
    {
        var count = 0;
        if (values is null)
        {
            return count;
        }

        foreach (var pair in values)
        {
            if (!ReferenceEquals(pair.Value, DependencyProperty.UnsetValue) && !ReferenceEquals(pair.Key, excluded))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Finds the local value of a property in a set of local values.</summary>
    /// <param name="values">The local values.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>Whether the property is set.</returns>
    private static bool TryFindValue(ref LocalValueEnumerator values, DependencyProperty property, out object? value)
    {
        values.Reset();
        while (values.MoveNext())
        {
            if (ReferenceEquals(values.Current.Property, property))
            {
                value = values.Current.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>Compares two property values; a value that is not known to be the same counts as different.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <returns>Whether the values are the same.</returns>
    private static bool AreValuesEqual(object? first, object? second)
    {
        if (Equals(first, second))
        {
            return true;
        }

        return (first, second) switch
        {
            (SolidColorBrush left, SolidColorBrush right) => left.Color == right.Color && BitConverter.DoubleToInt64Bits(left.Opacity) == BitConverter.DoubleToInt64Bits(right.Opacity)
                && AreTransformsEqual(left.Transform, right.Transform) && AreTransformsEqual(left.RelativeTransform, right.RelativeTransform),
            (TextDecorationCollection left, TextDecorationCollection right) => AreDecorationsEqual(left, right),
            (TextEffectCollection left, TextEffectCollection right) => left.Count + right.Count == 0,
            _ => false,
        };
    }

    /// <summary>Compares two transforms.</summary>
    /// <param name="first">The first transform, or null.</param>
    /// <param name="second">The second transform, or null.</param>
    /// <returns>Whether both map points the same way.</returns>
    private static bool AreTransformsEqual(Transform? first, Transform? second) =>
        ReferenceEquals(first, second) || (first is not null && second is not null && first.Value == second.Value);

    /// <summary>Compares two collections of text decorations that draw with the brush of the text.</summary>
    /// <param name="first">The first collection.</param>
    /// <param name="second">The second collection.</param>
    /// <returns>Whether both hold the same decorations; a decoration with its own pen counts as different.</returns>
    private static bool AreDecorationsEqual(TextDecorationCollection first, TextDecorationCollection second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (var index = 0; index < first.Count; index++)
        {
            var left = first[index];
            var right = second[index];
            if (left.Pen is not null || right.Pen is not null || left.Location != right.Location || BitConverter.DoubleToInt64Bits(left.PenOffset) != BitConverter.DoubleToInt64Bits(right.PenOffset)
                || left.PenOffsetUnit != right.PenOffsetUnit || left.PenThicknessUnit != right.PenThicknessUnit)
            {
                return false;
            }
        }

        return true;
    }
}
