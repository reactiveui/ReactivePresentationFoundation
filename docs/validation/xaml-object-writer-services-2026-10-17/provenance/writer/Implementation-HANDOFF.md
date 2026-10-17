# XamlObjectWriter implementation draft — v197 finish handoff

Status: **DRAFT COMPLETE; HOLD FOR ROOT INTEGRATION AND VERIFICATION.** This is a static implementation handoff, not a parity or build-success claim. The canonical evidence remains `HANDOFF.md`: 200 genuine observations, 110 successful operations and 90 expected API failures. The frozen caller, corpus, metadata and verification rules were not changed.

## Ownership and retained files

The implementation consists of the 16 C# files in `ProductDraft`, including the separately owned, frozen `XamlObjectWriterSettings.cs`. This finishing task reviewed and edited only writer/factory drafts; Settings still has its frozen SHA256 `f3b62bf3a2c2e9741016071bab4b3f0f231f18db46112ec23e9868957169f061`. Its complete contract and settings evidence remain in `Settings-HANDOFF.md`.

`ProductDraft.sha256` pins every source file and the additional line-coordinate integration patch. All paths in that manifest are repository-relative. Verify it from the repository root with `sha256sum -c validation/XamlObjectWriterParity/ProductDraft.sha256` before promotion.

No actual `src` file, project file, product build, test, Git state, network resource, frozen caller or reference binary was modified or executed by this finishing task. Shell inspection, public JSON evidence inspection, source editing and SHA256 inventory were the only operations. No Python, JavaScript editing script, private IL, private runtime state inspection, fixture identifier branch or placeholder exception body was used.

## Implementation organization

- `XamlObjectWriter.cs`, `Frames`, `Nodes` and `Members` hold writer state, disposal guards, persistent Result, object/member transitions, duplicate checks, GetObject and namespace frames.
- `Construction`, `Completion` and `Hooks` handle construction, existing root instances, initialization, protected hooks, settings delegates, object attachment, markup extension values and Close completion.
- `Values` and `Directives` perform conversion, event delegate creation, assignment, name/key directives, collection insertion and dictionary key conversion.
- `Names`, `Services`, `ServiceNames` and `Ambient` provide name scopes and delayed fixups, type/namespace/target/root/destination/URI services, ambient stack queries and child-writer factories.
- `Errors` creates typed writer exceptions and applies captured line coordinates through the required internal helper described below.
- `IXamlObjectWriterFactory` preserves its two public interface methods; it defines no extra public factory surface.

Public/protected signatures, parameter names and visible member flags were statically checked against `records/reference-public-contract.json.gz` from Windows Desktop 10.0.13. Result remains virtual, SchemaContext and seven writing operations override the base, the five lifecycle/assignment hooks remain protected virtual, and the line consumer members implement their interface normally. Explicit public accessors avoid synthesized accessor attributes. Nullable annotations are disabled in every writer/factory draft file to preserve the canonical unannotated contract. The separate metadata agent and root must confirm actual compiled metadata.

## Completion repairs in this finishing task

The previous draft published the completed root before EndInit and AfterEnd even when no fixup required that publication. Canonical `failure.end` and `failure.AfterEnd` preserve the last scalar Result (`alpha`). Root publication now occurs after successful completion, with the earlier publication retained for pending fixup resolution so `graph.unresolved.*` exposes the partially completed root.

Objects first constructed at EndObject now receive BeforeProperties before AfterProperties. This covers empty markup extension objects such as `NullExtension`, while text-initialized strings retain their observed lack of construction callbacks. Other construction paths still invoke BeforeProperties on the first ordinary member.

The source now calls a strongly typed internal line-coordinate helper rather than reflecting over public properties with protected setters.

## Required coordinated integration

Promote the writer/factory/settings files together with the prepared ambient and duplicate-exception prerequisites. Do not redefine `IAmbientProvider`, `AmbientPropertyValue`, `XamlDuplicateMemberException` or `XamlAccessLevel` in this draft. The ambient/access design owns the first two contracts and the external access owner/forwarder recipe; the duplicate design owns its exception.

`XamlException-LineInfo.DRAFT.patch` is a separate, unapplied patch against `src/RPF.System.Xaml/XamlException.cs`. It adds only `internal void SetLineInfo(int lineNumber, int linePosition)`, which assigns the existing coordinate fields. `XamlObjectWriter.Errors.cs` depends on this helper, so promotion without the helper will not compile. It does not add a public/protected member. Root must apply, build and cover these added executable spans along with the promoted writer.

`XamlObjectWriterSettings.AccessLevel` must resolve physically from `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`. Source namespace spelling cannot establish that ownership; actual compiled raw metadata and the System.Xaml forwarder must do so. Preserve the exact 14 settings properties and five handler properties; there is no BeforeBeginInitHandler.

## Known verification risks and boundaries

There has been **no build or execution of this draft**, so compiler/analyzer acceptance and actual metadata equality remain unestablished. Root owns fresh actual product builds and candidate runs, the unweakened 200-row comparison, and the required 98% whole-file executable-line coverage. Do not interpret this handoff or its hashes as satisfying those gates.

Static review cannot establish callback/error/partial-state parity for every path. In particular, root should inspect the failure.after-end and unresolved-reference publication distinction, empty extension callbacks, external FindName ordering, converted dictionary keys, and retrieved collection frames in the first candidate result. Exception messages and recursive typed inner errors must match without message normalization.

The generic implementation remains bounded by its observed behavior. Scenarios outside the canonical corpus that need dedicated review include deferred loaders, schema converter and markup interception attributes, construction using qualified factory method names, custom name-scope boundaries, fixup tokens with unusual name lists, completed ambient objects outside the live stack, and uncommon directive streams. The ambient provider currently searches the active frames for both search policies, since no completed-object ambient history is retained. Unsupported or unobserved scenarios have not been claimed as validated.

No external implementation source was consulted or copied in this finishing task. No third-party guidance source/hash/license snapshot is applicable; the implementation follows retained public metadata, public caller source and genuine public observations.
