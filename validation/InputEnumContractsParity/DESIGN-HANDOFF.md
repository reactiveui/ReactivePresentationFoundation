# Input enum contract cohort handoff

## Result and limits

The worker prepared one cohesive cohort of 21 input enum declarations, a cloned metadata engine with an immutable scope, a canonical metadata snapshot, source/input hashes, and negative controls. Only `validation/InputEnumContractsParity` was created or modified. No actual product source, product build, regression test, Git operation, network access, Microsoft execution, or Microsoft method-body/private-IL inspection was used.

The isolated metadata helper was built and run. Draft product declarations were not compiled. These records do not establish completion of the requested closest-to-100% API baseline or +98% executable coverage target. Root must independently integrate, build, and inspect exact actual product PE/PDB bytes before a declaration-only coverage N/A claim is justified.

## Canonical declarations

Canonical reference: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll`, SHA256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`.

Canonical JSON SHA256: `aad6085db2fb30159039faadd02c760fc70fcdd260e4398ae84bdc103f67339a`.

Scope SHA256: `2331aa50df46919bc35fe02ea92e7b541662b51c3819e4c3eb933fd9cc2ce109`.

Declared canonical assembly identity: `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`, assembly flags `1`, content type `0`. The gate compares all these identity components, including raw external AssemblyRef identities.

| Enum | Underlying type | Public field rows including `value__` | Flags |
| --- | --- | ---: | --- |
| CaptureMode | Int32 | 4 | |
| CursorType | Int32 | 29 | |
| ImeConversionModeValues | Int32 | 12 | Yes |
| ImeSentenceModeValues | Int32 | 8 | Yes |
| InputMethodState | Int32 | 4 | |
| InputMode | Int32 | 3 | |
| InputScopeNameValue | Int32 | 53 | |
| InputType | Int32 | 7 | |
| KeyStates | Byte | 4 | Yes |
| ManipulationModes | Int32 | 8 | Yes |
| MouseButton | Int32 | 6 | |
| MouseButtonState | Int32 | 3 | |
| RestoreFocusMode | Int32 | 3 | |
| SpeechMode | Int32 | 4 | |
| StylusButtonState | Int32 | 3 | |
| StylusPointPropertyUnit | Int32 | 9 | |
| SystemGesture | Int32 | 12 | |
| TabletDeviceType | Int32 | 3 | |
| TabletHardwareCapabilities | Int32 | 7 | Yes |
| TextCompositionAutoComplete | Int32 | 3 | |
| TouchAction | Int32 | 4 | |

Totals: 21 types, 189 public field rows, 168 literals, zero declared constructors/methods/properties/events. The five Flags attributes are the only canonical type custom attributes; no public field custom attributes occur. All numeric values are explicitly written in the drafts, including negative InputScopeNameValue members, `DoNotCare = -2147483648`, `TwoFingerTap = 4352`, and `SupportsPressure = 1073741824`. No convenience aliases or inferred behaviors were added.

The current-source audit reads all 923 non-generated `src/**/*.cs` files and finds no declarations with any scoped name. Its exact source checksum manifest is `records/source-files-before.sha256`. This audit establishes absence in the captured current source and does not depend on an older inventory. Any later root source changes require a fresh actual inventory.

## Engine integrity and controls

`records/engine-preservation.json` proves byte-identical retained sections from `validation/XamlConcreteReaderMetadata/Program.cs`: the complete MappingReader/SignatureProvider engine, assembly-qualified type/attribute/constant/nullability helpers, owner rewriting/order normalization/recursive comparator, and mutation-path locator. The original row extraction is byte-identical after removing the one explicit enum underlying-type property. All original code remains untouched.

Intentional clone changes are the one immutable enum inventory, scope and canonical hash guards, enum shape/count checks, the underlying-type property, and enum-specific controls. No reflection metadata or raw signature identity is reduced to a simple name. The canonical snapshot includes 420 inherited interface mapping rows, which are declaration identities from System.Enum and its ancestors rather than new enum method implementations.

`records/negative-controls/control-receipt.json` records 18 canonical-derived mutated candidates plus one tampered-baseline control. Every direct candidate mutation first proves its intended single changed JSON path, except coherent owner-version changes, whose changes must all be version leaves. Guard failures must match their exact expected exception. Modified expected metadata is rejected by its canonical JSON hash even when expected and candidate match each other. The source-owner boundary passes only in the explicitly selected source mode and rejects in actual mode; owner-version and raw-reference-version controls reject in both modes. No synthetic baseline is used.

## Root integration and acceptance

1. Review all 21 `ProductDraft/*.cs` files and copy approved declarations into the product's existing `src/RPF.PresentationCore` layout. The metadata helper excludes the entire ProductDraft directory. Keep the 21-type scope fixed; handle unrelated enums separately.
2. Build the actual product using the required strict production settings. The worker has not checked analyzer output. In particular `KeyStates : byte` is required by the canonical contract; any analyzer accommodation must preserve metadata and be reviewed during root integration.
3. Extract the resulting actual `PresentationCore.dll` with this new gate and run `--compare` against the hash-pinned canonical JSON. Use the exact candidate's dependency directory. Retain input hashes, actual JSON, and comparison result. Source-probe output alone is insufficient.
4. Using the exact actual PE and matching portable PDB, prove all 21 newly added TypeDefs have no declared methods/constructors or method bodies, and no executable sequence points belong to their source documents. Prove the PDB identity matches that PE, and the PDB's document checksums match the integrated source bytes. Retain precise actual PE/PDB/source hashes. Resolve any unexpected compiler-generated executable work before classifying coverage.
5. Only after that actual declaration proof may root mark these declarations as executable coverage N/A. The reference metadata, product drafts, source text audit, and zero canonical member counts do not substitute for actual PE/PDB proof. Refresh the API inventory and report the actual supporting API delta and coverage numerator/denominator honestly. No runtime behavior or broad regression result follows from these declarations.

Root alone owns actual product source, production builds, final verification, repository documentation, and any commit. The preparation receipt deliberately retains `PREPARATION_ONLY_NOT_PRODUCT_ACCEPTANCE` status.
