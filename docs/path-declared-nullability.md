# Path declared nullability

`PathFigure` and the remaining declared `PathGeometry` reference slots intentionally preserve the nullable-oblivious metadata of the Windows Desktop 10.0.13 reference pack. This includes fields, properties, accessible constructors and methods, clone return values, and `CreateInstanceCore`; `PathFigure`'s `IFormattable.ToString` parameters retain the names `format` and `provider` and unknown nullability metadata.

`PathGeometry` constructors, `Figures`, `AddGeometry`, and `CreateFromGeometry` are covered by the same contract. This statement is limited to the declared `PathFigure` and `PathGeometry` surfaces; it does not describe other geometry or path types.

Empty operations also follow the early-return order in the pinned WPF v10.0.13
`PathGeometry.cs`. `AddGeometry` with an empty source preserves a null destination
figure collection and succeeds on a frozen destination. An empty path's
`GetPointAtFractionLength` returns zero point and tangent vectors even for NaN or
infinite progress. The nonempty path implementation still has separate native
length-query compatibility work outstanding.

Validation on this Linux machine passed all 79 selected net10.0 cases, including
three declared-metadata cases and eight empty-operation cases. The final
test-project build completed with zero warnings and errors. The scoped
declaration audit found no missing or extra members, and all 30 top-level
reference annotation entries match the official pack after correcting 19
mismatches. A nullable-enabled compilation probe passes against both assemblies
with warnings treated as errors. Receipts and audit limitations are recorded in
a dated validation record, since removed from the tree and kept in Git history.
