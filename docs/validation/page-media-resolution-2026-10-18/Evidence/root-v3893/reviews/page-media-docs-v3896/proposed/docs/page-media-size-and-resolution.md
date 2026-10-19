# Page media size and page resolution values

`System.Printing.PageMediaSize` and `System.Printing.PageResolution` are sealed reference types in the `RPF.ReachFramework` package and the physical `ReachFramework` assembly. They carry managed print-setting values; constructing or reading them does not contact a printer or invoke a Windows printing service.

## Page media sizes

Media dimensions use device-independent units of 1/96 inch. For example, 8.5 inches is `8.5 * 96` units.

```csharp
using System.Printing;

var named = new PageMediaSize(PageMediaSizeName.ISOA4);
// named.PageMediaSizeName == PageMediaSizeName.ISOA4
// named.Width is null; named.Height is null

var customLetter = new PageMediaSize(
    width: 8.5 * 96,
    height: 11 * 96);
// customLetter.PageMediaSizeName is null
// customLetter.Width == 816; customLetter.Height == 1056

var namedAndMeasured = new PageMediaSize(
    PageMediaSizeName.NorthAmericaLetter,
    width: 8.5 * 96,
    height: 11 * 96);
```

| Constructor | `PageMediaSizeName` | `Width` | `Height` |
| --- | --- | --- | --- |
| `PageMediaSize(mediaSizeName)` | supplied value | `null` | `null` |
| `PageMediaSize(width, height)` | `null` | supplied value | supplied value |
| `PageMediaSize(mediaSizeName, width, height)` | supplied value | supplied value | supplied value |

`Width` and `Height` are nullable `double` properties. A `null` component means the selected constructor did not supply it; it does not mean zero.

## Page resolutions

Numeric resolution components are dots per inch (DPI). The qualitative value is a label such as `Draft`, `Normal`, or `High`.

```csharp
using System.Printing;

var numeric = new PageResolution(resolutionX: 600, resolutionY: 600);
// numeric.X == 600; numeric.Y == 600
// numeric.QualitativeResolution is null

var qualitative = new PageResolution(PageQualitativeResolution.Draft);
// qualitative.X is null; qualitative.Y is null
// qualitative.QualitativeResolution == PageQualitativeResolution.Draft

var complete = new PageResolution(
    resolutionX: 1200,
    resolutionY: 1200,
    qualitative: PageQualitativeResolution.High);
```

| Constructor | `X` | `Y` | `QualitativeResolution` |
| --- | --- | --- | --- |
| `PageResolution(resolutionX, resolutionY)` | supplied value | supplied value | `null` |
| `PageResolution(qualitative)` | `null` | `null` | supplied value |
| `PageResolution(resolutionX, resolutionY, qualitative)` | supplied value | supplied value | supplied value |

## The carriers do not validate values

The six constructors assign their arguments directly. They do not clamp, normalize, infer, validate, or add an explicit throw path. They therefore retain undefined enum values, zero and negative numeric values, signed integer extrema, floating-point extrema, infinities, NaN, and the bit pattern of negative zero.

This behavior matches the pinned WPF 10.0.13 carrier implementation. WPF applies separate validation when a carrier is assigned to `PrintTicket.PageMediaSize` or `PrintTicket.PageResolution`: the setter requires either the enum component or both numeric components, rejects enum values outside the supported range, and rejects supplied numeric components that are not positive. RPF does not provide those `PrintTicket` setters, `PrintCapabilities`, or a platform printing pipeline. Applications must validate values at their own consuming boundary.

## Text form

The exact diagnostic forms are:

```text
name (width x height)
x x y (QualitativeResolution: value)
```

The first form belongs to `PageMediaSize`; the second belongs to `PageResolution`. Every omitted component is rendered as the case-sensitive literal `Null`. Supplied numeric components use `CultureInfo.CurrentCulture`, so decimal separators and negative signs can vary with the current culture. Typical results include:

```text
ISOA4 (Null x Null)
Null (816 x 1056)
600 x 600 (QualitativeResolution: Null)
Null x Null (QualitativeResolution: Draft)
```

The text is intended for diagnostics and is not a stable serialization format.

## Equality and public mutability

The six public properties have getters only. The classes do not override `Equals(object)` or `GetHashCode()` and define no equality operators, so equality and hashing use `System.Object` reference identity. Two separately constructed objects with equal components remain different objects.

The private storage fields are mutable in metadata to match the pinned WPF implementation. Consumers receive no setter or mutation API.

## Retained managed evidence

The corrected sources and focused fixture have receipt-backed Linux Release results on `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The owner and focused project build succeeded for each target with 0 warnings and 0 errors. Each target discovered and passed the same five focused tests, for 20 primary test executions with no failures or skips.

A source-bound `net10.0` coverage run reports 23/23 executable lines and 6/6 branches for the complete `PageMediaSize.cs` file, and 24/24 executable lines and 6/6 branches for the complete `PageResolution.cs` file. A coherent negative derived from that positive report clears only the `PageMediaSize` counts: the media-size gate fails at 0/23 lines and 0/6 branches, while the resolution control remains 24/24 lines and 6/6 branches.

The typed caller compiled once against the pinned WPF 10.0.13 reference assembly and separately against each of the four RPF source actors. All four RPF callers executed successfully. Their twelve carrier-owned constructor/getter MemberRefs match the official compile exactly; the two `ToString()` calls dispatch through `System.Object` and are outside that carrier-owned set. Four package-resolved callers also executed successfully.

Raw metadata was retained for WPF REF/runtime, the four standalone actors, and the four package actors. All carrier public/runtime selected-view comparisons and dependent-enum comparisons passed, including private-field order and emitted-attribute checks. The final 102,129-byte NuGet package has SHA-256 `a72384b784a11896a65e86995cb6d6eaeb662a09b5313615ba232b62861a9008`, contains the exact expected 17 paths, and carries DLLs byte-identical to the standalone actor for each target.

These receipts support the managed behavior, selected metadata, caller compatibility, and inspected package described above. Documentation integration, durable tracking, independent closure, and Windows execution remain separate from these results.

## Portability boundary

The portable contract covers managed construction, stored values, getters, reference identity, and current-culture formatting. It does not discover, open, query, or configure printers; determine device capabilities; parse, validate, merge, or emit Print Schema XML or a `PrintTicket`; package or serialize XPS; submit work to a spooler or driver; sign output; or perform native Windows work.

The owner project declares `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Declared targets describe the build surface; they are not proof that a particular validation run passed on all four targets. The [dated validation record](validation/page-media-resolution-2026-10-18/README.md) pins the managed contract, source authority, preparation corrections, evidence boundary, and result-claim rules. Linux source inspection and portable execution cannot establish Windows printing behavior or whole-WPF compatibility.
