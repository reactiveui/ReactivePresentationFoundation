# IList converters

`System.Windows.Media.Converters` exposes `BaseIListConverter` and the sealed `CharIListConverter`, `BoolIListConverter`, `DoubleIListConverter`, `UShortIListConverter`, and `PointIListConverter` in PresentationCore. The abstract base has internal abstract conversion methods, so external assemblies cannot implement a concrete subclass.

Characters are UTF-16 code units: parsing returns `char[]`, preserves whitespace and surrogate halves, and formatting invokes `IList<char>.CopyTo`. Numeric and point converters return typed lists. Boolean parsing converts signed integers and treats any nonzero value as true; formatting emits `0` or `1`. Double and unsigned-short parsing use the supplied culture and preserve scalar parser failures.

Numeric and point tokenization uses ASCII space as its separator. Leading whitespace is skipped; other whitespace can separate tokens, but repeated ASCII spaces and a trailing ASCII space produce the canonical empty-token exception. Formatting joins items with one ASCII space. Point parsing delegates to `PointConverter`/invariant `Point.Parse`; point formatting follows the requested culture. Consequently, culture-specific point output need not round-trip through invariant parsing.

`CanConvertFrom` and `CanConvertTo` advertise only strings. `ConvertFrom(null)` throws the standard conversion exception; another non-string value throws `ArgumentException`. `ConvertTo` accepts any non-null destination type when the input implements the matching typed `IList<T>`, returning a string even when that destination is not advertised. A null destination delegates to the base converter; incompatible values fail conversion.

Two diagnostic keys use a neutral resource and 13 localized resources, copied from the recorded official RESX/XLF authority. Resources have no executable coverage denominator.

[Validation dossier](validation/ilist-converters-2026-10-17/README.md) retains six exact raw metadata comparisons, actual-assembly focused coverage, reference-compiled caller observations and source/PE/PDB identity receipts. This scope does not establish GlyphRun integration, MultiBinding behavior, or a native Windows runtime oracle comparison.
