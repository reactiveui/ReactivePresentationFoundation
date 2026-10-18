# KeyTip accessed carrier actual results

Root accepted this bounded carrier/delegate cohort on 18 October 2026. Evidence is retained under [`Evidence/root-v3803`](Evidence/root-v3803/); its 109-file manifest has SHA-256 `7756eeb648b32059bbad53b14bf735007bc08de5680f58994f4838f34a203e93`.

## Bound cohort

| Input | SHA-256 |
| --- | --- |
| `src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` | `2ae96122404dbd56b031a476f310a6e7d3a55a17a0fd2df455cb579e040f3f81` |
| `src/RPF.Ribbon/RPF.Ribbon.csproj` | `a31de3190b1687f674248a8737e682a2327decab0cab243f68c407aff6229020` |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/Contracts.cs` | `1ea75c7c988c6c154f2507331dde0b2ebe301ee884b878ca1b0edb7fad2d05f4` |
| Focused project | `9bdbc5a565a08427e0cface133cf3228800efe07ecfa6ea875c137223425caa5` |
| Coverage scope | `7d8159da62872e3f8bae1cd3ad9b3c9a19c451bab811d33bf643842e8976c1be` |
| Coverage settings | `377f388e72a393bf4deaad3f362d00100c06822a1599f870e5073b998b71ffbf` |

The owner project has one direct RPF project edge, to `RPF.PresentationCore`; `RPF.WindowsBase` remains transitive. The final package contains all four target assets and declares `RPF.PresentationCore` in every dependency group. Its normal external `ReactiveUI.Primitives` dependency is also present through the resolved presentation dependency graph.

## Strict builds and actor identity

All builds used Release, warnings as errors, analyzers, one MSBuild worker, no shared compiler, and SHA-256 checksums.

| TFM | Exit | Warnings/errors | DLL SHA-256 | MVID |
| --- | ---: | --- | --- | --- |
| `net8.0` | 0 | 0 / 0 | `82fab9e4b0a184e6a56ba73db1c0a55435f2202ca95d934c9689f70d5c3a2ff2` | `18bbf884-874e-4a35-845b-87de46b4cb3d` |
| `net9.0` | 0 | 0 / 0 | `e8cb3cc08e6d99d05adbb7ede79bb05da61c6f40d67598cd18ac75fa044f30f6` | `bedd96d9-b18b-4b4b-972e-e0aeea96d9e3` |
| `net10.0` | 0 | 0 / 0 | `97446bf8303da542ed582cebf79eee60b444dd85885ca6e7dea04b14d07da4f4` | `710011ac-a793-47af-8c59-013f13845c4b` |
| `net11.0` | 0 | 0 / 0 | `4e85939f357176d0f6d008d89428868521f7f1281dd4f256bb33b452e6facee2` | `44a06784-e7cf-438d-9825-41a5c11aea4c` |

Every actor reports `System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089`. The retained package run passed with zero warnings and errors; package SHA-256 is `446dbb96e0f0f58ba965e0456c94ebae07adf338642dcc42bf6ac17a42510114`. Its embedded `README.md` is byte-identical to the bound owner documentation (`888b1fabfd65ff23a81e7c257fd1af2290bed3a7dd4655e0629b25a9b2a36508`) and describes the KeyTip surface and direct `RPF.PresentationCore` dependency.

## Focused behavior and coverage

The focused executable ran on Microsoft.NETCore.App 10.0.13 and discovered exactly four tests: 4 passed, 0 failed, 0 skipped. They cover construction and independent nullable storage; sender and payload identity; null sender; multicast order; handler exception identity; wrong and null delegate failure; runtime class, property, field and accessor shape; and all generated delegate methods.

Changed-code coverage passed the 98% gate with **5/5 executable lines (100%)** and **0/0 branches (N/A)** for the complete product file. Pre- and post-collection DLL/PDB hashes are identical, proving the collector did not leave the product instrumented.

## Metadata result

The actors are pinned as follows:

| Actor | SHA-256 |
| --- | --- |
| Genuine WPF 10.0.13 REF | `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448` |
| Genuine WPF 10.0.13 runtime | `985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611` |
| Candidate implementation | `97446bf8303da542ed582cebf79eee60b444dd85885ca6e7dea04b14d07da4f4` |
| Candidate reference output | `e35ce66e657d0dc615c50cdfd184c4fe09722fe3d296bbcfce9b6b3606463ace` |

`KeyTipAccessedEventHandler` is raw-equal to both genuine actors across the full declared public/protected contract. `KeyTipAccessedEventArgs` is raw-equal to genuine runtime across that contract. The runtime comparator rejected 157 leaf and 88 cardinality mutations for the class; delegate comparisons rejected 159 leaf and 76 cardinality mutations.

The class comparison against official REF intentionally remains raw-unequal. Official REF omits `CompilerGeneratedAttribute` from `get_TargetKeyTipScope` and `set_TargetKeyTipScope`; candidate reference output, candidate implementation, and genuine runtime retain those two canonical accessor attributes. The raw diff is preserved. A diagnostic C# gate removed exactly those two distinct attributes, represented in four duplicated method/property views, and then obtained equality with no other difference. This is a reference projection difference, not a public API signature difference.

The focused runtime-shape test separately requires the private `<TargetKeyTipScope>k__BackingField`, its `DependencyObject` type, private flags, nullable-oblivious state and sole `CompilerGeneratedAttribute`. Evaluated Release constants are `TRACE;RELEASE`, so source analyzer suppressions are not emitted; the tests also reject emitted attributes on the public constructor and contract rows.

## Disposition and limits

The accepted claim covers managed construction, mutable reference storage, typed routed-event dispatch, the delegate contract, target-framework builds, package ownership/dependency shape, and the recorded metadata and coverage gates. It does not cover `KeyTipService`, attached-event registration, event production or routing, Ribbon controls, layout/rendering, keyboard/focus behavior, native integration, or genuine Windows UI execution.

The original v3743 explicit-field proposal remains rejected. The independent dependency and suppression review is retained at [`Evidence/root-v3803/reviews/DEPENDENCY-REVIEW.md`](Evidence/root-v3803/reviews/DEPENDENCY-REVIEW.md).
