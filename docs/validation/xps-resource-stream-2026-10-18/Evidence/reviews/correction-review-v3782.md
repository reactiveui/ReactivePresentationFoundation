# XpsResourceStream correction review v3782

## Decision

**ACCEPT the integrated source and fixture corrections for root build/test/metadata/coverage verification.** No corrected source or fixture overlay is required.

This is a static review. It did not invoke Git, build or test, execute managed code, use Python or the network, or edit the live repository.

## Exact integrated identities

| Repository path | Bytes | SHA-256 |
| --- | ---: | --- |
| `src/RPF.ReachFramework/XpsResourceStream.cs` | 2,399 | `416a5b4034e916e5f0083f65101e0b308b98c3b0668998729cf0e513034ac1ec` |
| `validation/ReachXpsResourceStreamParityV3757/Contracts.cs` | 10,436 | `ce42259b847aba55a36192f0d6d19ccdc9414fc07c8acdaf3f452400b98b44bf` |
| `validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj` | 464 | `3567963ddefea4872b3a5430e391be141c7b9f2d28d3813df117de4386bec6fc` |
| `validation/ReachXpsResourceStreamParityV3757/Guidance/INPUTS.sha256` | 3,346 | `aff72610c57dd1a9ee382891f8f5bb5acb66fe1b592ea33736ace6eecb0eea86` |
| `validation/ReachXpsResourceStreamParityV3757/Guidance/LICENSE.TXT` | 1,115 | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| `validation/ReachXpsResourceStreamParityV3757/Guidance/ReachFramework.ref.excerpt.txt` | 334 | `4425c5c8ef65af8757c81452eb680193cd41f620d43b4c5085a1c00fc325b725` |
| `validation/ReachXpsResourceStreamParityV3757/Guidance/XpsPackagingPolicy.excerpt.cs` | 2,122 | `2aeb718dd37f1eb29cfd297296706bae55340fce76f806f6b8fe77717cb8e847` |
| `validation/ReachXpsResourceStreamParityV3757/coverage-scope.json` | 99 | `f96c98c45c731c381397341a34601559f2e218f4e97889dfad912f92c39eccb1` |
| `validation/ReachXpsResourceStreamParityV3757/coverage-settings.xml` | 178 | `c53240845a1afebbfa2c6130558b1d759be1915cc1bd67fee9b16e4d1d7a56d7` |

## Byte-exact delta proof

The accepted v3757 production source is 2,271 bytes and SHA-256 `aad531071beb59abc183803111028ae68cd55c04633ca67744e230db14632fcc`. The integrated source differs by exactly this one 128-byte line after the accepted CA1001 suppression:

```csharp
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The public WPF type name is canonical.")]
```

Deleting that line from the integrated source yields SHA-256 `aad531071beb59abc183803111028ae68cd55c04633ca67744e230db14632fcc` and `cmp` equality with the accepted source. There are no other byte changes.

The accepted v3757 validation project is 422 bytes and SHA-256 `2af4cc931b3fe52a64c2628fcb7fe1823846e0960406a2256b4c925df488c987`. The integrated project differs by exactly this one 42-byte line at the start of its existing `ItemGroup`:

```xml
    <Compile Remove="Guidance/**/*.cs" />
```

Deleting that line from the integrated project yields SHA-256 `2af4cc931b3fe52a64c2628fcb7fe1823846e0960406a2256b4c925df488c987` and `cmp` equality with the accepted project.

The accepted `Contracts.cs` is 9,666 bytes and SHA-256 `b5d7f3f5ba75135b98586a79103cc239b3df633e46fc108e6a5a812ebd3224cb`. The 10,436-byte integrated test adds five documented private byte constants, substitutes them for the same literals `1` through `5`, and rewrites `Require` from `if (!condition) { throw ...; }` to the equivalent `if (condition) { return; } throw ...;` form. No assertion, tested input, expected result, reflection query, product call, or test count changes. The two retained excerpts and `INPUTS.sha256` remain byte-identical to the accepted v3757 authority.

## Source correction findings

CA1711 is reported on the canonical public type name because `XpsResourceStream` ends in `Stream` without deriving from `System.IO.Stream`. A class-level `SuppressMessage("Naming", "CA1711", ...)` is the narrow source suppression for that diagnostic. The check ID, target and justification are correct, and neighboring ReachFramework canonical types use the same fully-qualified source-level pattern.

`SuppressMessageAttribute` is conditional on `CODE_ANALYSIS`. No repository `.props`, `.targets`, `.csproj` or `.rsp` file defines `CODE_ANALYSIS`; the owner project and its imported root/source configuration also contain no such definition. Therefore, under the reviewed repository configuration, both class-level suppressions and the constructor/accessor suppressions are available to analyzers but are omitted from emitted metadata. The existing focused metadata test still rejects any emitted type, constructor, property, accessor, return, parameter or field custom attribute. An external build that explicitly defines `CODE_ANALYSIS` would intentionally violate that metadata expectation and is outside this repository-default conclusion.

The new attribute has no executable statement or branch. With `CODE_ANALYSIS` absent it cannot change owner, namespace, type flags, base type, interfaces, constructor/property/method signatures, parameter names or flags, nullable-oblivious annotations, the two private mutable fields, assignment order, stream ownership, or behavior. It therefore preserves the accepted WPF public and private shape and the fixture's six-statement coverage expectation.

## Fixture correction findings

The retained `Guidance/XpsPackagingPolicy.excerpt.cs` is intentionally the exact first 95 text lines of the authority and ends before the namespace-closing brace. Its hash is unchanged and it is not a compilable translation unit. SDK default compile inclusion would select it and produce CS1513.

`<Compile Remove="Guidance/**/*.cs" />` is evaluated in the validation project, removes that excerpt (and only C# files beneath this fixture's `Guidance` tree) from `Compile`, and leaves `Contracts.cs` as the only authored test source. It does not disable default compile items globally, exclude product source, alter the project reference, weaken analyzers for compiled code, or change coverage collection. Keeping all authority material below `Guidance` makes this glob an appropriate isolation boundary. The excerpt remains byte-exact on disk for provenance review.

The later `Contracts.cs` cleanup is also acceptable. The constants are private test-only compile-time fields; each collection expression and `WriteByte` receives the same byte value as before. The early-return form of `Require` throws exactly when its condition is false, preserving every failure path and message. It introduces no product sequence point, so the six-statement product coverage expectation and zero authored product-branch expectation are unchanged.

## Remaining concerns and documentation follow-up

There is no additional source or analyzer correction indicated by static inspection. Root still owes the strict four-target owner builds, focused execution, measured whole-file coverage, and fresh REF/runtime/final-candidate metadata comparison required by the dossier.

The historical v3763 and v3776 review records accurately describe the proposal they reviewed and should remain immutable. Active documentation must not continue to present their original hashes as the final integrated identities:

- `docs/validation/xps-resource-stream-2026-10-18/README.md` still says to copy the three accepted files without content changes and lists the original source/test/project hashes. Amend it to distinguish the historical accepted inputs from the reviewed root corrections and to record the final hashes above.
- `docs/validation/xps-resource-stream-2026-10-18/ROOT-RESULTS.md` remains correctly pending; root should bind its eventual results to source hash `416a5b...`, test hash `ce4225...`, and project hash `356796...` (or re-review any later bytes).
- `docs/xps-resource-stream.md` correctly remains explicit that root verification is pending.
- `src/RPF.ReachFramework/README.md`, `RPF.ReachFramework.csproj` package description, and `NOTICE.txt` do not yet mention `XpsResourceStream`; update those before package-level/documentation acceptance so the package scope and upstream-source attribution are accurate.

No documentation overlay is supplied because root evidence and the final admission state are still pending; updating the active dossier now with invented results would be incorrect. The exact identity and wording corrections above are ready to apply when root closes the ledger.
