// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
#nullable disable annotations
namespace System.Windows.Controls;

/// <content>The arrange pass: the final sizes of the definitions, layout rounding and the cell rectangles.</content>
public partial class Grid
{
    /// <summary>Arranges every child in the rectangle of its cell.</summary>
    /// <param name="finalSize">The final extent.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        ArrangeOverrideInProgress = true;
        try
        {
            if (_data is null)
            {
                ArrangeWithoutDefinitions(finalSize);
            }
            else
            {
                SetFinalSize(DefinitionsU, finalSize.Width, true);
                SetFinalSize(DefinitionsV, finalSize.Height, false);
                ArrangeCells();
            }
        }
        finally
        {
            SetValid();
            ArrangeOverrideInProgress = false;
        }

        return finalSize;
    }

    /// <summary>Takes one pixel from the definitions with the largest rounding error until the sizes add up to the final size.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="definitionIndices">The indices of the definitions, sorted by rounding error.</param>
    /// <param name="adjustedSize">The sum of the rounded sizes.</param>
    /// <param name="finalSize">The final size.</param>
    /// <param name="dpiIncrement">The size of one pixel.</param>
    private static void ShrinkRoundedSizes(DefinitionBase[] definitions, int[] definitionIndices, double adjustedSize, double finalSize, double dpiIncrement)
    {
        for (var i = definitions.Length - 1; i >= 0 && adjustedSize > finalSize && !AreCloseToEpsilon(adjustedSize, finalSize); i--)
        {
            var definition = definitions[definitionIndices[i]];
            var final = Math.Max(definition.SizeCache - dpiIncrement, definition.MinSizeForArrange);
            if (final < definition.SizeCache)
            {
                adjustedSize -= dpiIncrement;
            }

            definition.SizeCache = final;
        }
    }

    /// <summary>Gives one pixel to the definitions with the smallest rounding error until the sizes add up to the final size.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="definitionIndices">The indices of the definitions, sorted by rounding error.</param>
    /// <param name="adjustedSize">The sum of the rounded sizes.</param>
    /// <param name="finalSize">The final size.</param>
    /// <param name="dpiIncrement">The size of one pixel.</param>
    private static void GrowRoundedSizes(DefinitionBase[] definitions, int[] definitionIndices, double adjustedSize, double finalSize, double dpiIncrement)
    {
        for (var i = 0; i < definitions.Length && adjustedSize < finalSize && !AreCloseToEpsilon(adjustedSize, finalSize); i++)
        {
            var definition = definitions[definitionIndices[i]];
            var final = Math.Max(definition.SizeCache + dpiIncrement, definition.MinSizeForArrange);
            if (final > definition.SizeCache)
            {
                adjustedSize += dpiIncrement;
            }

            definition.SizeCache = final;
        }
    }

    /// <summary>Calculates the final size of a range of definitions.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="start">The first definition of the range.</param>
    /// <param name="count">The number of definitions in the range.</param>
    /// <returns>The final size.</returns>
    private static double GetFinalSizeForRange(DefinitionBase[] definitions, int start, int count)
    {
        var size = 0D;
        for (var i = start + count - 1; i >= start; i--)
        {
            size += definitions[i].SizeCache;
        }

        return size;
    }

    /// <summary>Calculates the value that produces layout rounding on screen at high DPI.</summary>
    /// <param name="value">The value to round.</param>
    /// <param name="dpiScale">The ratio of the DPI of the screen to the layout DPI.</param>
    /// <returns>The rounded value, or the value itself when rounding produces one that layout cannot use.</returns>
    private static double RoundLayoutValue(double value, double dpiScale)
    {
        if (DefinitionBase.AreClose(dpiScale, 1.0))
        {
            return Math.Round(value);
        }

        var newValue = Math.Round(value * dpiScale) / dpiScale;
        return double.IsNaN(newValue) || double.IsInfinity(newValue) || DefinitionBase.AreClose(newValue, double.MaxValue) ? value : newValue;
    }

    /// <summary>Arranges every child with the final size, as a grid that never touched its definitions does.</summary>
    /// <param name="finalSize">The final extent.</param>
    private void ArrangeWithoutDefinitions(Size finalSize)
    {
        var children = InternalChildren;
        for (int i = 0, count = children.Count; i < count; ++i)
        {
            children[i].Arrange(new(finalSize));
        }
    }

    /// <summary>Arranges every child in the rectangle that its cached cell spans.</summary>
    private void ArrangeCells()
    {
        var children = InternalChildren;
        for (var currentCell = 0; currentCell < PrivateCells.Length; ++currentCell)
        {
            var cell = PrivateCells[currentCell];
            var cellRect = new Rect(
                cell.ColumnIndex == 0 ? 0.0 : DefinitionsU[cell.ColumnIndex].FinalOffset,
                cell.RowIndex == 0 ? 0.0 : DefinitionsV[cell.RowIndex].FinalOffset,
                GetFinalSizeForRange(DefinitionsU, cell.ColumnIndex, cell.ColumnSpan),
                GetFinalSizeForRange(DefinitionsV, cell.RowIndex, cell.RowSpan));
            children[currentCell].Arrange(cellRect);
        }
    }

    /// <summary>Calculates and sets the final size and the offset of all definitions of an array.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="finalSize">The final size to lay out to.</param>
    /// <param name="columns">Whether the definitions are columns, otherwise rows.</param>
    private void SetFinalSize(DefinitionBase[] definitions, double finalSize, bool columns)
    {
        ResolveStars(definitions, finalSize, true);

        // Layout rounding is applied after the unrounded sizes are fully allocated, so as not to break the assumptions of the star phases.
        if (UseLayoutRounding)
        {
            ApplyLayoutRounding(definitions, finalSize, columns);
        }

        // Compute the final offsets.
        definitions[0].FinalOffset = 0.0;
        for (var i = 0; i < definitions.Length; ++i)
        {
            definitions[(i + 1) % definitions.Length].FinalOffset = definitions[i].FinalOffset + definitions[i].SizeCache;
        }
    }

    /// <summary>Rounds the sizes of the definitions and hands the rounding error out so that they still add up to the final size.</summary>
    /// <param name="definitions">The definitions.</param>
    /// <param name="finalSize">The final size.</param>
    /// <param name="columns">Whether the definitions are columns, otherwise rows.</param>
    private void ApplyLayoutRounding(DefinitionBase[] definitions, double finalSize, bool columns)
    {
        var dpiScale = VisualTreeHelper.GetDpi(this);
        var dpi = columns ? dpiScale.DpiScaleX : dpiScale.DpiScaleY;
        var roundingErrors = RoundingErrors;
        var roundedTakenSize = 0.0;

        // Round each of the allocated sizes, keeping track of the deltas.
        for (var i = 0; i < definitions.Length; ++i)
        {
            var definition = definitions[i];
            var roundedSize = RoundLayoutValue(definition.SizeCache, dpi);
            roundingErrors[i] = roundedSize - definition.SizeCache;
            definition.SizeCache = roundedSize;
            roundedTakenSize += roundedSize;
        }

        // The total allocation can differ from the final size due to rounding: tweak the allocations, the definitions whose rounding
        // error is the largest first.
        if (AreCloseToEpsilon(roundedTakenSize, finalSize))
        {
            return;
        }

        var definitionIndices = DefinitionIndices;
        for (var i = 0; i < definitions.Length; ++i)
        {
            definitionIndices[i] = i;
        }

        Array.Sort(definitionIndices, 0, definitions.Length, new RoundingErrorIndexComparer(roundingErrors));
        var dpiIncrement = 1.0 / dpi;
        if (roundedTakenSize > finalSize)
        {
            ShrinkRoundedSizes(definitions, definitionIndices, roundedTakenSize, finalSize, dpiIncrement);
        }
        else if (roundedTakenSize < finalSize)
        {
            GrowRoundedSizes(definitions, definitionIndices, roundedTakenSize, finalSize, dpiIncrement);
        }
    }

    /// <summary>Compares the indices of definitions by their rounding error.</summary>
    /// <param name="errors">The rounding errors by index.</param>
    private sealed class RoundingErrorIndexComparer(double[] errors) : IComparer<int>
    {
        /// <inheritdoc/>
        public int Compare(int x, int y) => errors[x].CompareTo(errors[y]);
    }
}
