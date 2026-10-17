# Manipulation pivot isolated implementation draft (V410)

Source-only product draft for the frozen three-type, 18-member-row public cohort in `validation/ManipulationPivotScopeV401`. This directory does not modify `src`, wire any source into a project, implement a manipulation processor, or claim accepted parity or measured coverage. No build, test, runtime probe, PE inspection, Git command, Python, or Node operation was performed to prepare this draft.

## Canonical public contract

`reference-declarations.jsonl` is an unchanged copy of the three frozen canonical rows in `validation/ManipulationPivotScopeV401/Guidance/reference-declarations.jsonl`, ultimately from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`. Frozen owner: `System.Windows.Input.Manipulations`, version `10.0.0.0`, reference assembly MVID `c4eb0d5c-5d47-4445-86f6-fef64862042f`.

| Type | Exact scope | Public/protected member rows |
| --- | --- | ---: |
| `ManipulationParameters2D` | Public abstract, non-sealed class; base `System.Object`; internal parameterless constructor; no public/protected constructor or members | 0 |
| `ManipulationPivot2D` | Public sealed class deriving `ManipulationParameters2D`; implicit public parameterless constructor; public read/write `Single` properties `X`, `Y`, `Radius` | 10 |
| `Manipulations2D` | Public `[Flags]` enum, underlying `Int32`; `value__` plus seven named constants | 8 |

The pivot's ten rows are its constructor, six property accessors, and three property rows. The enum values are `None=0`, `TranslateX=1`, `TranslateY=2`, `Translate=3`, `Scale=4`, `Rotate=8`, and `All=15`. Their retained little-endian constant blobs are `00000000`, `01000000`, `02000000`, `03000000`, `04000000`, `08000000`, and `0F000000`, respectively. The class declarations preserve `BeforeFieldInit`; no extra public methods, interfaces, generic parameters, or test hooks are introduced.

## Behavior and integration boundary

All three pivot fields start as `float.NaN`. X/Y accept all finite values and NaN, and reject either infinity. Radius accepts NaN and finite values greater than or equal to `1.0F`; it rejects either infinity and every finite value below one. Validation occurs before assignment, so failures preserve the previous value. Accepted values are assigned directly, retaining signed zero and the assigned NaN payload bits without normalization.

The adapted finite-or-NaN predicate and radius predicate retain the pinned guidance's short-circuit decisions. Rejections throw `ArgumentOutOfRangeException` with `ParamName="value"`, the rejected boxed `Single` as `ActualValue`, and the retained English resource message: `Value of X must be finite or NaN.`, `Value of Y must be finite or NaN.`, or `Value of Radius must be either NaN, or a finite value greater than or equal to 1.` The runtime supplies its standard parameter and actual-value suffixes. These are the reachable property-name exception paths from the pinned source; unused generic exception machinery and localized resources are not added.

The internal constructor on the abstract base prevents external subclass construction. The processor-dependent internal abstract `Set(ManipulationProcessor2D)`, pivot override, and `HasPosition` property are deliberately absent until a real processor consumer is implemented. The guidance's internal `Manipulations2DUtil` helpers are also outside this public cohort. There is no fake processor, stub consumer, or test-only API. This draft establishes public pivot and enum scope only, with no processor behavior claim.

## Coverage gate

Acceptance requires at least 98% line coverage **and** 98% branch coverage over the whole of every newly compiled implementation file, including the base constructor, pivot initializers/accessors, and both private validation helpers. No compiled lines, members, or files may be excluded from either denominator. The enum contains no executable branches. No coverage result is claimed here.

All included executable paths are reachable through ordinary public construction and property access. A future public test matrix must include defaults; X/Y finite values, both zero signs, NaN payloads, and both infinities; Radius NaN, one, values above one, immediately below one, signed zeros, negative values, and both infinities; rejection exception details; and preservation of stored bits after both successful and failed assignments. NaN, finite, and infinite coordinate assignments exercise both outcomes of the finite-or-NaN short circuit; NaN, infinite, undersized finite, and accepted finite radius assignments exercise every radius decision. This matrix describes required evidence and does not substitute for running it.

## License and provenance

Each C# draft retains the .NET Foundation MIT notice and follows the existing `src/RPF.Input.Manipulations` header and file-scoped namespace style. `DOTNET-WPF-LICENSE.txt` is copied unchanged from the retained V401 guidance license; `NOTICE.txt` identifies the adapted source and resource paths.

The upstream pinned source archive is WPF v10.0.0, SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`. Unmodified guidance, individual upstream file hashes, and scope rationale remain in `validation/ManipulationPivotScopeV401/README.md` and its `Guidance` directory. `SHA256SUMS` hashes every file in this draft directory other than the manifest itself; paths are relative to this directory.
