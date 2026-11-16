// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Provides grid behavior.</summary>
public partial class Grid : Panel
{
    /// <summary>The tolerance of the fuzzy comparisons used while distributing sizes.</summary>
    private const double Epsilon = 1e-5;

    /// <summary>The number of lists the scratch arrays of the layout hold: the minimum list and the maximum list.</summary>
    private const int ScratchListCount = 2;

    /// <summary>The number of repetitions after which the measure loop of cyclic cell groups ends.</summary>
    private const int LayoutLoopMaxCount = 5;

    /// <summary>The extended data created when the grid first needs definitions.</summary>
    private ExtendedData _data;

    /// <summary>The flags of the validity of the caches and of the layout state.</summary>
    private Flags _flags;

    /// <summary>The scratch indices of the layout rounding.</summary>
    private int[] _definitionIndices;

    /// <summary>The rounding errors of the layout rounding.</summary>
    private double[] _roundingErrors;

    /// <summary>The kinds of the length of a definition while the layout runs.</summary>
    [System.Flags]
    internal enum LayoutTimeSizeType
    {
        /// <summary>No length kind.</summary>
        None = 0x00,

        /// <summary>A fixed length.</summary>
        Pixel = 0x01,

        /// <summary>A length that fits the content.</summary>
        Auto = 0x02,

        /// <summary>A length that is a share of the remaining space.</summary>
        Star = 0x04,
    }

    /// <summary>The flags of the validity of the caches and of the layout state.</summary>
    [System.Flags]
    private enum Flags
    {
        /// <summary>No flag.</summary>
        None = 0x00000000,

        /// <summary>The column definition array is valid.</summary>
        ValidDefinitionsUStructure = 0x00000001,

        /// <summary>The row definition array is valid.</summary>
        ValidDefinitionsVStructure = 0x00000002,

        /// <summary>The cell cache is valid.</summary>
        ValidCellsStructure = 0x00000004,

        /// <summary>The grid has been measured, so changes need to invalidate it.</summary>
        ListenToNotifications = 0x00001000,

        /// <summary>The last measure was to content in the column direction.</summary>
        SizeToContentU = 0x00002000,

        /// <summary>The last measure was to content in the row direction.</summary>
        SizeToContentV = 0x00004000,

        /// <summary>At least one cell belongs to a star column.</summary>
        HasStarCellsU = 0x00008000,

        /// <summary>At least one cell belongs to a star row.</summary>
        HasStarCellsV = 0x00010000,

        /// <summary>At least one cell of group 3 belongs to an auto row.</summary>
        HasGroup3CellsInAutoRows = 0x00020000,

        /// <summary>The grid is inside its measure override.</summary>
        MeasureOverrideInProgress = 0x00040000,

        /// <summary>The grid is inside its arrange override.</summary>
        ArrangeOverrideInProgress = 0x00080000,
    }

    /// <summary>Gets whether definition collection writes are restricted by active layout.</summary>
    internal bool DefinitionCollectionsReadOnly => MeasureOverrideInProgress || ArrangeOverrideInProgress;

    /// <summary>Gets or sets whether the column definition array has to be rebuilt.</summary>
    internal bool ColumnDefinitionCollectionDirty
    {
        get => !CheckFlagsAnd(Flags.ValidDefinitionsUStructure);
        set => SetFlags(!value, Flags.ValidDefinitionsUStructure);
    }

    /// <summary>Gets or sets whether the row definition array has to be rebuilt.</summary>
    internal bool RowDefinitionCollectionDirty
    {
        get => !CheckFlagsAnd(Flags.ValidDefinitionsVStructure);
        set => SetFlags(!value, Flags.ValidDefinitionsVStructure);
    }

    /// <summary>Gets or sets whether the grid is inside its measure override.</summary>
    private bool MeasureOverrideInProgress
    {
        get => CheckFlagsAnd(Flags.MeasureOverrideInProgress);
        set => SetFlags(value, Flags.MeasureOverrideInProgress);
    }

    /// <summary>Gets or sets whether the grid is inside its arrange override.</summary>
    private bool ArrangeOverrideInProgress
    {
        get => CheckFlagsAnd(Flags.ArrangeOverrideInProgress);
        set => SetFlags(value, Flags.ArrangeOverrideInProgress);
    }

    /// <summary>Gets or sets whether the cell cache has to be rebuilt.</summary>
    private bool CellsStructureDirty
    {
        get => !CheckFlagsAnd(Flags.ValidCellsStructure);
        set => SetFlags(!value, Flags.ValidCellsStructure);
    }

    /// <summary>Gets or sets whether changes of the grid invalidate it.</summary>
    private bool ListenToNotifications
    {
        get => CheckFlagsAnd(Flags.ListenToNotifications);
        set => SetFlags(value, Flags.ListenToNotifications);
    }

    /// <summary>Gets or sets whether the last measure was to content in the column direction.</summary>
    private bool SizeToContentU
    {
        get => CheckFlagsAnd(Flags.SizeToContentU);
        set => SetFlags(value, Flags.SizeToContentU);
    }

    /// <summary>Gets or sets whether the last measure was to content in the row direction.</summary>
    private bool SizeToContentV
    {
        get => CheckFlagsAnd(Flags.SizeToContentV);
        set => SetFlags(value, Flags.SizeToContentV);
    }

    /// <summary>Gets or sets whether at least one cell belongs to a star column.</summary>
    private bool HasStarCellsU
    {
        get => CheckFlagsAnd(Flags.HasStarCellsU);
        set => SetFlags(value, Flags.HasStarCellsU);
    }

    /// <summary>Gets or sets whether at least one cell belongs to a star row.</summary>
    private bool HasStarCellsV
    {
        get => CheckFlagsAnd(Flags.HasStarCellsV);
        set => SetFlags(value, Flags.HasStarCellsV);
    }

    /// <summary>Gets or sets whether at least one cell of group 3 belongs to an auto row.</summary>
    private bool HasGroup3CellsInAutoRows
    {
        get => CheckFlagsAnd(Flags.HasGroup3CellsInAutoRows);
        set => SetFlags(value, Flags.HasGroup3CellsInAutoRows);
    }

    /// <summary>Gets the column definitions of the layout, which are a single column when none are defined.</summary>
    private DefinitionBase[] DefinitionsU => _data.DefinitionsU;

    /// <summary>Gets the row definitions of the layout, which are a single row when none are defined.</summary>
    private DefinitionBase[] DefinitionsV => _data.DefinitionsV;

    /// <summary>Gets the cached cell positions, one per child.</summary>
    private CellCache[] PrivateCells => _data.CellCachesCollection;

    /// <summary>Gets the scratch array of the layout, which holds two lists of the longest definition array.</summary>
    private DefinitionBase[] TempDefinitions
    {
        get
        {
            var extData = _data;
            var requiredLength = Math.Max(DefinitionsU.Length, DefinitionsV.Length) * ScratchListCount;
            if (extData.TempDefinitions is not null && extData.TempDefinitions.Length >= requiredLength)
            {
                return extData.TempDefinitions;
            }

            extData.TempDefinitions = SharedTempDefinitions(requiredLength);
            return extData.TempDefinitions;
        }
    }

    /// <summary>Gets the scratch indices of the layout rounding.</summary>
    private int[] DefinitionIndices
    {
        get
        {
            var requiredLength = Math.Max(Math.Max(DefinitionsU.Length, DefinitionsV.Length), 1) * ScratchListCount;
            if (_definitionIndices is null || _definitionIndices.Length < requiredLength)
            {
                _definitionIndices = new int[requiredLength];
            }

            return _definitionIndices;
        }
    }

    /// <summary>Gets the rounding errors of the layout rounding.</summary>
    private double[] RoundingErrors
    {
        get
        {
            var requiredLength = Math.Max(DefinitionsU.Length, DefinitionsV.Length);
            if (_roundingErrors is null || _roundingErrors.Length < requiredLength)
            {
                _roundingErrors = new double[Math.Max(requiredLength, 1)];
            }

            return _roundingErrors;
        }
    }

    /// <summary>Invalidates the grid caches and makes the grid dirty for measure.</summary>
    internal void Invalidate()
    {
        CellsStructureDirty = true;
        InvalidateMeasure();
    }

    /// <summary>Gets the final width of a column, which the definition reports as its actual width.</summary>
    /// <param name="columnIndex">The index of the column.</param>
    /// <returns>The width, or zero while the definitions have changed since the last measure.</returns>
    internal double GetFinalColumnDefinitionWidth(int columnIndex)
    {
        return _data is null || ColumnDefinitionCollectionDirty ? 0.0 : GetFinalDefinitionSize(DefinitionsU, columnIndex);
    }

    /// <summary>Gets the final height of a row, which the definition reports as its actual height.</summary>
    /// <param name="rowIndex">The index of the row.</param>
    /// <returns>The height, or zero while the definitions have changed since the last measure.</returns>
    internal double GetFinalRowDefinitionHeight(int rowIndex)
    {
        return _data is null || RowDefinitionCollectionDirty ? 0.0 : GetFinalDefinitionSize(DefinitionsV, rowIndex);
    }

    /// <summary>Makes the cell cache dirty when the children change.</summary>
    /// <param name="visualAdded">The added child.</param>
    /// <param name="visualRemoved">The removed child.</param>
    protected internal override void OnVisualChildrenChanged(DependencyObject visualAdded, DependencyObject visualRemoved)
    {
        // The grid lines renderer is not a cell, so attaching it leaves the cell cache valid.
        CellsStructureDirty |= visualAdded is not GridLinesRenderer && visualRemoved is not GridLinesRenderer;
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);
    }

    /// <summary>Gets the difference between the offsets that follow from the final size of a definition.</summary>
    /// <param name="definitions">The definitions of the axis.</param>
    /// <param name="index">The index of the definition.</param>
    /// <returns>The final size.</returns>
    private static double GetFinalDefinitionSize(DefinitionBase[] definitions, int index)
    {
        var value = definitions[(index + 1) % definitions.Length].FinalOffset;
        if (index != 0)
        {
            value -= definitions[index].FinalOffset;
        }

        return value;
    }

    /// <summary>Compares two sizes with the tolerance the layout distributes sizes with.</summary>
    /// <param name="value1">The first size.</param>
    /// <param name="value2">The second size.</param>
    /// <returns>Whether the sizes differ by less than the tolerance.</returns>
    private static bool AreCloseToEpsilon(double value1, double value2) => Math.Abs(value1 - value2) < Epsilon;

    /// <summary>Gets whether a size is zero within the tolerance the layout distributes sizes with.</summary>
    /// <param name="value">The size.</param>
    /// <returns>Whether the size is zero.</returns>
    private static bool IsZero(double value) => Math.Abs(value) < Epsilon;

    /// <summary>Sets or clears flags.</summary>
    /// <param name="value">Whether to set the flags.</param>
    /// <param name="flags">The flags.</param>
    private void SetFlags(bool value, Flags flags) => _flags = value ? _flags | flags : _flags & ~flags;

    /// <summary>Gets whether all the flags are set.</summary>
    /// <param name="flags">The flags.</param>
    /// <returns>Whether every flag is set.</returns>
    private bool CheckFlagsAnd(Flags flags) => (_flags & flags) == flags;
}
