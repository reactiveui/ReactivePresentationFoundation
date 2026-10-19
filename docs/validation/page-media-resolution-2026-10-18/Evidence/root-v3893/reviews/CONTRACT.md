# Exact PageMediaSize/PageResolution admission contract

## Owner and carrier types

Every genuine and candidate extraction must identify physical assembly
`ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.
Both selected types are local definitions in namespace `System.Printing`, direct
`System.Object` classes, nongeneric, interface-free, auto-layout, and have no `ClassLayout`
row. Type flags are exactly `Public | Sealed | BeforeFieldInit` (`0x00100101`), with no type
custom attributes.

`PageMediaSize` has exactly these declared public members:

- `.ctor(PageMediaSizeName mediaSizeName)`;
- `.ctor(double width, double height)`;
- `.ctor(PageMediaSizeName mediaSizeName, double width, double height)`;
- getter-only `PageMediaSizeName? PageMediaSizeName`, `double? Width`, and `double? Height`;
- `string ToString()` overriding `System.Object.ToString()`.

Its private instance Field rows, in exact metadata order, are `_mediaSizeName :
Nullable<PageMediaSizeName>`, `_width : Nullable<double>`, and `_height :
Nullable<double>`.

`PageResolution` has exactly these declared public members:

- `.ctor(int resolutionX, int resolutionY)`;
- `.ctor(PageQualitativeResolution qualitative)`;
- `.ctor(int resolutionX, int resolutionY, PageQualitativeResolution qualitative)`;
- getter-only `int? X`, `int? Y`, and `PageQualitativeResolution?
  QualitativeResolution`;
- `string ToString()` overriding `System.Object.ToString()`.

Its private instance Field rows, in exact metadata order, are `_x : Nullable<int>`, `_y :
Nullable<int>`, and `_qualitative : Nullable<PageQualitativeResolution>`.

Constructor flags are exactly `Public | HideBySig | SpecialName | RTSpecialName`
(`0x1886`), getter flags are `Public | HideBySig | SpecialName` (`0x0886`), and `ToString`
flags are `Public | Virtual | HideBySig` (`0x00c6`). Property flags are zero. Each private
field has flags exactly `Private` (`0x0001`). There are no defaults, parameter flags,
setters, index parameters, other declared public/protected members, nested types, operators,
events, or selected-declaration custom attributes. In particular, every reviewed
type/member/parameter/return/private field must lack `SuppressMessageAttribute`,
`NullableAttribute`, and `NullableContextAttribute`.

REF comparison covers its public/protected contract. Runtime comparison covers the same
contract plus the source-backed private fields and their metadata order. Root must retain
raw unnormalized output and record genuine REF/runtime differences rather than treating a
normalized projection as raw equality.

## Enum dependencies

The property, field, and constructor signatures must resolve `PageMediaSizeName` and
`PageQualitativeResolution` to local TypeDefs in the same `ReachFramework` actor. The
pinned enum authority extracts are:

| Enum/role | SHA-256 |
| --- | --- |
| `PageMediaSizeName` REF JSON | `491ad267c140ab557d670776c5be6db4c4f14f05b33ede6579b9922a00681d7c` |
| `PageMediaSizeName` runtime JSON | `6739fb171c0716cd18c886d024c118f3f72b425d9c38bbe2d22414fbfdab48f4` |
| `PageQualitativeResolution` REF JSON | `49e049e598154be1ef6a696b317c49e80aac5c64871a9c2d862298129219daf7` |
| `PageQualitativeResolution` runtime JSON | `440e31a2ffe4d418334a68a9cd036f40b8f89b2f39d20ed56a2ea6367122e209` |

Every standalone and packaged actor must preserve an `Int32` underlying type, exact enum
flags/attributes, exact literal names, flags, values and raw Int32 constant blobs. The
`PageMediaSizeName` contract has 171 literal fields plus `value__`; the
`PageQualitativeResolution` contract has `Unknown=0`, `Default=1`, `Draft=2`, `High=3`,
`Normal=4`, and `Other=5`, plus `value__`. Net10 candidate contracts must compare exactly
with the pinned REF/runtime contract objects using the retained enum metadata gate. For
net8, net9 and net11, root must retain raw extracts and compare the enum definition data
exactly while recording target-framework assembly-reference version differences.

No struct is added or changed by this cohort. Struct layout is therefore **N/A**, not an
omitted result; the two carriers' class layout requirements above remain mandatory.

## Four-target actors and callers

The admitted standalone actors are exactly the noninstrumented Release outputs for
`net8.0`, `net9.0`, `net10.0`, and `net11.0`. The admitted packaged actors are the four
byte-identical `lib/<tfm>/ReachFramework.dll` streams from the final NuGet archive. Every
actor must have physical identity
`ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

The five focused tests must be discovered and pass separately on all four TFMs. The shared
`Caller.cs` must compile once against the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13
`ReachFramework.dll`, with no RPF reference in that genuine caller build, and must compile
and execute separately against each of the four standalone actors. Root must retain the
official resolved-reference list and hash, candidate loaded path/hash/MVID/identity, stdout,
stderr, exit code, and the caller DLL/PDB/source bindings. The official reference assembly
is a compile-time declaration authority and must never be executed as a runtime oracle.

## Coverage and coherent negative

The two sealed selectors each contain one whole file with `ranges: null`. The same
source-bound Cobertura report must independently pass at least 98.00% line and 98.00%
branch coverage for each source, with nonzero line and branch denominators. Root must then
use the sealed C# `CoverageNegative` tool to clear only `PageMediaSize.cs` execution counts
and recompute its Cobertura rates. The size selector must fail with exit code 1 and
`passed: false`; the resolution selector over that same negative report must retain the
positive numerators/denominators and pass. An exception, malformed-report exit, changed
source/DLL/PDB, second collection, or negative made from a different positive report is not
a coherent rejection control.

## Analyzer, suppression, package, and tracking closure

All four strict owner builds, all four focused builds, both caller builds, metadata tools,
and pack must retain repository analyzers without severity weakening. `CODE_ANALYSIS` must
be absent as a token from every evaluated constant and compiler response. The conditional
source suppressions may satisfy source analysis but must not emit
`SuppressMessageAttribute`; `NullableAttribute` and `NullableContextAttribute` must also be
absent from the selected carrier declaration graph in all eight standalone/package actors.

The final package contains exactly the 17 sorted paths in `templates/package-paths.txt`.
Every ignored PDB, binlog, test result, log, coverage result, package, and other retained
receipt must be force-added. Every row in the final evidence manifest and every integrated
phase-A/phase-B destination must resolve to a tracked index entry before independent PASS.
