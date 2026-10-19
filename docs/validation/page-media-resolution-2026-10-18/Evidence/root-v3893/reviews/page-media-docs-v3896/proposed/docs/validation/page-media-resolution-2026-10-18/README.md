# PageMediaSize and PageResolution validation — 18 October 2026

This record defines the bounded validation scope for `System.Printing.PageMediaSize` and `System.Printing.PageResolution`. It accompanies the [consumer guide](../../page-media-size-and-resolution.md). The two types are owned by the `RPF.ReachFramework` package and physical `ReachFramework` assembly.

This document records the final managed contract, authority, preparation corrections, and receipt-backed build, test, caller, coverage, metadata, and package results. Documentation integration, durable tracking, independent closure, Windows execution, and final admission remain separate. Root evidence is retained under `Evidence/root-v3893/`.

## Managed contract

Both types are public, sealed, nongeneric, direct `System.Object` classes in namespace `System.Printing`. Each declares three constructors, three getter-only nullable value properties, and one `ToString()` override:

```text
PageMediaSize(PageMediaSizeName mediaSizeName)
PageMediaSize(double width, double height)
PageMediaSize(PageMediaSizeName mediaSizeName, double width, double height)
PageMediaSizeName? PageMediaSizeName { get; }
double? Width { get; }
double? Height { get; }

PageResolution(int resolutionX, int resolutionY)
PageResolution(PageQualitativeResolution qualitative)
PageResolution(int resolutionX, int resolutionY, PageQualitativeResolution qualitative)
int? X { get; }
int? Y { get; }
PageQualitativeResolution? QualitativeResolution { get; }
```

Constructor parameter names are part of the reviewed contract. The constructors preserve supplied values and assign `null` to omitted components. They perform no validation, normalization, clamping, inference, platform call, or explicit throw. `ToString()` uses current-culture formatting and exact case-sensitive `Null` markers. Equality and hashing remain inherited reference identity, and the classes define no equality operators.

The source-backed private fields are `_mediaSizeName`, `_width`, `_height`, `_x`, `_y`, and `_qualitative` in canonical order. They are private instance fields without `InitOnly`, matching the pinned WPF implementation. The emitted carrier declaration graph must contain no `SuppressMessageAttribute`, `NullableAttribute`, or `NullableContextAttribute`.

The companion `PageMediaSizeName` and `PageQualitativeResolution` signatures resolve to owner-local `ReachFramework` enum definitions. This cohort changes neither enum. No struct is added or changed; struct-layout validation is therefore not applicable. The two classes remain auto-layout and have no `ClassLayout` row.

## Exact WPF behavior and the downstream boundary

The pinned WPF source constructs both carriers by direct assignment and uses the same getter and formatting bodies as the RPF sources. `PageMediaSize` dimensions are 1/96-inch units. `PageResolution.X` and `PageResolution.Y` are DPI values.

WPF performs validation later, in the setters for `PrintTicket.PageMediaSize` and `PrintTicket.PageResolution`. Those setters require either a recognized enum value or a complete numeric pair, reject out-of-range enum values, and reject supplied dimensions or DPI components that are not positive. The carriers themselves remain permissive.

RPF adds only the carrier slice. It does not add `PrintTicket`, `PrintCapabilities`, Print Schema processing, device capability checks, XPS packaging or serialization, spooler or driver integration, output signing, or native Windows behavior. The downstream WPF setter behavior is authority context, not behavior implemented or executed by this cohort.

## Authority

The source authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to pinned WPF 10.0.13.

| Authority | SHA-256 | Role |
| --- | --- | --- |
| Complete dotnet/wpf source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` | Licensed source closure |
| `PrintConfig/PrtTicket_Public_Simple.cs` | `469cb15e6155e69b6cdfa5bce9550d928ecd46fd981c0d7e6d90ca23d5b0c9e5` | Carrier bodies, private fields, units, and downstream validation source |
| WPF 10.0.13 REF `ReachFramework.dll` | `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482` | Public declaration authority |
| WPF 10.0.13 REF XML | `30c6d3b2e62983a90f5d7a93b760c1721053d2690e482efd13649fd368ef444c` | Units and documented `PrintTicket` boundary |
| WPF 10.0.13 win-x64 runtime `ReachFramework.dll` | `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921` | Genuine runtime metadata authority |
| Complete upstream MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` | Source license |

Reference metadata defines the public declaration target. Runtime metadata supplies genuine compiled shape. Licensed source supplies behavior and private shape. Candidate execution and extraction must still bind any result to the final RPF actors.

## Preparation corrections after phase A

Root corrected the following source and harness defects before producing the retained results:

1. All six constructor XML summaries now begin with the required `Initializes a new instance...` form. This changes source documentation only; it does not change the managed API or runtime behavior.
2. `validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj` now explicitly declares `net8.0;net9.0;net10.0;net11.0`, clears the inherited single target, disables default compile items, and includes only `Contracts.cs`. The declaration enables separate four-target execution; it does not itself prove that any target passed.
3. `Contracts.cs` orders its imports as required and replaces analyzer-rejected numeric literals with named constants. The five test methods and their assertions remain behaviorally unchanged.
4. The candidate and genuine caller projects disable source analyzers while compiling the exact shared caller. Their receipts establish reference/candidate binding and execution; they are not analyzer-clean caller-source results. Owner and focused builds retain their separate zero-warning/error analyzer results.
5. `CallerMetadata` renames a shadowed local so the tool compiles and corrects the selected carrier-owned MemberRef count from fourteen to twelve: six constructors and six getters. The two `ToString()` call sites are owned by `System.Object`, so treating them as carrier-owned MemberRefs was incorrect.
6. `CarrierMetadata` targets `net11.0` so the SDK 11 `System.Reflection.MetadataLoadContext` assembly can be resolved from `$(MSBuildToolsPath)`. Its comparison logic is unchanged.
7. The package-caller restore uses explicit source mapping: `RPF.ReachFramework` resolves only from the isolated local package source and `Microsoft.*` framework packages resolve from NuGet.org. This replaces the failed local-only restore without changing the package under test.

The exact preparation-time source identities are in [PINS.md](PINS.md). Any later root correction requires refreshed hashes and fresh dependent receipts.

## Validation and publication rules

The authored fixture contains five focused test methods covering the six constructors, omitted and supplied components, undefined enums, numeric extrema, infinities, NaN, negative-zero bits, all formatting branches, culture-specific number formatting, reference identity, public shape, emitted attributes, and private fields. The two selectors each cover one complete product source with `ranges: null`.

The intended evidence matrix includes strict owner builds and focused execution separately on `net8.0`, `net9.0`, `net10.0`, and `net11.0`; a caller compiled against the pinned WPF 10.0.13 reference assembly; candidate callers for the four standalone actors; independent whole-file line and branch coverage with a coherent negative control; REF, runtime, four standalone, and four packaged metadata actors; and inspection of the final NuGet package.

These are validation requirements, not pass statements. A publishable result must state actual target-by-target counts and identities from final receipts. It must not infer Windows behavior from Linux execution, infer package assets from project declarations, treat the REF assembly as a runtime oracle, or turn a normalized metadata comparison into raw equality.

## Receipt-backed build, test, and coverage results

The final corrected source identities in [PINS.md](PINS.md) are bound directly by the selected-file coverage receipts and the correction manifest. The retained Linux Release logs record these completed results:

| Scope | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | --- | --- | --- | --- |
| Owner build | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| Focused build | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| Focused tests | 5/5 passed, 0 failed, 0 skipped | 5/5 passed, 0 failed, 0 skipped | 5/5 passed, 0 failed, 0 skipped | 5/5 passed, 0 failed, 0 skipped |

The primary focused matrix therefore contains 20 passing executions with no failures or skips. A separate `net10.0` run produced the source-bound Cobertura report.

| Complete selected source | Lines | Branches | Threshold result |
| --- | ---: | ---: | --- |
| `PageMediaSize.cs` | 23/23 (100%) | 6/6 (100%) | Passed |
| `PageResolution.cs` | 24/24 (100%) | 6/6 (100%) | Passed |

The coherent negative was derived from the same positive report by clearing only `PageMediaSize` execution counts. The size selector rejected it at 0/23 lines and 0/6 branches with the expected nonzero exit, while the resolution selector remained unchanged and passed at 24/24 lines and 6/6 branches.

## Caller results

The shared caller compiled once against only the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 `ReachFramework.dll`. It then compiled and executed separately against each standalone `net8.0`, `net9.0`, `net10.0`, and `net11.0` actor. Every run reports the physical identity `ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35` and exercises six constructors, six getters, and two `ToString()` calls.

The corrected caller metadata tool compares twelve owner-qualified carrier MemberRefs: six constructors and six getters. `ToString()` is inherited from `System.Object`, so its call sites are not carrier-owned MemberRefs. All four candidate comparisons pass exact selected equality, and each comparison rejects 48 leaf mutations. The official reference assembly was used only as compile-time declaration authority and was not executed as a runtime oracle.

The same caller was restored against the final local NuGet package through isolated source mapping and built and executed successfully on all four TFMs. Each packaged run reports the matching standalone actor MVID and the same 6/6/2 exercise counts.

## Metadata results

The retained raw actors cover the WPF 10.0.13 REF and win-x64 runtime, four standalone RPF assemblies, and four package assemblies. For both carriers, every standalone and package actor passes the selected public comparison against REF and runtime and the runtime-shape comparison that includes source-backed private field order, type, flags, and attributes.

For `PageMediaSizeName` and `PageQualitativeResolution`, every standalone and package actor passes the decoded enum contract comparison against both pinned REF and runtime authority. The selected views preserve owner-local enum resolution, class auto-layout with no `ClassLayout` row, canonical member and private-field metadata, and absence of emitted `SuppressMessageAttribute`, `NullableAttribute`, and `NullableContextAttribute`. Raw extracts remain retained so target-framework assembly-reference differences are not mistaken for raw image equality.

The metadata harness corrections are themselves retained: `CallerMetadata` uses the exact twelve carrier-owned MemberRefs, and `CarrierMetadata` targets .NET 11 only to resolve the SDK 11 metadata-load-context dependency.

## Package results

The final `RPF.ReachFramework` NuGet archive is 102,129 bytes with SHA-256 `a72384b784a11896a65e86995cb6d6eaeb662a09b5313615ba232b62861a9008`. Its sorted inventory matches the expected 17 paths exactly: four `ReachFramework.dll`/XML target pairs plus nine package-level metadata, README, icon, license, NOTICE, and archive-control assets. Each packaged DLL is byte-identical to its matching final standalone actor.

All four isolated package callers build and execute successfully and report the canonical physical identity. Package inspection and caller execution establish the recorded archive only; they do not establish feed publication, SDK selection, signing trust, or printing services.

## Claim boundary

The retained results establish only the selected managed metadata, direct stored-value behavior, reference identity, observed current-culture formatting, caller compatibility, selected-file coverage, four Linux target executions, and the inspected package contents. They do not establish printer acceptance, discovery or configuration, `PrintTicket` or `PrintCapabilities` behavior in RPF, Print Schema processing, XPS backend behavior, spooler or driver integration, signing, feed or SDK delivery, genuine Windows execution, or whole-owner, whole-package, or whole-WPF parity. Documentation integration, tracking, independent closure, and final bounded disposition remain root work.
