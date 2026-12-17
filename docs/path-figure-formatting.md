# PathFigure formatting parity

`PathFigure` markup formatting follows the pinned WPF v10.0.13 implementation in `PathFigure.ConvertToString`, `PathSegmentCollection.ConvertToString`, and the concrete segment `ConvertToString` methods. A figure begins with `M` and its start point; segments concatenate their own commands without a delimiter; a closed figure ends in lowercase `z`. Null `Segments` produces the same output as an empty collection.

The bounded implementation covers all seven segment commands (`L`, `C`, `Q`, `A`, `L`, `C`, and `Q`), culture-sensitive coordinate separators, and the pinned behavior for poly segments: empty `PolyLineSegment` is omitted, while non-null empty `PolyBezierSegment` and `PolyQuadraticBezierSegment` retain `C` and `Q`. Null point collections are omitted. The focused checks are in `PathFigureFormattingParityTests.cs`.

Formatting is not a full substitute for WPF's tokenizer and serializer internals. Exotic numeric format strings and provider edge cases inherit the runtime formatting behavior of the underlying point and numeric values. This work does not claim parity for PathGeometry or PathFigureCollection formatting beyond their use of each figure's formatter.

Local Linux validation used the net10.0 target: all 57 selected cases passed,
including the three new formatting cases, figure API/data, curve presence,
primitive/converter, group, composite, mutation, and geometry operation tests.
Product compilation and the final test-only build completed with zero warnings
and errors. Test receipts are in
a dated validation record, since removed from the tree and kept in Git history. Expected strings
come from the pinned source audit; no Windows execution oracle was run.
