// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <content>The cell cache, the four cell groups, the definition arrays and the distribution of spanning cells.</content>
public partial class Grid
{
    /// <summary>The comparison that orders definitions for distributing a span within the preferred size.</summary>
    private static readonly Comparison<DefinitionBase> SpanPreferredDistributionOrderComparer = ComparePreferredDistributionOrder;

    /// <summary>The comparison that orders definitions for distributing a span within the maximum size.</summary>
    private static readonly Comparison<DefinitionBase> SpanMaxDistributionOrderComparer = CompareMaxDistributionOrder;

    /// <summary>The shared scratch array of the layouts of the thread.</summary>
    [ThreadStatic]
    private static WeakReference<DefinitionBase[]> _sharedTempDefinitions;

    /// <summary>Puts a cell at the head of its group.</summary>
    /// <param name="extData">The data of the grid.</param>
    /// <param name="cell">The cell, whose link to the next cell is set.</param>
    /// <param name="index">The index of the cell.</param>
    /// <returns>Whether the cell is a group 3 cell in an auto row.</returns>
    private static bool AddToGroup(ExtendedData extData, ref CellCache cell, int index)
    {
        if (cell.IsStarV)
        {
            // A cell that spans a star column is not auto, even when it spans an auto column too.
            if (cell.IsAutoU && !cell.IsStarU)
            {
                cell.Next = extData.CellGroup2;
                extData.CellGroup2 = index;
            }
            else
            {
                cell.Next = extData.CellGroup4;
                extData.CellGroup4 = index;
            }

            return false;
        }

        if (!cell.IsStarU)
        {
            cell.Next = extData.CellGroup1;
            extData.CellGroup1 = index;
            return false;
        }

        cell.Next = extData.CellGroup3;
        extData.CellGroup3 = index;
        return cell.IsAutoV;
    }

    /// <summary>Copies the definitions in use of a collection's storage to an array.</summary>
    /// <typeparam name="T">The definition type.</typeparam>
    /// <param name="items">The storage of the collection.</param>
    /// <param name="count">The number of definitions in use.</param>
    /// <returns>The array.</returns>
    private static DefinitionBase[] CopyDefinitions<T>(T[] items, int count)
        where T : DefinitionBase
    {
        var result = new DefinitionBase[count];
        for (var i = 0; i < count; i++)
        {
            result[i] = items[i];
        }

        return result;
    }

    /// <summary>Gets the shared scratch array of the thread, or a new one when it is too short.</summary>
    /// <param name="requiredLength">The length the scratch array needs.</param>
    /// <returns>The scratch array.</returns>
    private static DefinitionBase[] SharedTempDefinitions(int requiredLength)
    {
        if (_sharedTempDefinitions is not null && _sharedTempDefinitions.TryGetTarget(out var shared) && shared.Length >= requiredLength)
        {
            return shared;
        }

        var created = new DefinitionBase[requiredLength];
        if (_sharedTempDefinitions is null)
        {
            _sharedTempDefinitions = new(created);
        }
        else
        {
            _sharedTempDefinitions.SetTarget(created);
        }

        return created;
    }

    /// <summary>Calculates the one dimensional measure size of a range of definitions.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="start">The first definition of the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <returns>The measure size, which uses the minimum size in place of the preferred size of auto definitions.</returns>
    private static double GetMeasureSizeForRange(DefinitionBase[] definitions, int start, int count)
    {
        var measureSize = 0D;
        for (var i = start + count - 1; i >= start; i--)
        {
            measureSize += definitions[i].SizeType == LayoutTimeSizeType.Auto ? definitions[i].MinSize : definitions[i].MeasureSize;
        }

        return measureSize;
    }

    /// <summary>Accumulates the length types of a range of definitions.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="start">The first definition of the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <returns>The length types in the range.</returns>
    private static LayoutTimeSizeType GetLengthTypeForRange(DefinitionBase[] definitions, int start, int count)
    {
        var lengthType = LayoutTimeSizeType.None;
        for (var i = start + count - 1; i >= start; i--)
        {
            lengthType |= definitions[i].SizeType;
        }

        return lengthType;
    }

    /// <summary>Registers a span for delayed processing.</summary>
    /// <param name="store">The storage, created on the first span.</param>
    /// <param name="start">The first definition of the span.</param>
    /// <param name="count">The number of definitions in the span.</param>
    /// <param name="u">Whether the span is a column span.</param>
    /// <param name="value">The size to store; the biggest value wins when the span exists already.</param>
    private static void RegisterSpan(ref Hashtable store, int start, int count, bool u, double value)
    {
        store ??= [];
        var key = new SpanKey(start, count, u);
        if (store[key] is double existing && value <= existing)
        {
            return;
        }

        store[key] = value;
    }

    /// <summary>Distributes a minimum size back to a range of definitions.</summary>
    /// <param name="definitions">The definitions that receive the distribution.</param>
    /// <param name="start">The first definition of the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <param name="requestedSize">The size that has to fit into the range.</param>
    /// <param name="tempDefinitions">The scratch array.</param>
    private static void EnsureMinSizeInDefinitionRange(DefinitionBase[] definitions, int start, int count, double requestedSize, DefinitionBase[] tempDefinitions)
    {
        // Distributing nothing needs no processing.
        if (IsZero(requestedSize))
        {
            return;
        }

        var range = default(RangeSizes);
        AccumulateRange(definitions, start, count, tempDefinitions, ref range);

        // A range that is big enough already needs no processing.
        if (requestedSize <= range.MinSize)
        {
            return;
        }

        if (requestedSize <= range.PreferredSize)
        {
            DistributeWithinPreferredSize(tempDefinitions, count, requestedSize, range.AutoCount);
        }
        else if (requestedSize <= range.MaxSize)
        {
            DistributeWithinMaxSize(tempDefinitions, count, requestedSize, range);
        }
        else
        {
            DistributeBeyondMaxSize(tempDefinitions, count, requestedSize, range);
        }
    }

    /// <summary>Sums up the sizes in a range, counts its auto definitions, copies it to the scratch array and caches the maximum size of each definition.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="start">The first definition of the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <param name="tempDefinitions">The scratch array that receives the range.</param>
    /// <param name="range">The sums.</param>
    private static void AccumulateRange(DefinitionBase[] definitions, int start, int count, DefinitionBase[] tempDefinitions, ref RangeSizes range)
    {
        var end = start + count;
        for (var i = start; i < end; ++i)
        {
            var minSize = definitions[i].MinSize;
            var maxSize = Math.Max(definitions[i].UserMaxSize, minSize);
            range.MinSize += minSize;
            range.PreferredSize += definitions[i].PreferredSize;
            range.MaxSize += maxSize;
            definitions[i].SizeCache = maxSize;
            if (range.MaxMaxSize < maxSize)
            {
                range.MaxMaxSize = maxSize;
            }

            if (definitions[i].UserSize.IsAuto)
            {
                range.AutoCount++;
            }

            tempDefinitions[i - start] = definitions[i];
        }
    }

    /// <summary>
    /// Distributes a request that fits into the preferred size of the range: auto definitions stay tight and the others are brought to
    /// equal minimum sizes without exceeding their preferred size. The definitions are sorted with the auto ones first, then by preferred size.
    /// </summary>
    /// <param name="tempDefinitions">The scratch array that holds the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <param name="requestedSize">The size that has to fit into the range.</param>
    /// <param name="autoDefinitionsCount">The number of auto definitions in the range.</param>
    private static void DistributeWithinPreferredSize(DefinitionBase[] tempDefinitions, int count, double requestedSize, int autoDefinitionsCount)
    {
        tempDefinitions.AsSpan(0, count).Sort(SpanPreferredDistributionOrderComparer);
        var sizeToDistribute = requestedSize;
        int i;
        for (i = 0; i < autoDefinitionsCount; ++i)
        {
            sizeToDistribute -= tempDefinitions[i].MinSize;
        }

        for (; i < count; ++i)
        {
            var newMinSize = Math.Min(sizeToDistribute / (count - i), tempDefinitions[i].PreferredSize);
            if (newMinSize > tempDefinitions[i].MinSize)
            {
                tempDefinitions[i].UpdateMinSize(newMinSize);
            }

            sizeToDistribute -= newMinSize;
        }
    }

    /// <summary>
    /// Distributes a request bigger than the preferred size that fits into the maximum size of the range: the non-auto definitions grow
    /// first, up to their maximum, and the auto ones only when they must. The definitions are sorted with the non-auto ones first, by maximum size.
    /// </summary>
    /// <param name="tempDefinitions">The scratch array that holds the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <param name="requestedSize">The size that has to fit into the range.</param>
    /// <param name="range">The sums of the range.</param>
    private static void DistributeWithinMaxSize(DefinitionBase[] tempDefinitions, int count, double requestedSize, RangeSizes range)
    {
        tempDefinitions.AsSpan(0, count).Sort(SpanMaxDistributionOrderComparer);
        var sizeToDistribute = requestedSize - range.PreferredSize;
        var nonAutoCount = count - range.AutoCount;
        int i;
        for (i = 0; i < nonAutoCount; ++i)
        {
            var preferredSize = tempDefinitions[i].PreferredSize;
            var newMinSize = preferredSize + (sizeToDistribute / (nonAutoCount - i));
            tempDefinitions[i].UpdateMinSize(Math.Min(newMinSize, tempDefinitions[i].SizeCache));
            sizeToDistribute -= tempDefinitions[i].MinSize - preferredSize;
        }

        for (; i < count; ++i)
        {
            var preferredSize = tempDefinitions[i].MinSize;
            var newMinSize = preferredSize + (sizeToDistribute / (count - i));
            tempDefinitions[i].UpdateMinSize(Math.Min(newMinSize, tempDefinitions[i].SizeCache));
            sizeToDistribute -= tempDefinitions[i].MinSize - preferredSize;
        }
    }

    /// <summary>Distributes a request bigger than the maximum size of the range, so that every definition receives an equal size where it can.</summary>
    /// <param name="tempDefinitions">The scratch array that holds the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <param name="requestedSize">The size that has to fit into the range.</param>
    /// <param name="range">The sums of the range.</param>
    private static void DistributeBeyondMaxSize(DefinitionBase[] tempDefinitions, int count, double requestedSize, RangeSizes range)
    {
        var equalSize = requestedSize / count;
        if (equalSize < range.MaxMaxSize && !AreCloseToEpsilon(equalSize, range.MaxMaxSize))
        {
            // The equal size is less than the biggest maximum: smaller definitions grow faster than bigger ones.
            var totalRemainingSize = (range.MaxMaxSize * count) - range.MaxSize;
            var sizeToDistribute = requestedSize - range.MaxSize;
            for (var i = 0; i < count; ++i)
            {
                var deltaSize = (range.MaxMaxSize - tempDefinitions[i].SizeCache) * sizeToDistribute / totalRemainingSize;
                tempDefinitions[i].UpdateMinSize(tempDefinitions[i].SizeCache + deltaSize);
            }

            return;
        }

        for (var i = 0; i < count; ++i)
        {
            tempDefinitions[i].UpdateMinSize(equalSize);
        }
    }

    /// <summary>Orders auto definitions first, by minimum size, then the others by preferred size.</summary>
    /// <param name="x">The first definition.</param>
    /// <param name="y">The second definition.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int ComparePreferredDistributionOrder(DefinitionBase x, DefinitionBase y)
    {
        if (x.UserSize.IsAuto)
        {
            return y.UserSize.IsAuto ? x.MinSize.CompareTo(y.MinSize) : -1;
        }

        return y.UserSize.IsAuto ? 1 : x.PreferredSize.CompareTo(y.PreferredSize);
    }

    /// <summary>Orders the non-auto definitions first, by cached maximum size, then the auto ones by cached maximum size.</summary>
    /// <param name="x">The first definition.</param>
    /// <param name="y">The second definition.</param>
    /// <returns>The sign of the comparison.</returns>
    private static int CompareMaxDistributionOrder(DefinitionBase x, DefinitionBase y)
    {
        if (x.UserSize.IsAuto)
        {
            return y.UserSize.IsAuto ? x.SizeCache.CompareTo(y.SizeCache) : 1;
        }

        return y.UserSize.IsAuto ? -1 : x.SizeCache.CompareTo(y.SizeCache);
    }

    /// <summary>Rebuilds the cell cache when it is dirty.</summary>
    private void ValidateCells()
    {
        if (!CellsStructureDirty)
        {
            return;
        }

        ValidateCellsCore();
        CellsStructureDirty = false;
    }

    /// <summary>Reads the position of every child and distributes the children into the four cell groups.</summary>
    private void ValidateCellsCore()
    {
        var children = InternalChildren;
        var extData = _data;
        extData.CellCachesCollection = new CellCache[children.Count];
        extData.CellGroup1 = int.MaxValue;
        extData.CellGroup2 = int.MaxValue;
        extData.CellGroup3 = int.MaxValue;
        extData.CellGroup4 = int.MaxValue;
        var hasStarCellsU = false;
        var hasStarCellsV = false;
        var hasGroup3CellsInAutoRows = false;
        for (var i = PrivateCells.Length - 1; i >= 0; --i)
        {
            var cell = CreateCell(children[i]);
            hasStarCellsU |= cell.IsStarU;
            hasStarCellsV |= cell.IsStarV;
            hasGroup3CellsInAutoRows |= AddToGroup(extData, ref cell, i);
            PrivateCells[i] = cell;
        }

        HasStarCellsU = hasStarCellsU;
        HasStarCellsV = hasStarCellsV;
        HasGroup3CellsInAutoRows = hasGroup3CellsInAutoRows;
    }

    /// <summary>Reads the cell position and the length types of a child, clamped to the definitions.</summary>
    /// <param name="child">The child.</param>
    /// <returns>The cell.</returns>
    private CellCache CreateCell(UIElement child)
    {
        // The column and the row are clamped to the last definition, a span to the end of the grid.
        var columnIndex = Math.Min(GetColumn(child), DefinitionsU.Length - 1);
        var rowIndex = Math.Min(GetRow(child), DefinitionsV.Length - 1);
        var columnSpan = Math.Min(GetColumnSpan(child), DefinitionsU.Length - columnIndex);
        var rowSpan = Math.Min(GetRowSpan(child), DefinitionsV.Length - rowIndex);
        return new()
        {
            ColumnIndex = columnIndex,
            RowIndex = rowIndex,
            ColumnSpan = columnSpan,
            RowSpan = rowSpan,
            SizeTypeU = GetLengthTypeForRange(DefinitionsU, columnIndex, columnSpan),
            SizeTypeV = GetLengthTypeForRange(DefinitionsV, rowIndex, rowSpan),
        };
    }

    /// <summary>Initializes the column array to the column definitions or to a single column.</summary>
    private void ValidateDefinitionsUStructure()
    {
        if (!ColumnDefinitionCollectionDirty)
        {
            return;
        }

        var columns = _columnDefinitions;
        _data.DefinitionsU = columns is null || columns.Count == 0 ? [new ColumnDefinition()] : CopyDefinitions(columns.InternalItems, columns.Count);
        ColumnDefinitionCollectionDirty = false;
    }

    /// <summary>Initializes the row array to the row definitions or to a single row.</summary>
    private void ValidateDefinitionsVStructure()
    {
        if (!RowDefinitionCollectionDirty)
        {
            return;
        }

        var rows = _rowDefinitions;
        _data.DefinitionsV = rows is null || rows.Count == 0 ? [new RowDefinition()] : CopyDefinitions(rows.InternalItems, rows.Count);
        RowDefinitionCollectionDirty = false;
    }

    /// <summary>Clears the dirty state of the grid and releases the scratch array.</summary>
    private void SetValid()
    {
        var extData = _data;
        if (extData?.TempDefinitions is null)
        {
            return;
        }

        Array.Clear(extData.TempDefinitions, 0, Math.Max(DefinitionsU.Length, DefinitionsV.Length));
        extData.TempDefinitions = null;
    }

    /// <summary>The sums of the sizes of a range of definitions.</summary>
    private struct RangeSizes
    {
        /// <summary>Gets or sets the number of auto definitions.</summary>
        internal int AutoCount { get; set; }

        /// <summary>Gets or sets the sum of the minimum sizes.</summary>
        internal double MinSize { get; set; }

        /// <summary>Gets or sets the sum of the preferred sizes.</summary>
        internal double PreferredSize { get; set; }

        /// <summary>Gets or sets the sum of the maximum sizes.</summary>
        internal double MaxSize { get; set; }

        /// <summary>Gets or sets the biggest maximum size.</summary>
        internal double MaxMaxSize { get; set; }
    }

    /// <summary>The cached position and length types of a cell.</summary>
    private struct CellCache
    {
        /// <summary>Gets or sets the column index.</summary>
        internal int ColumnIndex { get; set; }

        /// <summary>Gets or sets the row index.</summary>
        internal int RowIndex { get; set; }

        /// <summary>Gets or sets the number of columns the cell spans.</summary>
        internal int ColumnSpan { get; set; }

        /// <summary>Gets or sets the number of rows the cell spans.</summary>
        internal int RowSpan { get; set; }

        /// <summary>Gets or sets the length types of the columns of the cell.</summary>
        internal LayoutTimeSizeType SizeTypeU { get; set; }

        /// <summary>Gets or sets the length types of the rows of the cell.</summary>
        internal LayoutTimeSizeType SizeTypeV { get; set; }

        /// <summary>Gets or sets the index of the next cell of the group.</summary>
        internal int Next { get; set; }

        /// <summary>Gets a value indicating whether a column of the cell is a star column.</summary>
        internal readonly bool IsStarU => (SizeTypeU & LayoutTimeSizeType.Star) != 0;

        /// <summary>Gets a value indicating whether a column of the cell is an auto column.</summary>
        internal readonly bool IsAutoU => (SizeTypeU & LayoutTimeSizeType.Auto) != 0;

        /// <summary>Gets a value indicating whether a row of the cell is a star row.</summary>
        internal readonly bool IsStarV => (SizeTypeV & LayoutTimeSizeType.Star) != 0;

        /// <summary>Gets a value indicating whether a row of the cell is an auto row.</summary>
        internal readonly bool IsAutoV => (SizeTypeV & LayoutTimeSizeType.Auto) != 0;
    }

    /// <summary>The data a grid with definitions caches.</summary>
    private sealed class ExtendedData
    {
        /// <summary>Gets or sets the column definitions of the layout.</summary>
        internal DefinitionBase[] DefinitionsU { get; set; }

        /// <summary>Gets or sets the row definitions of the layout.</summary>
        internal DefinitionBase[] DefinitionsV { get; set; }

        /// <summary>Gets or sets the cached cell positions, one per child.</summary>
        internal CellCache[] CellCachesCollection { get; set; }

        /// <summary>Gets or sets the index of the first cell of the first group.</summary>
        internal int CellGroup1 { get; set; }

        /// <summary>Gets or sets the index of the first cell of the second group.</summary>
        internal int CellGroup2 { get; set; }

        /// <summary>Gets or sets the index of the first cell of the third group.</summary>
        internal int CellGroup3 { get; set; }

        /// <summary>Gets or sets the index of the first cell of the fourth group.</summary>
        internal int CellGroup4 { get; set; }

        /// <summary>Gets or sets the scratch array of the layout.</summary>
        internal DefinitionBase[] TempDefinitions { get; set; }
    }

    /// <summary>The key of a registered span.</summary>
    /// <param name="start">The first definition of the span.</param>
    /// <param name="count">The number of definitions in the span.</param>
    /// <param name="u">Whether the span is a column span.</param>
    private sealed class SpanKey(int start, int count, bool u)
    {
        /// <summary>Gets the first definition of the span.</summary>
        internal int Start => start;

        /// <summary>Gets the number of definitions in the span.</summary>
        internal int Count => count;

        /// <summary>Gets a value indicating whether the span is a column span.</summary>
        internal bool U => u;

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            var hash = start ^ (count << 2);
            return u ? hash & 0x7ffffff : hash | 0x8000000;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is SpanKey key && key.Start == start && key.Count == count && key.U == u;
    }
}
