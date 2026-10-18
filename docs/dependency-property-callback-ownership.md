# Dependency-property defaults and callback ownership

See the [consumer metadata guide](dependency-property-consumer-metadata.md) for inherited formatting, content DataContext and ToolTip binding defaults that depend on this registration contract.

Ordinary dependency-property registration keeps supplied callbacks on the original owner's metadata. An unrelated type added with `AddOwner` receives the property's default value without inheriting those original-owner callbacks. Attached-property registration instead keeps supplied metadata as the property-wide default, including its callbacks and coercer.

The integrated source matches candidate v2088, exercised in frozen recovery-v2094. The [validation record](validation/dependency-property-callback-ownership-2026-10-18/README.md) identifies the focused runs, genuine-reference caller, measured coverage, retained differences and source-only evidence.

## Choosing registration metadata

| Registration | `DefaultMetadata` | Supplied metadata application |
| --- | --- | --- |
| `Register` | Fresh plain metadata containing the explicit or generated default; no owner callback or coercer. | Original-owner override: virtual `Merge` followed by `OnApply` with the original owner type. |
| `RegisterReadOnly` | The same callback-free global default. | Original-owner override, including when metadata is omitted; the issued key remains the authority. |
| `RegisterAttached` | The supplied metadata, or fresh metadata when omitted. | Global application: `OnApply` receives a null target. |
| `RegisterAttachedReadOnly` | The same property-wide attached metadata. | Global application with a null target; the issued key remains the authority. |

Explicit defaults are preserved, including an explicit null for a reference type. An unspecified default becomes the value type's generated default or null for a reference type. Ordinary registration copies the explicit default into the separate global metadata; it does not copy callbacks, coercion or derived metadata behavior there.

Use `GetMetadata(runtimeType)` when the owner's effective metadata matters. For ordinary registration with supplied metadata, the original owner's metadata and `DefaultMetadata` are different objects. For attached registration they are the same object until a type-specific override is supplied. Ordinary `Register` with omitted metadata has no separate original-owner override; ordinary `RegisterReadOnly` with omitted metadata does.

## Adding owners and merging metadata

`AddOwner(type)` and `AddOwner(type, null)` publish a name alias without creating a metadata entry. Lookup still follows the actual CLR base chain. A type derived from the original owner can therefore inherit the original callbacks, while an unrelated ordinary owner falls back to the callback-free global default. Null metadata is also permitted for a read-only property's owner alias.

`AddOwner(type, metadata)` uses the normal override path and the metadata's virtual `Merge` method. Its base is the nearest metadata resolved for `type.BaseType`, including a metadata override on a base that has no registered owner name. The usual `PropertyMetadata.Merge` inherits an unspecified default and absent coercer, and places base property-change callbacks before newly supplied callbacks. An override of `Merge` remains responsible for its own behavior.

For an ordinary property with callback `original`, changing a value on an unrelated null-metadata owner invokes no `original` callback. Supplying callback `additional` for that unrelated owner invokes `additional`. Adding a derived owner below metadata with callback `base` invokes `base` before `additional`. With attached registration, the property-wide callback participates in unrelated owners' inherited or merged metadata too.

Read-only metadata overrides still require the original property's authorization key. Adding a name alias supplies no new key or write authority. Successful metadata publication clears the resolved-metadata cache so earlier lookups do not hide the new override.

## RPF validation and publication timing

Callback/default ownership and the virtual merge path follow the pinned WPF source shape. RPF retains its existing validation, publication and read-only key timing:

- RPF applies metadata by calling `OnApply`, validating the resulting default, then sealing it. Defaults changed by `OnApply` are validated before publication.
- For ordinary registration with supplied metadata, RPF first applies and seals the fresh global default, then merges and applies the owner's metadata. The validator/application trace is global validation, owner `OnApply`, then final owner-default validation. Attached registration retains `OnApply` followed by validation.
- The read-only identity and key exist before any user `OnApply` callback, so `ReadOnly` is already true during application.
- Owner metadata is published after successful merge/application. New registration names and the registration inventory are published after all metadata application succeeds. A failing registration does not publish its name or inventory entry.

Canonical WPF validates registration defaults before property construction, seals metadata without the RPF post-`OnApply` validation step, and publishes registration and override state earlier. Its read-only key assignment also occurs at different points. This implementation intentionally retains the RPF guarantees above; validation callback counts, callback reentry visibility and failure side effects are not source-exact WPF parity.

During an original owner's `OnApply`, RPF lookup can observe the sealed global default before the owner override is published. An initial ordinary global-default validation failure happens before owner application and leaves the supplied owner metadata untouched. A later owner-application or final-validation failure leaves that metadata unsealed and keeps the failed registration private. The focused checks cover both failure boundaries and successful retry.

## Verification and limits

The isolated Linux .NET 10.0.13 plain run passed 36 cases: 35 behavior cases and one actor-closure case checking eight physical assemblies in the actual default load context. The covered behavior run passed the same 35 cases, with 46/46 executable lines and 28/28 branches covered across ten complete changed methods, both 100%. After instrumentation restoration, the separate actor-closure check passed once more. These focused results apply to the frozen cohort whose changed source is byte-identical to the integrated source; they do not establish a whole-suite result.

The checks include real effective-value changes, exact virtual merge bases, callback ordering, default/coercer inheritance, unrelated and derived owners, metadata-only bases, cache priming, all four registration families and read-only application failures. Six-module source/PDB proof verifies 1,140 documents. Strict product and focused-fixture builds completed with zero warnings and errors. Exact public/protected metadata comparison against the earlier RPF v1988 baseline passed with 1,261 rejected leaf mutations and 589 rejected cardinality mutations; this establishes preservation of that baseline, not equality to official WPF.

A frozen consumer compiled against the four byte-pinned genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies passed 135 checks when dispatched on the eight verified RPF actor assemblies in an isolated load context. Separate closure controls require all eight physical inputs and reject fifteen copied defective closures. The [public replay fixture](../validation/DependencyPropertyCallbackOwnershipParityV2083/README.md) retains the focused and official-caller sources. Genuine-reference compilation followed by RPF execution does not establish Microsoft WPF runtime behavior.

RPF's existing acceptance of a CLR root metadata target uses the global default when no CLR base exists. Canonical WPF rejects non-`DependencyObject` override targets; that existing RPF extension is not claimed as WPF support. Runtime-derived metadata compatibility checks, lazy owner initialization and same-type recursive override transactions remain outside this change. No official Windows WPF runtime replay, full metadata-engine parity, binding/style-system certification or cross-platform runtime acceptance is established.

See also the [name registry](dependency-property-name-registry.md), [property callback contracts](property-callback-contracts.md), and [framework metadata](framework-property-metadata.md).
