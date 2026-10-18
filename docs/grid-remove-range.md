# Grid definition RemoveRange

`Grid.RowDefinitions.RemoveRange(int index, int count)` and `Grid.ColumnDefinitions.RemoveRange(int index, int count)` remove consecutive definitions, preserve survivor order, detach removed definitions and invalidate the owning grid's measure. Removed definitions can be assigned to another grid.

Validation checks index first, then negative count, then range length. Index must identify an existing item even when count is zero: empty `(0, 0)` and `(Count, 0)` throw. A valid zero count preserves items and ownership while invalidating existing enumerators and measure. Range checking uses subtraction to avoid overflow.

The WPF v10.0.0 English resource strings are preserved. Invalid index and negative count use the single-string `ArgumentOutOfRangeException` constructor, so their `ParamName` values are respectively `Index is out of collection's boundary.` and `Count must be zero or positive.`. An excessive range throws `ArgumentException` with `Requested range is out of collection's boundary.` and null `ParamName`.

This is bounded RemoveRange compatibility. These collections retain their existing `Collection<T>` model: `IsReadOnly` remains false during layout, and canonical WPF's pre-validation layout write rejection is absent. Removal proceeds backwards through current ownership hooks, with measure invalidation per removal and once finally. Parent notifications can observe intermediate states; WPF marks the collection modified once before disconnection. Full collection parity is not claimed.

The [focused fixture](../validation/GridRemoveRangeParityV2006/README.md) exercises both real collections. The [dated source-only dossier](validation/grid-remove-range-2026-10-18/README.md) retains strict build logs, plain and covered run receipts, the single Cobertura report, coverage gate and binary restoration evidence. Whole constructors and whole RemoveRange methods, including initialization, measured 26/26 executable lines and 24/24 branches (100% each); the independent minimum is 98% for each metric. Coverage is limited to that declared scope.
