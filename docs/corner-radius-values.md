# CornerRadius values

`System.Windows.CornerRadius.GetHashCode()` XORs the hash codes of its four `double` components. `ToString()` formats all four components clockwise (`TopLeft,TopRight,BottomRight,BottomLeft`) with invariant culture and comma separators. Uniform values retain all four components: `new CornerRadius(7).ToString()` returns `7,7,7,7`.

Formatting remains invariant under en-US, fr-FR, de-DE and ar-SA cultures. The focused cases include signed zero, NaN, infinities, mutation and copied values. Hash checks include cancellation, permutation invariance, component identity and alternate NaN encodings. Hash values follow the runtime's `double.GetHashCode()` behavior; they are not a persistent serialization format.

The [2026-10-17 acceptance evidence](validation/corner-radius-values-2026-10-17/README.md) records four passing focused tests and 100% coverage of the two changed executable lines (2/2). Neither changed method has source branches, so branch coverage is N/A. Genuine caller methods were compiled against official Windows Desktop 10.0.13 reference assemblies and executed by the focused tests against the frozen candidate; no standalone caller executable was run.

This acceptance covers the complete changed `GetHashCode()` and `ToString()` methods only. Existing record-backed equality, additive `Deconstruct`, public metadata and other CornerRadius behavior are outside this change's certification. Canonical dotnet/wpf v10.0.0 source establishes the implementation contract; it is source guidance rather than a Windows runtime comparison.
