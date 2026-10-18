# ValueSource validation — 18 October 2026

**Preparation only. Root build, focused tests, changed-product coverage, installed-main validation and genuine-metadata comparison are PENDING.** No managed program was executed by this documentation follow-up. The [consumer guide](../../value-source.md) describes source-derived behavior and the public construction boundary.

## Proposed implementation and fixture

| Repository-relative file | Scope |
| --- | --- |
| `src/RPF.PresentationFramework/ValueSource.cs` | Entire new public struct: internal construction, five getters, equality and hash |
| `src/RPF.WindowsBase/BaseValueSourceInternal.cs` | New internal `Int16` enum, 12 constants; no executable logic |
| `tests/RPF.Presentation.Tests/ValueSourceTests.cs` | Eight proposed TUnit tests; fixture reflection constructs actual internal state |

Preparation inputs are `/workspace/scratch/value-source-v3045/REVIEW.txt`, its `proposal/` tree and unmodified `authentic/` files. This documentation proposal does not establish that those files are installed in main or bind any compiled output to them.

The intended public surface is the public struct plus 14 declared public property/method rows: five properties, five getters, `Equals(object o)`, `GetHashCode()` and two operators with operands named `vs1` and `vs2`. There is no declared public constructor, typed `Equals`, interface or factory. The normal struct and its members retain non-readonly metadata; `Equals` retains nullable-oblivious reference metadata. These are source/proposal assertions awaiting official metadata comparison.

## Gates awaiting root evidence

| Gate | Status and required boundary |
| --- | --- |
| Strict build with normal repository analyzers | PENDING; retain exact command, source identity, logs and result |
| Focused `ValueSourceTests` | PENDING; eight tests are proposed, not reported passing |
| Whole `ValueSource.cs` coverage | PENDING; root measures all executable lines and branches, including every `Equals` short-circuit branch; minimum 98% for each nonzero denominator |
| `BaseValueSourceInternal.cs` coverage | PENDING instrumentation classification; metadata-only enum, N/A if executable line/branch denominators are zero |
| Genuine WPF 10.0.13 metadata comparison | PENDING; retain genuine input path/package, assembly identity, SHA-256/MVID, comparison scope/tool and raw differences before claiming agreement |
| Installed-main build/tests and source/output binding | PENDING; fixture or proposal success cannot substitute for main evidence |
| Genuine-reference-compiled caller replay | PENDING / no receipt supplied; do not imply one from fixture reflection |
| Genuine Windows WPF execution | Not observed; portable execution or metadata inspection cannot establish it |

Coverage must select the complete new executable product file without excluding accessors or the internal constructor. The internal enum's zero denominators are N/A rather than a fabricated percentage. Tests, reflection helpers, retained full upstream source and the unchanged public `BaseValueSource` enum do not enter the changed-product denominator. No coverage numerator, denominator or pass result is available in this preparation.

The proposed fixture covers zero-initialized state; 12 defined sources with all 16 flag combinations; signed undefined internal values including minimum, maximum, negative and first undefined positive values; each source's 16-by-16 modifier equality pairs and distinct-source comparisons; null/unrelated boxed objects; hash collisions; copies/hash-set behavior; and shape checks for properties, operators, constructor, internal enum, parameter names, nullability and readonly metadata. State creation invokes the actual internal constructor through fixture-only reflection. That establishes a test strategy, not an executed runtime result or public integration path.

## Exact source provenance

Source authority is dotnet/wpf v10.0.13 at immutable commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). The full original files and MIT license remain unmodified in `/workspace/scratch/value-source-v3045/authentic/`. Their hashes below were rechecked with read-only `sha256sum` during documentation preparation.

| Retained original | SHA-256 |
| --- | --- |
| `DependencyPropertyHelper.cs` | `6e375d2b354484432d6689eb18eaa0f4dda13dccc1a109824b60c3300c164bc9` |
| `EffectiveValueEntry.cs` | `e0d867f6dc6d8de413e4bf1f7ad4ced36f87b7883554b57158d8b8dcb16b0d89` |
| `LICENSE.TXT` | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

[`DependencyPropertyHelper.cs`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/DependencyPropertyHelper.cs#L51) supplies `ValueSource`, including the constructor, fields, five properties and comparison/hash bodies (lines 51–156). [`EffectiveValueEntry.cs`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/EffectiveValueEntry.cs#L613) supplies the internal enum. Retaining the full first file preserves provenance; its public `BaseValueSource` and `DependencyPropertyHelper` declarations are not additional implemented scope.

The producer review identifies the recovery archive `/workspace/scratch/genuine-source-recovery-v3035/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.tar.gz` with SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. That archive identity is inherited from the producer review, not independently rehashed here. Product sources retain .NET Foundation MIT attribution alongside repository attribution. Root must retain the original files, license and source identities in its final durable evidence location; this proposal does not claim a sealed archive.

Source review does not replace genuine reference metadata. No selected PresentationFramework metadata input identity or completed raw comparison was supplied for this slice; those details remain PENDING rather than borrowing another API's receipt. Likewise, the internal WindowsBase enum is a source-fidelity detail, not part of a public-reference comparison result.

## Behavior and integration limits

Equality ignores `IsCurrent`, while hashing uses only `BaseValueSource`. These deliberate source behaviors must survive validation. Undefined signed internal values retain the source cast's sign extension; the tests do not make those values a public input API.

This slice adds no public factory, `DependencyPropertyHelper` or `GetValueSource`; no real dependency-object/property source query is exercised. Dependency-store precedence, expression evaluation, animation/coercion/current-value integration and native Windows execution remain outside scope. Build/tests, exact metadata and measured coverage must each receive their own actual receipt before any acceptance wording replaces PENDING.
