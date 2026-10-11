// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TabPanel.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>
/// Distributes the headers of a tab strip over several rows so that the rows are as evenly filled as possible. It first flows the headers into
/// rows and then moves headers from a row to the next one while that lowers the largest amount of width that a row must add to its headers.
/// </summary>
internal sealed class TabHeaderDistribution
{
    /// <summary>Stores the widths of the headers; the gap of the row is added to them at the end.</summary>
    private readonly double[] _headerWidth;

    /// <summary>Stores the width of a row.</summary>
    private readonly double _rowWidthLimit;

    /// <summary>Stores the number of rows.</summary>
    private readonly int _numRows;

    /// <summary>Stores the current width of each row.</summary>
    private readonly double[] _rowWidth;

    /// <summary>Stores the number of headers of each row.</summary>
    private readonly int[] _rowHeaderCount;

    /// <summary>Stores the width that each row adds to each of its headers to fill the row.</summary>
    private readonly double[] _rowAverageGap;

    /// <summary>Stores the index of the last header of each row, for the current distribution.</summary>
    private readonly int[] _currentSolution;

    /// <summary>Stores the index of the last header of each row, for the best distribution.</summary>
    private readonly int[] _bestSolution;

    /// <summary>Stores the gap of each row, for the best distribution.</summary>
    private readonly double[] _bestSolutionRowAverageGap;

    /// <summary>Stores the largest gap of the best distribution.</summary>
    private double _bestSolutionMaxRowAverageGap;

    /// <summary>Initializes a new instance of the <see cref="TabHeaderDistribution"/> class.</summary>
    /// <param name="rowWidthLimit">The width of a row.</param>
    /// <param name="headerWidth">The widths of the headers, which the distribution widens.</param>
    /// <param name="numRows">The number of rows the headers flow into.</param>
    private TabHeaderDistribution(double rowWidthLimit, double[] headerWidth, int numRows)
    {
        _rowWidthLimit = rowWidthLimit;
        _headerWidth = headerWidth;
        _numRows = numRows;
        _currentSolution = new int[numRows - 1];
        _bestSolution = new int[numRows - 1];
        _rowHeaderCount = new int[numRows];
        _rowWidth = new double[numRows];
        _rowAverageGap = new double[numRows];
        _bestSolutionRowAverageGap = new double[numRows];
    }

    /// <summary>Finds the best places to break the headers into rows, and widens the headers so that each row is filled.</summary>
    /// <param name="rowWidthLimit">The width of a row.</param>
    /// <param name="headerWidth">The widths of the headers, which are widened.</param>
    /// <param name="numRows">The number of rows the headers flow into.</param>
    /// <returns>For each break between two rows, the index of the last header of the row above it.</returns>
    internal static int[] Calculate(double rowWidthLimit, double[] headerWidth, int numRows)
    {
        var distribution = new TabHeaderDistribution(rowWidthLimit, headerWidth, numRows);
        if (!distribution.FlowHeaders())
        {
            return [];
        }

        distribution.ImproveDistribution();
        distribution.WidenHeaders();
        return distribution._bestSolution;
    }

    /// <summary>Flows the headers into rows as they fit, and remembers that distribution as the best one.</summary>
    /// <returns>Whether there is more than one row.</returns>
    private bool FlowHeaders()
    {
        var currentRowIndex = 0;
        double currentRowWidth = 0;
        var numberOfHeadersInCurrentRow = 0;
        for (var index = 0; index < _headerWidth.Length; index++)
        {
            if (currentRowWidth + _headerWidth[index] > _rowWidthLimit && numberOfHeadersInCurrentRow > 0)
            {
                CompleteRow(currentRowIndex, currentRowWidth, numberOfHeadersInCurrentRow, true);
                _currentSolution[currentRowIndex] = index - 1;
                currentRowIndex++;
                currentRowWidth = _headerWidth[index];
                numberOfHeadersInCurrentRow = 1;
                continue;
            }

            currentRowWidth += _headerWidth[index];
            if (_headerWidth[index] != 0)
            {
                numberOfHeadersInCurrentRow++;
            }
        }

        if (currentRowIndex == 0)
        {
            return false;
        }

        CompleteRow(currentRowIndex, currentRowWidth, numberOfHeadersInCurrentRow, false);
        _currentSolution.CopyTo(_bestSolution, 0);
        _rowAverageGap.CopyTo(_bestSolutionRowAverageGap, 0);
        return true;
    }

    /// <summary>Stores the width, the header count and the gap of a row that is complete.</summary>
    /// <param name="rowIndex">The row.</param>
    /// <param name="width">The width the headers of the row take.</param>
    /// <param name="count">The number of headers in the row.</param>
    /// <param name="clamp">Whether the gap is at least zero; the last row of the original algorithm does not clamp it.</param>
    private void CompleteRow(int rowIndex, double width, int count, bool clamp)
    {
        _rowWidth[rowIndex] = width;
        _rowHeaderCount[rowIndex] = count;
        var gap = (_rowWidthLimit - width) / count;
        gap = clamp ? Math.Max(0D, gap) : gap;
        _rowAverageGap[rowIndex] = gap;
        _bestSolutionMaxRowAverageGap = Math.Max(_bestSolutionMaxRowAverageGap, gap);
    }

    /// <summary>Moves the last header of a row to the row below while that makes the rows more even.</summary>
    private void ImproveDistribution()
    {
        while (true)
        {
            var worstRowIndex = FindWorstRow(out _);
            if (worstRowIndex == 0 || !TryMoveHeaderDown(worstRowIndex))
            {
                break;
            }

            var maxGap = FindWorstRowGap();
            if (maxGap < _bestSolutionMaxRowAverageGap)
            {
                _bestSolutionMaxRowAverageGap = maxGap;
                _currentSolution.CopyTo(_bestSolution, 0);
                _rowAverageGap.CopyTo(_bestSolutionRowAverageGap, 0);
            }
        }
    }

    /// <summary>Finds the row with the largest gap.</summary>
    /// <param name="gap">The gap of that row.</param>
    /// <returns>The row; the first one when no row has a gap.</returns>
    private int FindWorstRow(out double gap)
    {
        var worstRowIndex = 0;
        gap = 0;
        for (var index = 0; index < _numRows; index++)
        {
            if (gap < _rowAverageGap[index])
            {
                gap = _rowAverageGap[index];
                worstRowIndex = index;
            }
        }

        return worstRowIndex;
    }

    /// <summary>Gets the largest gap of any row.</summary>
    /// <returns>The gap.</returns>
    private double FindWorstRowGap()
    {
        _ = FindWorstRow(out var gap);
        return gap;
    }

    /// <summary>Moves the last header of the row above a row into that row.</summary>
    /// <param name="moveToRow">The row that takes the header.</param>
    /// <returns>Whether the header fits into the row.</returns>
    private bool TryMoveHeaderDown(int moveToRow)
    {
        var moveFromRow = moveToRow - 1;
        var movedHeaderWidth = _headerWidth[_currentSolution[moveFromRow]];
        _rowWidth[moveToRow] += movedHeaderWidth;
        if (_rowWidth[moveToRow] > _rowWidthLimit)
        {
            return false;
        }

        _currentSolution[moveFromRow]--;
        _rowHeaderCount[moveToRow]++;
        _rowWidth[moveFromRow] -= movedHeaderWidth;
        _rowHeaderCount[moveFromRow]--;
        _rowAverageGap[moveFromRow] = (_rowWidthLimit - _rowWidth[moveFromRow]) / _rowHeaderCount[moveFromRow];
        _rowAverageGap[moveToRow] = (_rowWidthLimit - _rowWidth[moveToRow]) / _rowHeaderCount[moveToRow];
        return true;
    }

    /// <summary>Widens each header by the gap of its row in the best distribution, so that the headers fill the row.</summary>
    private void WidenHeaders()
    {
        var currentRowIndex = 0;
        var numSeparators = _numRows - 1;
        for (var index = 0; index < _headerWidth.Length; index++)
        {
            _headerWidth[index] += _bestSolutionRowAverageGap[currentRowIndex];
            if (currentRowIndex < numSeparators && _bestSolution[currentRowIndex] == index)
            {
                currentRowIndex++;
            }
        }
    }
}
