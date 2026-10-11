// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageConstructor.cs.
namespace System.Windows.Documents;

/// <summary>Finds the cells of tables in the ruling lines of a page: a cell is a rectangle that a horizontal line closes at the top and at the bottom and vertical lines at its sides.</summary>
internal sealed class FixedSomTableDetector
{
    /// <summary>The horizontal lines, sorted by their y value.</summary>
    private readonly List<FixedSomLineRanges> _horizontal;

    /// <summary>The vertical lines, sorted by their x value.</summary>
    private readonly List<FixedSomLineRanges> _vertical;

    /// <summary>The rows that were found.</summary>
    private readonly List<FixedSomTableRow> _rows = [];

    /// <summary>The row that received the last cell.</summary>
    private FixedSomTableRow? _currentRow;

    /// <summary>The index of the current vertical line.</summary>
    private int _v;

    /// <summary>The index of the horizontal line that closes the cell that is being found.</summary>
    private int _h2 = -1;

    /// <summary>The index of the segment of the line <see cref="_h2"/> that closes the cell.</summary>
    private int _segment2 = -1;

    /// <summary>The index of the closing horizontal line of the last cell.</summary>
    private int _lastCellBottom = -1;

    /// <summary>The index of the right vertical line of the last cell.</summary>
    private int _lastCellRight = -1;

    /// <summary>The index of the vertical line that opens the cell that is being found, or -1.</summary>
    private int _cellStart = -1;

    /// <summary>Initializes a new instance of the <see cref="FixedSomTableDetector"/> class.</summary>
    /// <param name="lines">The ruling lines of the page.</param>
    private FixedSomTableDetector(FixedSomLineCollection lines)
    {
        _horizontal = lines.HorizontalLines;
        _vertical = lines.VerticalLines;
    }

    /// <summary>Finds the rows of cells that the ruling lines of a page enclose.</summary>
    /// <param name="lines">The ruling lines.</param>
    /// <returns>The rows; empty when the page has fewer than two lines in each direction.</returns>
    internal static List<FixedSomTableRow> Detect(FixedSomLineCollection lines)
    {
        FixedSomTableDetector detector = new(lines);
        if (detector._horizontal.Count >= 2 && detector._vertical.Count >= 2)
        {
            detector.Run();
        }

        return detector._rows;
    }

    /// <summary>Goes through the horizontal lines and finds the cells that hang from them.</summary>
    private void Run()
    {
        for (var h = 0; h < _horizontal.Count; h++)
        {
            _v = 0;
            _h2 = -1;
            _segment2 = -1;
            _lastCellBottom = -1;
            _lastCellRight = -1;
            var dropLine = _horizontal[h].Line + FixedSomLineRanges.MinLineSeparation;
            for (var segment = 0; segment < _horizontal[h].Count; segment++)
            {
                ScanSegment(h, segment, dropLine);
            }
        }
    }

    /// <summary>Finds the cells below a segment of a horizontal line.</summary>
    /// <param name="h">The index of the horizontal line.</param>
    /// <param name="segment">The index of the segment.</param>
    /// <param name="dropLine">The y value just below the line.</param>
    private void ScanSegment(int h, int segment, double dropLine)
    {
        var start = _horizontal[h].Start[segment] - FixedSomLineRanges.MinLineSeparation;
        var end = _horizontal[h].End[segment] + FixedSomLineRanges.MinLineSeparation;
        _cellStart = -1;
        while (_v < _vertical.Count && _vertical[_v].Line < start)
        {
            _v++;
        }

        for (; _v < _vertical.Count && _vertical[_v].Line < end; _v++)
        {
            var verticalSegment = _vertical[_v].GetLineAt(dropLine);
            if (verticalSegment != -1)
            {
                ScanVertical(h, _vertical[_v].End[verticalSegment]);
            }
        }
    }

    /// <summary>Closes the cell that a vertical line ends and looks for the cell that it starts.</summary>
    /// <param name="h">The index of the horizontal line at the top of the cell.</param>
    /// <param name="bottom">The y value where the vertical line ends.</param>
    private void ScanVertical(int h, double bottom)
    {
        if (_cellStart != -1 && _horizontal[_h2].Line < bottom + FixedSomLineRanges.MinLineSeparation && _horizontal[_h2].End[_segment2] + FixedSomLineRanges.MinLineSeparation > _vertical[_v].Line)
        {
            AddCell(h);
        }

        _cellStart = -1;
        for (_h2 = h + 1; _h2 < _horizontal.Count && _horizontal[_h2].Line < bottom + FixedSomLineRanges.MinLineSeparation; _h2++)
        {
            _segment2 = _horizontal[_h2].GetLineAt(_vertical[_v].Line + FixedSomLineRanges.MinLineSeparation);
            if (_segment2 != -1)
            {
                _cellStart = _v;
                break;
            }
        }
    }

    /// <summary>Adds the cell that was found to the current row, or to a new row when it does not follow the last cell.</summary>
    /// <param name="h">The index of the horizontal line at the top of the cell.</param>
    private void AddCell(int h)
    {
        FixedSomTableCell cell = new(_vertical[_cellStart].Line, _horizontal[h].Line, _vertical[_v].Line, _horizontal[_h2].Line);
        if (_currentRow is null || _cellStart != _lastCellRight || _h2 != _lastCellBottom)
        {
            _currentRow = new();
            _rows.Add(_currentRow);
        }

        _currentRow.AddCell(cell);
        _lastCellRight = _v;
        _lastCellBottom = _h2;
    }
}
