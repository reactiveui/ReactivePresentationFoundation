// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>Converts parsed RTF destinations into a flow document.</summary>
    private sealed partial class Reader
    {
        /// <summary>The border side index that is ignored (row borders).</summary>
        private const int IgnoredBorderSide = -1;

        /// <summary>The number of cell border sides.</summary>
        private const int BorderSideCount = 4;

        /// <summary>The side index of the left border.</summary>
        private const int LeftSide = 0;

        /// <summary>The side index of the top border.</summary>
        private const int TopSide = 1;

        /// <summary>The side index of the right border.</summary>
        private const int RightSide = 2;

        /// <summary>The side index of the bottom border.</summary>
        private const int BottomSide = 3;

        /// <summary>The deepest nesting level that is read.</summary>
        private const int MaximumTableDepth = 16;

        /// <summary>The nesting level of the first nested table.</summary>
        private const int FirstNestedLevel = 2;

        /// <summary>The merge flag of the first cell of a merged range.</summary>
        private const int MergeFirst = 1;

        /// <summary>The merge flag of a cell merged into the previous one.</summary>
        private const int MergeContinue = 2;

        /// <summary>The border width, in twips, of a border style without an explicit width.</summary>
        private const int DefaultBorderWidth = 15;

        /// <summary>The width, in twips, of a cell that has no <c>\cellx</c> boundary.</summary>
        private const int DefaultCellWidthTwips = 1_440;

        /// <summary>The table levels in progress; index zero is the outermost table.</summary>
        private readonly List<TableLevel> _tables = [];

        /// <summary>The row definitions that were read for each table nesting level.</summary>
        private readonly Dictionary<int, RowDef> _rowDefs = [];

        /// <summary>Identifies the control words that define table rows and cells.</summary>
        /// <param name="name">The control word.</param>
        /// <returns>Whether the control word starts with a row, cell or border prefix.</returns>
        private static bool IsRowOrCellControl(string name) => name.StartsWith("tr", StringComparison.Ordinal) || name.StartsWith("cell", StringComparison.Ordinal)
            || name.StartsWith("cl", StringComparison.Ordinal) || name.StartsWith("brdr", StringComparison.Ordinal);

        /// <summary>Applies the width, color and style controls of the selected cell border.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="definition">The row definition.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyBorderStyle(Control control, RowDef definition)
        {
            if (definition.Side < 0 || !control.Name.StartsWith("brdr", StringComparison.Ordinal))
            {
                return false;
            }

            var cell = definition.Current;
            var side = definition.Side;
            if (control.Name == "brdrnone")
            {
                cell.Width[side] = 0;
                cell.HasBorder[side] = false;
            }
            else if (control.Name == "brdrw")
            {
                cell.Width[side] = Math.Max(control.Value ?? 0, 0);
            }
            else if (control.Name == "brdrcf")
            {
                cell.Color[side] = control.Value ?? 0;
            }
            else
            {
                cell.HasBorder[side] = true;
            }

            return true;
        }

        /// <summary>Folds a cell into the cell above or to the left when its merge flags say so.</summary>
        /// <param name="level">The table level.</param>
        /// <param name="cellDef">The cell definition.</param>
        /// <param name="merge">The merge state of the row.</param>
        /// <returns>Whether the cell was merged and must not be added.</returns>
        private static bool TryMergeCell(TableLevel level, CellDef cellDef, MergeState merge)
        {
            var right = cellDef.Right;
            if (cellDef.HorizontalMerge == MergeContinue)
            {
                if (merge.Head is { } head)
                {
                    head.Right = right;
                    merge.Left = right;
                    return true;
                }

                if (merge.Skipping)
                {
                    merge.Left = right;
                    return true;
                }
            }
            else
            {
                merge.Skipping = false;
            }

            if (cellDef.VerticalMerge != MergeContinue || !level.VerticalStarts.TryGetValue(merge.Left, out var start))
            {
                return false;
            }

            start.RowSpan++;
            merge.Head = null;
            merge.Skipping = cellDef.HorizontalMerge == MergeFirst;
            merge.Left = right;
            return true;
        }

        /// <summary>Sizes the columns of a table to the cell edges that its rows define.</summary>
        /// <param name="level">The table level.</param>
        /// <param name="added">The cells of the row that was added last.</param>
        private static void ApplyColumns(TableLevel level, List<PlacedCell> added)
        {
            var edges = new List<int>(level.Edges);
            var changed = edges.Count != level.AppliedEdges;
            if (changed)
            {
                level.AppliedEdges = edges.Count;
                while (level.Table.Columns.Count < edges.Count - 1)
                {
                    level.Table.Columns.Add(new());
                }

                for (var index = 0; index < edges.Count - 1; index++)
                {
                    level.Table.Columns[index].Width = new((edges[index + 1] - edges[index]) / TwipsPerDip);
                }
            }

            foreach (var cell in changed ? level.Placed : added)
            {
                var span = edges.BinarySearch(cell.Right) - edges.BinarySearch(cell.Left);
                if (span > 1)
                {
                    cell.Cell.ColumnSpan = span;
                }
            }
        }

        /// <summary>Maps a cell border control word to its side index.</summary>
        /// <param name="name">The control word.</param>
        /// <returns>The side index, or null when the control word is not a cell border selector.</returns>
        private static int? BorderSideOf(string name) => name switch
        {
            "clbrdrl" => LeftSide,
            "clbrdrt" => TopSide,
            "clbrdrr" => RightSide,
            "clbrdrb" => BottomSide,
            _ => null,
        };

        /// <summary>Selects the cell border the following style controls apply to.</summary>
        /// <param name="definition">The row definition.</param>
        /// <param name="side">The border side.</param>
        /// <returns>Always true.</returns>
        private static bool SelectBorder(RowDef definition, int side)
        {
            definition.Side = side;
            return true;
        }

        /// <summary>Creates the definition of a cell that has no <c>\cellx</c> boundary.</summary>
        /// <param name="definition">The row definition.</param>
        /// <param name="index">The cell index.</param>
        /// <param name="left">The left edge of the cell in twips.</param>
        /// <returns>A definition one default width wide.</returns>
        private static CellDef DefaultCellDef(RowDef definition, int index, int left)
        {
            var previous = index > 0 && index - 1 < definition.Cells.Count ? definition.Cells[index - 1].Right : left;
            return new CellDef { Right = Math.Max(previous, left) + DefaultCellWidthTwips };
        }

        /// <summary>Applies table, cell and list control words.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyStructure(Control control, State state)
        {
            if (ApplyTableStructure(control, state))
            {
                return true;
            }

            return IsRowOrCellControl(control.Name)
                ? ApplyRowDefinition(control, state) || ApplyCellDefinition(control, state)
                : ApplyListControl(control, state);
        }

        /// <summary>Applies the controls that nest, close and open table cells and rows.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyTableStructure(Control control, State state)
        {
            if (control.Name == "intbl")
            {
                state.Itap = Math.Max(state.Itap, 1);
                return true;
            }

            if (control.Name == "itap")
            {
                state.Itap = Math.Clamp(control.Value ?? 0, 0, MaximumTableDepth);
                return true;
            }

            if (control.Name == "cell")
            {
                CloseCell(1);
                return true;
            }

            if (control.Name == "nestcell")
            {
                CloseCell(Math.Max(state.Itap, FirstNestedLevel));
                return true;
            }

            if (control.Name == "row")
            {
                CloseRow(1);
                return true;
            }

            if (control.Name != "nestrow")
            {
                return false;
            }

            CloseRow(Math.Max(state.Itap, FirstNestedLevel));
            return true;
        }

        /// <summary>Applies the controls that define a table row.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyRowDefinition(Control control, State state)
        {
            var definition = RowDefinitionFor(state);
            if (control.Name == "trowd")
            {
                _rowDefs[definition.Level] = new(definition.Level);
                return true;
            }

            if (control.Name == "trgaph")
            {
                definition.Gap = control.Value ?? 0;
                return true;
            }

            if (control.Name == "trleft")
            {
                definition.Left = control.Value ?? 0;
                return true;
            }

            if (control.Name == "cellx")
            {
                definition.Current.Right = control.Value ?? 0;
                definition.Cells.Add(definition.Current);
                definition.Current = new();
                definition.Side = IgnoredBorderSide;
                return true;
            }

            return control.Name.StartsWith("trbrdr", StringComparison.Ordinal) && SelectBorder(definition, IgnoredBorderSide);
        }

        /// <summary>Applies the controls that define one cell of a table row.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private bool ApplyCellDefinition(Control control, State state)
        {
            var definition = RowDefinitionFor(state);
            var cell = definition.Current;
            if (BorderSideOf(control.Name) is { } side)
            {
                return SelectBorder(definition, side);
            }

            if (control.Name == "clcbpat")
            {
                cell.Shading = control.Value ?? 0;
                return true;
            }

            if (control.Name == "clmgf")
            {
                cell.HorizontalMerge = MergeFirst;
                return true;
            }

            if (control.Name == "clmrg")
            {
                cell.HorizontalMerge = MergeContinue;
                return true;
            }

            if (control.Name == "clvmgf")
            {
                cell.VerticalMerge = MergeFirst;
                return true;
            }

            if (control.Name == "clvmrg")
            {
                cell.VerticalMerge = MergeContinue;
                return true;
            }

            return ApplyBorderStyle(control, definition);
        }

        /// <summary>Gets the row definition that controls in the current state belong to.</summary>
        /// <param name="state">The current group formatting.</param>
        /// <returns>The row definition.</returns>
        private RowDef RowDefinitionFor(State state)
        {
            var level = state.InNestedProperties ? Math.Max(state.Itap, FirstNestedLevel) : 1;
            if (_rowDefs.TryGetValue(level, out var existing))
            {
                return existing;
            }

            var created = new RowDef(level);
            _rowDefs[level] = created;
            return created;
        }

        /// <summary>Reads the properties of a nested row, which follow the nested cells.</summary>
        /// <param name="group">The nested table properties destination.</param>
        /// <param name="state">The inherited formatting.</param>
        private void ReadNestedTableProperties(Group group, State state)
        {
            var scoped = state.Copy();
            scoped.InNestedProperties = true;
            scoped.Itap = Math.Max(scoped.Itap, FirstNestedLevel);
            foreach (var item in group.Items)
            {
                if (item is Control control)
                {
                    _ = ApplyStructure(control, scoped);
                }
            }
        }

        /// <summary>Places a new paragraph in the cell, list item or document that the formatting selects.</summary>
        /// <param name="paragraph">The new paragraph.</param>
        /// <param name="state">The current group formatting.</param>
        private void PlaceParagraph(Paragraph paragraph, State state)
        {
            var blocks = ResolveBlocks(state.Itap);
            if (TryPlaceInList(blocks, paragraph, state))
            {
                return;
            }

            _lists.Clear();
            blocks.Add(paragraph);
        }

        /// <summary>Finds the block collection that receives content at a table nesting level.</summary>
        /// <param name="itap">The nesting level; zero is outside every table.</param>
        /// <returns>The block collection.</returns>
        private BlockCollection ResolveBlocks(int itap)
        {
            if (itap <= 0)
            {
                FlushTables(0);
                return _root;
            }

            FlushTables(itap);
            while (_tables.Count < itap)
            {
                _lists.Clear();
                var parent = _tables.Count == 0 ? _root : _tables[^1].Cell.Blocks;
                var level = new TableLevel(_tables.Count + 1);
                level.CellStart = _length;
                parent.Add(level.Table);
                _tables.Add(level);
            }

            return _tables[itap - 1].Cell.Blocks;
        }

        /// <summary>Closes the table levels deeper than a nesting level.</summary>
        /// <param name="keep">The number of levels to keep.</param>
        private void FlushTables(int keep)
        {
            while (_tables.Count > keep)
            {
                var last = _tables.Count - 1;
                var level = _tables[last];
                if (level.Cell.Blocks.Count > 0)
                {
                    level.Pending.Add(level.Cell);
                    level.CellLengths.Add(_length - level.CellStart);
                    level.CellStart = _length;
                    level.Cell = new();
                }

                CommitRow(level);
                _tables.RemoveAt(last);
            }
        }

        /// <summary>Ends the cell in progress at a nesting level.</summary>
        /// <param name="level">The nesting level starting at one.</param>
        private void CloseCell(int level)
        {
            _ = ResolveBlocks(level);
            var current = _tables[level - 1];
            if (_paragraph is not null)
            {
                _length += ParagraphBreakLength;
                _paragraph = null;
            }
            else if (current.Cell.Blocks.Count == 0)
            {
                current.Cell.Blocks.Add(new Paragraph());
                _length += ParagraphBreakLength;
            }

            current.Pending.Add(current.Cell);
            current.CellLengths.Add(_length - current.CellStart);
            current.CellStart = _length;
            current.Cell = new();
            _lists.Clear();
        }

        /// <summary>Ends the row in progress at a nesting level.</summary>
        /// <param name="level">The nesting level starting at one.</param>
        private void CloseRow(int level)
        {
            _paragraph = null;
            if (_tables.Count < level)
            {
                return;
            }

            FlushTables(level);
            CommitRow(_tables[level - 1]);
        }

        /// <summary>Turns the pending cells of a table level into a row using its row definition.</summary>
        /// <param name="level">The table level.</param>
        private void CommitRow(TableLevel level)
        {
            if (level.Pending.Count == 0)
            {
                return;
            }

            _ = _rowDefs.TryGetValue(level.Depth, out var definition);
            definition ??= new RowDef(level.Depth);
            var row = new TableRow();
            var placed = new List<PlacedCell>();
            BuildRow(level, definition, row, placed);
            level.Pending.Clear();
            level.CellLengths.Clear();
            level.CellStart = _length;
            if (row.Cells.Count == 0)
            {
                return;
            }

            level.Group.Rows.Add(row);
            level.Placed.AddRange(placed);
            foreach (var cell in placed)
            {
                _ = level.Edges.Add(cell.Left);
                _ = level.Edges.Add(cell.Right);
            }

            ApplyColumns(level, placed);
        }

        /// <summary>Creates the cells of a row, applying merges, borders and shading.</summary>
        /// <param name="level">The table level.</param>
        /// <param name="definition">The row definition.</param>
        /// <param name="row">The row receiving the cells.</param>
        /// <param name="placed">Receives the horizontal extent of each cell.</param>
        private void BuildRow(TableLevel level, RowDef definition, TableRow row, List<PlacedCell> placed)
        {
            var merge = new MergeState(definition.Left);
            for (var index = 0; index < level.Pending.Count; index++)
            {
                var cell = level.Pending[index];
                var cellDef = index < definition.Cells.Count ? definition.Cells[index] : DefaultCellDef(definition, index, merge.Left);
                if (TryMergeCell(level, cellDef, merge))
                {
                    _length -= level.CellLengths[index];
                    continue;
                }

                ApplyCellFormat(cell, cellDef, definition);
                row.Cells.Add(cell);
                var extent = new PlacedCell(cell, merge.Left, cellDef.Right);
                placed.Add(extent);
                merge.Head = cellDef.HorizontalMerge == MergeFirst ? extent : null;
                merge.Skipping = false;
                if (cellDef.VerticalMerge == MergeFirst)
                {
                    level.VerticalStarts[merge.Left] = cell;
                }
                else
                {
                    _ = level.VerticalStarts.Remove(merge.Left);
                }

                merge.Left = cellDef.Right;
            }
        }

        /// <summary>Applies shading, borders and padding of a cell definition.</summary>
        /// <param name="cell">The cell.</param>
        /// <param name="cellDef">The cell definition.</param>
        /// <param name="definition">The row definition.</param>
        private void ApplyCellFormat(TableCell cell, CellDef cellDef, RowDef definition)
        {
            if (definition.Gap > 0)
            {
                cell.Padding = new(definition.Gap / TwipsPerDip);
            }

            if (cellDef.Shading > 0 && cellDef.Shading < _colors.Count && _colors[cellDef.Shading] is not null)
            {
                cell.Background = BrushAt(cellDef.Shading);
            }

            var any = false;
            Span<double> widths = stackalloc double[BorderSideCount];
            for (var side = 0; side < BorderSideCount; side++)
            {
                if (!cellDef.HasBorder[side] && cellDef.Width[side] == 0)
                {
                    continue;
                }

                widths[side] = (cellDef.Width[side] == 0 ? DefaultBorderWidth : cellDef.Width[side]) / TwipsPerDip;
                any = true;
            }

            if (!any)
            {
                return;
            }

            cell.BorderThickness = new(widths[LeftSide], widths[TopSide], widths[RightSide], widths[BottomSide]);
            cell.BorderBrush = BorderBrushOf(cellDef);
        }

        /// <summary>Resolves the brush of the first colored border of a cell.</summary>
        /// <param name="cellDef">The cell definition.</param>
        /// <returns>The brush; black when the borders use the automatic color.</returns>
        private SolidColorBrush BorderBrushOf(CellDef cellDef)
        {
            foreach (var index in cellDef.Color)
            {
                if (index > 0 && index < _colors.Count && _colors[index] is not null)
                {
                    return BrushAt(index);
                }
            }

            return new(Colors.Black);
        }

        /// <summary>Tracks the merge state while the cells of a row are laid out.</summary>
        private sealed class MergeState
        {
            /// <summary>Initializes a new instance of the <see cref="MergeState"/> class.</summary>
            /// <param name="left">The left edge of the row.</param>
            internal MergeState(int left) => Left = left;

            /// <summary>Gets or sets the cell that following horizontally merged cells extend.</summary>
            internal PlacedCell? Head { get; set; }

            /// <summary>Gets or sets a value indicating whether following horizontally merged cells are dropped.</summary>
            internal bool Skipping { get; set; }

            /// <summary>Gets or sets the left edge of the next cell.</summary>
            internal int Left { get; set; }
        }

        /// <summary>Stores the horizontal extent of a cell in twips.</summary>
        private sealed class PlacedCell
        {
            /// <summary>Initializes a new instance of the <see cref="PlacedCell"/> class.</summary>
            /// <param name="cell">The cell.</param>
            /// <param name="left">The left edge.</param>
            /// <param name="right">The right edge.</param>
            internal PlacedCell(TableCell cell, int left, int right)
            {
                Cell = cell;
                Left = left;
                Right = right;
            }

            /// <summary>Gets the cell.</summary>
            internal TableCell Cell { get; }

            /// <summary>Gets the left edge.</summary>
            internal int Left { get; }

            /// <summary>Gets or sets the right edge, which grows when cells merge into this one.</summary>
            internal int Right { get; set; }
        }

        /// <summary>Stores the border, shading and merge state of one cell of a row definition.</summary>
        private sealed class CellDef
        {
            /// <summary>Gets or sets the right edge in twips.</summary>
            internal int Right { get; set; }

            /// <summary>Gets or sets the shading color-table index.</summary>
            internal int Shading { get; set; }

            /// <summary>Gets or sets the horizontal merge flag.</summary>
            internal int HorizontalMerge { get; set; }

            /// <summary>Gets or sets the vertical merge flag.</summary>
            internal int VerticalMerge { get; set; }

            /// <summary>Gets the border widths in twips.</summary>
            internal int[] Width { get; } = new int[BorderSideCount];

            /// <summary>Gets the border color-table indexes.</summary>
            internal int[] Color { get; } = new int[BorderSideCount];

            /// <summary>Gets whether each side declared a border style.</summary>
            internal bool[] HasBorder { get; } = new bool[BorderSideCount];
        }

        /// <summary>Stores the definition of a table row until the row ends.</summary>
        private sealed class RowDef
        {
            /// <summary>Initializes a new instance of the <see cref="RowDef"/> class.</summary>
            /// <param name="level">The nesting level of the row.</param>
            internal RowDef(int level) => Level = level;

            /// <summary>Gets the nesting level.</summary>
            internal int Level { get; }

            /// <summary>Gets the cell definitions in order.</summary>
            internal List<CellDef> Cells { get; } = [];

            /// <summary>Gets or sets the definition of the cell being read.</summary>
            internal CellDef Current { get; set; } = new();

            /// <summary>Gets or sets half the gap between cells in twips.</summary>
            internal int Gap { get; set; }

            /// <summary>Gets or sets the left edge of the row in twips.</summary>
            internal int Left { get; set; }

            /// <summary>Gets or sets the border side the style controls apply to.</summary>
            internal int Side { get; set; } = IgnoredBorderSide;
        }

        /// <summary>Stores a table while its rows are read.</summary>
        private sealed class TableLevel
        {
            /// <summary>Initializes a new instance of the <see cref="TableLevel"/> class.</summary>
            /// <param name="depth">The nesting depth starting at one.</param>
            internal TableLevel(int depth)
            {
                Depth = depth;
                Table = new Table { CellSpacing = 0 };
                Group = new();
                Table.RowGroups.Add(Group);
            }

            /// <summary>Gets the nesting depth.</summary>
            internal int Depth { get; }

            /// <summary>Gets the table.</summary>
            internal Table Table { get; }

            /// <summary>Gets the row group that holds the rows.</summary>
            internal TableRowGroup Group { get; }

            /// <summary>Gets or sets the cell receiving content.</summary>
            internal TableCell Cell { get; set; } = new();

            /// <summary>Gets the closed cells of the row in progress.</summary>
            internal List<TableCell> Pending { get; } = [];

            /// <summary>Gets the number of text units of each closed cell of the row in progress.</summary>
            internal List<int> CellLengths { get; } = [];

            /// <summary>Gets or sets the fragment length at the start of the cell in progress.</summary>
            internal int CellStart { get; set; }

            /// <summary>Gets the horizontal extent of every cell added to the table.</summary>
            internal List<PlacedCell> Placed { get; } = [];

            /// <summary>Gets the sorted cell edges in twips.</summary>
            internal SortedSet<int> Edges { get; } = [];

            /// <summary>Gets or sets the number of edges the column widths were last computed for.</summary>
            internal int AppliedEdges { get; set; }

            /// <summary>Gets the cells that start a vertical merge, by left edge.</summary>
            internal Dictionary<int, TableCell> VerticalStarts { get; } = [];
        }
    }
}
