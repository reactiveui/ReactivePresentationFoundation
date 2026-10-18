# CharacterMetricsDictionary source review v2607

SOURCE PASS — no blocking source or planned-test defect found.

Reviewed all 2 proposed product C# files, all 14 diagnostic resource files (112 values), and all 12 proposed tests under `/tmp/character-metrics-dictionary-v2595` against the retained pinned dotnet/wpf 10.0.13 source, MIT license and genuine metadata supplied under `/tmp/character-metrics-dictionary-genuine-v2598`.

- Sparse pages, zero-sentinel count cache, BMP writes including surrogates, wider Unicode lookup/removal guard and post-allocation supplementary IndexOutOfRangeException are preserved.
- Generic duplicate rejection versus nongeneric overwrite, write-only hexadecimal conversion, ASCII-space grammar, unchecked accumulation, null/error precedence and canonical exception parameter quirks are preserved.
- Snapshot keys/values, partial generic copies, nongeneric capacity-first validation, array element assignability and lower-bound behavior match source.
- Live enumeration, retained cached value on Reset, generic sentinel pairs, nongeneric context checks and sparse-page offset carry match source.
- No public constructor was added. Reflection in the tests reaches the real internal constructor and page accessor without introducing public hooks. Declaration shape, public parameter names, CLS annotations and oblivious nullability agree with the genuine metadata by inspection. The two supplied genuine `.contract` objects compare equal.
- All 112 proposed diagnostic values compare exactly to their corresponding retained neutral resource or satellite XLF target. Source, FamilyMap, MIT license and genuine metadata SHA-256 values match the recorded provenance.

The planned tests meaningfully exercise the implementation and diagnostic paths. One optional coverage improvement is a lookup in an unallocated page after another page has been allocated, to explicitly exercise GetValue's null-page branch. Whole-file >=98% line and branch coverage remains for root to measure; this review does not assert a measured result.

Read-only shell inspection and this private report only. No managed execution, build, test, Git operation, product write, Windows behavior claim or font-engine claim. Root-owned compilation, raw candidate metadata equality, caller parity and measured coverage remain pending.
