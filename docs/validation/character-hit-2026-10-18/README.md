# CharacterHit — 18 October 2026

The bounded `System.Windows.Media.TextFormatting.CharacterHit` value contract passed the executed Linux/.NET 10 gates below. The [consumer guide](../../character-hit.md) describes signed component storage, getter-only properties, value equality and XOR hashing. Text layout, shaping, caret movement, glyph-run production, hit testing, rendering, Windows WPF runtime behavior, native platform acceptance and whole-WPF parity are outside this record.

## Source and contract provenance

The product file is `src/RPF.PresentationCore/CharacterHit.cs`, SHA-256 `a9e84ea8eb97e94ccb69a07d98c7fe4ffd414a7372dc79253f45ae162cb2b32d`. It adapts [dotnet/wpf v10.0.13 CharacterHit.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/CharacterHit.cs), licensed by the .NET Foundation under MIT. The [public validation project](../../../validation/CharacterHitParityV2319/README.md) retains source, licensing, provenance and validation material.

The genuine metadata oracle was captured from `PresentationCore.dll`, identity `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`, SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`, MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f`.

The canonical public API is a nonreadonly sequential-layout struct implementing `IEquatable<CharacterHit>`, with one two-`int` constructor, two getter-only properties, typed/object equality, two equality operators and XOR hashing. The implementation uses a primary constructor and private readonly fields while retaining that public API, including parameter names, flags, attributes and nullability. This is a source adaptation; it makes no private-field ABI equivalence claim.

## Executed validation

| Gate | Actual result |
| --- | --- |
| Strict product build | Passed; 62.97 seconds, zero warnings and errors |
| WindowsBase facade build | Passed; 6.56 seconds, zero warnings and errors |
| Focused fixture build | Passed; 3.32 seconds, zero warnings and errors |
| Genuine-reference caller build | Passed; 2.46 seconds, zero warnings and errors |
| Caller-host build | Passed; 3.20 seconds, zero warnings and errors |
| Plain actual-product fixture | 23 passed, zero failed or skipped |
| Instrumented behavior fixture | 22 passed, zero failed or skipped |
| Physical closure after binary restoration | One passed, zero failed or skipped |
| Whole new-file executable coverage | 9/9 lines and 4/4 branches, both 100%; both exceed the 98% minimum |
| Full declared public/protected metadata | Exact raw equality; 268 leaf and 130 cardinality mutations rejected |
| Frozen genuine-reference caller | All 40 explicit checks passed on candidate products |
| Physical closure negative controls | All 15 rejected; positive closure passed |
| Binary restoration | All 159 backed-up files matched their original hashes |

The fixture references actual candidate PresentationCore; it does not compile a product-source substitute into the test assembly. Signed endpoints, zero defaults, equality entry points, null and wrong-type objects, hash collisions, collections and bounded reflection are exercised. The instrumented run separates the physical file-hash closure case because instrumentation changes binaries. That case passed both in the plain run and separately after restoring and hash-checking all 159 backed-up files. The aggregate instrumented assembly coverage percentage is not this gate: the whole new product file has the independently selected 9-line/4-branch denominator shown above.

The exact metadata gate compares the complete declared public/protected surface without attribute or nullability normalization, including layout, interfaces, method flags, virtual slots, parameter names and modifiers. Reflection assertions supplement that gate. The independently compiled caller uses genuine WindowsDesktop SDK reference assemblies, was frozen before replay, and has SHA-256 `bff90dc5a67d2dd2bbbd1a9d240d804a917e445d8f50f86c92338c20dde7ab30`. Its 40 checks passed against the isolated candidate composition; this establishes portable dispatch, not execution on the Microsoft Windows WPF runtime.

The isolated actor contains ten root DLLs and 26 satellites. Its manifest guards eight required physical actors. The 15 negative controls cover missing actors and malformed, missing, duplicate, path-bearing or extra manifest entries, corrupted hashes and a truncated assembly. The PDB review maps 1,149 document records to 1,144 unique retained sources across six DLL/PDB pairs.

## Diagnostics and evidence boundary

Two earlier strict attempts failed: v2315 reported three analyzer errors (two `SST1424` field-readonly diagnostics and one `SST2241` primary-constructor diagnostic); v2318 reported one `PSH1014` readonly-struct diagnostic. The primary constructor/private readonly fields address the former. A targeted suppression preserves the canonical nonreadonly public struct against the latter. The successful strict product build and exact raw metadata gate were executed after these corrections. No test assertions were removed to obtain these results.

Original execution receipts are identified by `/tmp/character-hit-cohort-v2321.json`: product/facade strict build logs use the v2319 prefix; focused/host builds, plain/covered/restored-closure tests, full metadata comparison, coverage, caller replay, closure controls and restoration use v2321. The genuine caller build retains its v2309 log. These are executed results, distinct from proposed source inventories.

Before publication, the source-only evidence archive must undergo independent extraction and review of its hashes, retained receipts, source binding and bounded claims. This record does not assert that review has occurred. Source and portable replay evidence do not establish native acceptance or full WPF behavior.
