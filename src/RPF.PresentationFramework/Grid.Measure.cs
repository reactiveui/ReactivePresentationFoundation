// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <content>The measure pass: the order of the four cell groups and the measure of one cell.</content>
public partial class Grid
{
    /// <summary>Measures the grid with the order WPF measures its four cell groups in.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The desired extent.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        ListenToNotifications = true;
        MeasureOverrideInProgress = true;
        try
        {
            return _data is null ? MeasureWithoutDefinitions(availableSize) : MeasureWithDefinitions(_data, availableSize);
        }
        finally
        {
            MeasureOverrideInProgress = false;
        }
    }

    /// <summary>Classifies the length of a definition for the measure and gets the size it measures with.</summary>
    /// <param name="definition">The definition.</param>
    /// <param name="treatStarAsAuto">Whether star lengths are treated as auto.</param>
    /// <param name="userMinSize">The minimum size the user set.</param>
    /// <param name="userMaxSize">The maximum size the user set.</param>
    /// <returns>The layout time type, the size of the length and the minimum size of the definition.</returns>
    private static (LayoutTimeSizeType SizeType, double UserSize, double UserMinSize) ClassifyLength(DefinitionBase definition, bool treatStarAsAuto, double userMinSize, double userMaxSize)
    {
        switch (definition.UserSize.GridUnitType)
        {
            case GridUnitType.Pixel:
            {
                // A fixed length is also the least the definition measures with, which defeats squishy behavior.
                var userSize = definition.UserSize.Value;
                return (LayoutTimeSizeType.Pixel, userSize, Math.Max(userMinSize, Math.Min(userSize, userMaxSize)));
            }

            case GridUnitType.Star:
                return (treatStarAsAuto ? LayoutTimeSizeType.Auto : LayoutTimeSizeType.Star, double.PositiveInfinity, userMinSize);

            default:
                return (LayoutTimeSizeType.Auto, double.PositiveInfinity, userMinSize);
        }
    }

    /// <summary>Calculates the desired size of an array of definitions.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <returns>The sum of the minimum sizes.</returns>
    private static double CalculateDesiredSize(DefinitionBase[] definitions)
    {
        var desiredSize = 0D;
        for (var i = 0; i < definitions.Length; ++i)
        {
            desiredSize += definitions[i].MinSize;
        }

        return desiredSize;
    }

    /// <summary>Measures every child with the constraint, as a grid that never touched its definitions does.</summary>
    /// <param name="constraint">The constraint.</param>
    /// <returns>The largest desired size.</returns>
    private Size MeasureWithoutDefinitions(Size constraint)
    {
        var width = 0D;
        var height = 0D;
        var children = InternalChildren;
        for (int i = 0, count = children.Count; i < count; ++i)
        {
            var child = children[i];
            child.Measure(constraint);
            width = Math.Max(width, child.DesiredSize.Width);
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new(width, height);
    }

    /// <summary>Measures the cells group by group, resolving the star definitions between the groups.</summary>
    /// <param name="extData">The data of the grid with definitions.</param>
    /// <param name="constraint">The constraint.</param>
    /// <returns>The desired extent.</returns>
    private Size MeasureWithDefinitions(ExtendedData extData, Size constraint)
    {
        ValidateStructure(constraint);
        ValidateCells();

        // Grid classifies cells into four groups by the kind of column and row they belong to (group 1: fixed and auto in both
        // directions; group 2: star row and auto column; group 3: star column and fixed or auto row; group 4: the rest), and measures
        // them in that order so that the star definitions are resolved before the cells that depend on them. Group 2 and 3 can depend
        // on each other when an auto row holds a star column cell and a star row holds an auto column cell: the loop in
        // MeasureCircularGroups settles that case.
        MeasureCellsGroup(extData.CellGroup1, false, false);
        if (!HasGroup3CellsInAutoRows)
        {
            MeasureStarsVFirst(extData, constraint);
        }
        else if (extData.CellGroup2 > PrivateCells.Length)
        {
            MeasureStarsUFirst(extData, constraint);
        }
        else
        {
            MeasureCircularGroups(extData, constraint);
        }

        MeasureCellsGroup(extData.CellGroup4, false, false);
        return new(CalculateDesiredSize(DefinitionsU), CalculateDesiredSize(DefinitionsV));
    }

    /// <summary>Validates the definitions of both directions for a measure with the constraint.</summary>
    /// <param name="constraint">The constraint.</param>
    private void ValidateStructure(Size constraint)
    {
        var sizeToContentU = double.IsPositiveInfinity(constraint.Width);
        var sizeToContentV = double.IsPositiveInfinity(constraint.Height);
        if (RowDefinitionCollectionDirty || ColumnDefinitionCollectionDirty)
        {
            _definitionIndices = null;
            if (UseLayoutRounding)
            {
                _roundingErrors = null;
            }
        }

        ValidateDefinitionsUStructure();
        ValidateDefinitionsLayout(DefinitionsU, sizeToContentU);
        ValidateDefinitionsVStructure();
        ValidateDefinitionsLayout(DefinitionsV, sizeToContentV);
        CellsStructureDirty |= SizeToContentU != sizeToContentU || SizeToContentV != sizeToContentV;
        SizeToContentU = sizeToContentU;
        SizeToContentV = sizeToContentV;
    }

    /// <summary>Measures the groups when no group 3 cell lies in an auto row: the rows resolve first.</summary>
    /// <param name="extData">The data of the grid with definitions.</param>
    /// <param name="constraint">The constraint.</param>
    private void MeasureStarsVFirst(ExtendedData extData, Size constraint)
    {
        if (HasStarCellsV)
        {
            ResolveStar(DefinitionsV, constraint.Height);
        }

        MeasureCellsGroup(extData.CellGroup2, false, false);
        if (HasStarCellsU)
        {
            ResolveStar(DefinitionsU, constraint.Width);
        }

        MeasureCellsGroup(extData.CellGroup3, false, false);
    }

    /// <summary>Measures the groups when group 3 lies in auto rows and group 2 is empty: the columns resolve first.</summary>
    /// <param name="extData">The data of the grid with definitions.</param>
    /// <param name="constraint">The constraint.</param>
    private void MeasureStarsUFirst(ExtendedData extData, Size constraint)
    {
        if (HasStarCellsU)
        {
            ResolveStar(DefinitionsU, constraint.Width);
        }

        MeasureCellsGroup(extData.CellGroup3, false, false);
        if (!HasStarCellsV)
        {
            return;
        }

        ResolveStar(DefinitionsV, constraint.Height);
    }

    /// <summary>Measures group 3 and group 2 repeatedly until their sizes settle; the count breaks a loop that never settles.</summary>
    /// <param name="extData">The data of the grid with definitions.</param>
    /// <param name="constraint">The constraint.</param>
    private void MeasureCircularGroups(ExtendedData extData, Size constraint)
    {
        var hasDesiredSizeUChanged = false;
        var cnt = 0;

        // Cache the minimum widths of group 2 and the minimum heights of group 3.
        var group2MinSizes = CacheMinSizes(extData.CellGroup2, false);
        var group3MinSizes = CacheMinSizes(extData.CellGroup3, true);
        MeasureCellsGroup(extData.CellGroup2, false, true);
        do
        {
            if (hasDesiredSizeUChanged)
            {
                ApplyCachedMinSizes(group3MinSizes, true);
            }

            if (HasStarCellsU)
            {
                ResolveStar(DefinitionsU, constraint.Width);
            }

            MeasureCellsGroup(extData.CellGroup3, false, false);
            ApplyCachedMinSizes(group2MinSizes, false);
            if (HasStarCellsV)
            {
                ResolveStar(DefinitionsV, constraint.Height);
            }

            MeasureCellsGroup(extData.CellGroup2, cnt == LayoutLoopMaxCount, false, out hasDesiredSizeUChanged);
            if (hasDesiredSizeUChanged)
            {
                cnt++;
            }
        }
        while (hasDesiredSizeUChanged && cnt <= LayoutLoopMaxCount);
    }

    /// <summary>Validates the layout time size type information of definitions and sets their minimum and measure sizes.</summary>
    /// <param name="definitions">The definitions to update.</param>
    /// <param name="treatStarAsAuto">Whether star definitions are treated as auto.</param>
    private void ValidateDefinitionsLayout(DefinitionBase[] definitions, bool treatStarAsAuto)
    {
        for (var i = 0; i < definitions.Length; ++i)
        {
            var definition = definitions[i];
            definition.OnBeforeLayout(this);
            var (sizeType, userSize, userMinSize) = ClassifyLength(definition, treatStarAsAuto, definition.UserMinSize, definition.UserMaxSize);
            definition.SizeType = sizeType;
            definition.UpdateMinSize(userMinSize);
            definition.MeasureSize = Math.Max(userMinSize, Math.Min(userSize, definition.UserMaxSize));
        }
    }

    /// <summary>Remembers the raw minimum sizes of the definitions a cell group lies in.</summary>
    /// <param name="cellsHead">The head of the cell chain.</param>
    /// <param name="isRows">Whether to remember the rows.</param>
    /// <returns>The minimum sizes by definition index, with -1 for definitions that no cell of the group lies in.</returns>
    private double[] CacheMinSizes(int cellsHead, bool isRows)
    {
        var minSizes = new double[isRows ? DefinitionsV.Length : DefinitionsU.Length];
        for (var j = 0; j < minSizes.Length; j++)
        {
            minSizes[j] = -1;
        }

        var i = cellsHead;
        do
        {
            if (isRows)
            {
                minSizes[PrivateCells[i].RowIndex] = DefinitionsV[PrivateCells[i].RowIndex].RawMinSize;
            }
            else
            {
                minSizes[PrivateCells[i].ColumnIndex] = DefinitionsU[PrivateCells[i].ColumnIndex].RawMinSize;
            }

            i = PrivateCells[i].Next;
        }
        while (i < PrivateCells.Length);
        return minSizes;
    }

    /// <summary>Restores the minimum sizes that <see cref="CacheMinSizes"/> remembered.</summary>
    /// <param name="minSizes">The remembered sizes.</param>
    /// <param name="isRows">Whether the sizes belong to the rows.</param>
    private void ApplyCachedMinSizes(double[] minSizes, bool isRows)
    {
        for (var i = 0; i < minSizes.Length; i++)
        {
            if (!DefinitionBase.GreaterThanOrClose(minSizes[i], 0))
            {
                continue;
            }

            if (isRows)
            {
                DefinitionsV[i].SetMinSize(minSizes[i]);
            }
            else
            {
                DefinitionsU[i].SetMinSize(minSizes[i]);
            }
        }
    }

    /// <summary>Measures one group of cells.</summary>
    /// <param name="cellsHead">The head of the cell chain.</param>
    /// <param name="ignoreDesiredSizeU">Whether the desired width of the cells is not registered in the columns.</param>
    /// <param name="forceInfinityV">Whether the cells are measured to infinite height, and their desired height is not registered in the rows.</param>
    private void MeasureCellsGroup(int cellsHead, bool ignoreDesiredSizeU, bool forceInfinityV) =>
        MeasureCellsGroup(cellsHead, ignoreDesiredSizeU, forceInfinityV, out _);

    /// <summary>Measures one group of cells.</summary>
    /// <param name="cellsHead">The head of the cell chain.</param>
    /// <param name="ignoreDesiredSizeU">Whether the desired width of the cells is not registered in the columns.</param>
    /// <param name="forceInfinityV">Whether the cells are measured to infinite height, and their desired height is not registered in the rows.</param>
    /// <param name="hasDesiredSizeUChanged">Whether the desired width of a cell differs from before.</param>
    private void MeasureCellsGroup(int cellsHead, bool ignoreDesiredSizeU, bool forceInfinityV, out bool hasDesiredSizeUChanged)
    {
        hasDesiredSizeUChanged = false;
        if (cellsHead >= PrivateCells.Length)
        {
            return;
        }

        var children = InternalChildren;
        Hashtable spanStore = null;
        var i = cellsHead;
        do
        {
            var oldWidth = children[i].DesiredSize.Width;
            MeasureCell(i, forceInfinityV);
            hasDesiredSizeUChanged |= !DefinitionBase.AreClose(oldWidth, children[i].DesiredSize.Width);
            if (!ignoreDesiredSizeU)
            {
                RegisterDesiredSize(ref spanStore, i, children[i].DesiredSize.Width, true);
            }

            if (!forceInfinityV)
            {
                RegisterDesiredSize(ref spanStore, i, children[i].DesiredSize.Height, false);
            }

            i = PrivateCells[i].Next;
        }
        while (i < PrivateCells.Length);

        DistributeSpans(spanStore);
    }

    /// <summary>Registers the desired size of a cell with its definition, or with the span store when the cell spans definitions.</summary>
    /// <param name="spanStore">The span store, created on the first span.</param>
    /// <param name="cell">The index of the cell.</param>
    /// <param name="desired">The desired size of the cell in the direction.</param>
    /// <param name="u">Whether the direction is the column direction.</param>
    private void RegisterDesiredSize(ref Hashtable spanStore, int cell, double desired, bool u)
    {
        var cache = PrivateCells[cell];
        var span = u ? cache.ColumnSpan : cache.RowSpan;
        var start = u ? cache.ColumnIndex : cache.RowIndex;
        if (span != 1)
        {
            RegisterSpan(ref spanStore, start, span, u, desired);
            return;
        }

        var definition = (u ? DefinitionsU : DefinitionsV)[start];
        definition.UpdateMinSize(Math.Min(desired, definition.UserMaxSize));
    }

    /// <summary>Distributes the sizes the spanning cells of a group requested over their definitions.</summary>
    /// <param name="spanStore">The span store; null when the group had no spanning cell.</param>
    private void DistributeSpans(Hashtable spanStore)
    {
        if (spanStore is null)
        {
            return;
        }

        var tempDefinitions = TempDefinitions;
        foreach (DictionaryEntry e in spanStore)
        {
            var key = (SpanKey)e.Key;
            if (e.Value is double requestedSize)
            {
                EnsureMinSizeInDefinitionRange(key.U ? DefinitionsU : DefinitionsV, key.Start, key.Count, requestedSize, tempDefinitions);
            }
        }
    }

    /// <summary>Measures a single cell.</summary>
    /// <param name="cell">The index of the cell.</param>
    /// <param name="forceInfinityV">Whether the cell is measured to infinite height.</param>
    private void MeasureCell(int cell, bool forceInfinityV)
    {
        var cache = PrivateCells[cell];

        // A cell in at least one auto column and no star column is measured to content, so the width needs no calculation.
        var cellMeasureWidth = cache.IsAutoU && !cache.IsStarU
            ? double.PositiveInfinity
            : GetMeasureSizeForRange(DefinitionsU, cache.ColumnIndex, cache.ColumnSpan);
        var cellMeasureHeight = forceInfinityV || (cache.IsAutoV && !cache.IsStarV)
            ? double.PositiveInfinity
            : GetMeasureSizeForRange(DefinitionsV, cache.RowIndex, cache.RowSpan);

        InternalChildren[cell].Measure(new(cellMeasureWidth, cellMeasureHeight));
    }
}
