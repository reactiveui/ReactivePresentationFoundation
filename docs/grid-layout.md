# Grid layout

`Grid` measures and arranges with the algorithm of WPF 11.0.0 (`Grid.cs`), split over `Grid.cs`, `Grid.Measure.cs`, `Grid.Cells.cs`,
`Grid.Stars.cs` and `Grid.Arrange.cs`.

## What works

- A grid whose definition collections were never touched measures every child with the constraint and arranges it in the whole
  final size. As soon as `RowDefinitions` or `ColumnDefinitions` is read, the grid lays out with definitions, using one star
  definition for an axis that has none.
- The cell cache and the four cell groups (`ValidateCells`, `HasStarCellsU/V`, `HasGroup3CellsInAutoRows`) decide the order in
  which cells are measured. A cell is measured once, except a star-row cell in an auto column when an auto row holds a star-column
  cell: the circular case loop (`c_layoutLoopMaxCount` = 5) measures it to infinite height first and then with the resolved row.
- Spanning cells register their desired size and are distributed over the definitions of the span afterwards
  (`EnsureMinSizeInDefinitionRange`: auto definitions stay tight, then non-auto definitions fill up to their preferred and maximum
  size, then everything grows).
- Stars are resolved with the maximum discrepancy algorithm (`ResolveStarMaxDiscrepancy`, `SetFinalSizeMaxDiscrepancy`) that WPF 11
  uses by default: weights are scaled so the sum cannot overflow, definitions that hit their minimum or maximum are resolved first,
  the rest is shared by weight. `ResolveStars` runs both the measure and the arrange variant.
- `UseLayoutRounding` rounds the final sizes of the definitions to whole pixels of the DPI of the root visual and hands the
  rounding error out so that the sizes still add up to the final size. The rounding uses the shared `UIElement.RoundLayoutValue`
  and `GetDpi` (see [layout-rounding.md](layout-rounding.md)); elements are rounded by `FrameworkElement` layout as well.
- `ColumnDefinition.ActualWidth` and `RowDefinition.ActualHeight` follow the arrange pass and are derived from the offsets, as in
  WPF; they are zero until the grid is arranged after the definitions changed. `Offset` is the arranged offset of the definition.
- `ShowGridLines` adds a `GridLinesRenderer` (`Grid.GridLines.cs`) as the last visual child while the property is on and the grid has
  definitions. The grid adds or removes it when it arranges and redraws it with the offsets of the definitions: a blue and a yellow
  dashed line (4 by 4, one pixel) from the first to the last pixel of every column and row boundary. A grid without definitions has no
  lines, as in WPF.
- Shared size groups keep the implementation of `DefinitionBase.SharedSize.cs`; the grid reads `UserSize`, `MinSize` and
  `MinSizeForArrange` through it as WPF does.

## What does not

- The legacy star algorithms (`ResolveStarLegacy`, `SetFinalSizeLegacy`) that WPF selects with the
  `Switch.System.Windows.Controls.Grid.StarDefinitionsCanExceedAvailableSpace` AppContext switch are not ported.

Verified on Linux. Not verified on Windows or macOS.
