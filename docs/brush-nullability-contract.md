# Brush nullable contracts

Brush, SolidColorBrush, GradientBrush, LinearGradientBrush and RadialGradientBrush now expose WPF-compatible nullable-oblivious reference annotations. The scoped comparison matches all 46 declared public/protected reference slots against genuine WPF 10.0.13 metadata, removing 41 mismatches. The explicit Brush IFormattable implementation is also covered by reflection tests.

Only annotation emission and nullable reference syntax changed. Internal formatting and validation methods retain their nullable annotations in narrow enabled regions; nullable diagnostics remain enabled. Optional transforms/providers, collection handling, constructors, cloning, rendering and frozen caches retain their existing runtime behavior.

The same nullable-enabled caller now compiles with warnings as errors against both RPF and WPF references, including null transform/provider/collection arguments. This caller is compiled rather than executed; legacy nullable-oblivious metadata does not promise that every null argument succeeds at runtime. An existing WPF-compiled brush caller also runs unchanged against the updated RPF output.

[Validation evidence](validation/brush-nullability-2026-10-23/README.md) records the exact metadata scope. This is not a certificate for raw custom-attribute bytes, recursive/inherited annotations, ICC color profiles or full brush-rendering equivalence. SDK/settings-only migration is unchanged.

The final net10.0 build passed with zero warnings/errors. All 126 selected cases passed without skips, including five new parameterized metadata cases and the existing brush, deserialization, marker, collection and runtime XAML regressions.
