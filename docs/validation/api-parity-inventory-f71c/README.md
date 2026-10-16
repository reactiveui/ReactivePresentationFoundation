# Current reviewed API snapshot: f71c0be1

This snapshot inventories the products published as `f71c0be1` on 2026-10-16. It keeps the earlier Events snapshot and every historical proof unchanged. These are public/protected declaration measurements, not a percentage of functional WPF compatibility.

The pinned scope remains 22 selected .NET 10.0.13 Windows Desktop WPF, theme, automation, document and interop reference assemblies. All require `ReferenceAssemblyAttribute` except the previously reviewed, hash-pinned `System.Printing` exception. Entire BCL and WinForms inventories are excluded. Reference implementations and Microsoft method bodies were neither inspected nor executed. Six RPF assemblies in the reviewed eighteen-file closure supply candidate declarations. The scanner's inherited historical prose says “four” assemblies; the manifest, actual inputs and counts establish this expanded 22-assembly scope.

| Measurement | Previous Events snapshot | f71c snapshot |
|---|---:|---:|
| Reference type identities | 2,428 | 2,428 |
| Present type identities | 378 | 380 |
| Absent type identities | 2,050 | 2,048 |
| Direct inheritance/interface/containing-type edges | 1,557 | 1,557 |
| Missing SDK signature rows on present types | 4,140 | 4,136 |
| Missing scanner-exact rows on present types | 4,443 | 4,435 |
| Missing SDK signature rows across all reference types | 31,888 | 31,873 |
| Missing scanner-exact rows across all reference types | 32,191 | 32,172 |

The new type identities are `DispatcherOperationCallback` and `MarkupExtensionReturnTypeAttribute`. Of 37,100 reference declaration rows, 5,227 have candidate SDK signature matches and 4,928 have scanner-exact matches. The 380 present types contain 9,363 reference rows. There are 468 candidate types, including 88 extensions outside the reference identity set. All 380 present identities have matching assembly ownership or explicit facade forwarding. A subset of 183 present types has zero scanner-exact declared-row debt and matching captured type/base/interface shape; that subset is **not** certified API-complete or operationally complete.

SDK signature matching includes member kind/name, staticness, return and parameter types and generic arity. Scanner-exact matching additionally includes visibility/virtual flags, parameter names/flags, encoded defaults and constants. Both are declaration-placement counts: methods, events/properties and accessor methods coexist, so rows are not unique user features. Inherited members can satisfy calls despite missing declared rows. Full custom attributes, recursive nullability, generic substitution and runtime semantics require separate contract/caller verification. In particular, the historical `PropertyMetadata.IsSealed` row includes a private setter and is not a missing public operation.

## Inheritance and override findings

There are **zero** scanned canonical-open classes incorrectly sealed in RPF. The sole type-sealing mismatch has the reverse direction: WPF seals `PasswordBox`, while RPF leaves it open. Matching that restriction is a separate compatibility repair and can affect extensions built against the existing RPF API.

The raw same-signature method comparison identifies 34 virtual/final/new-slot differences and 28 type base/abstractness differences. They require triage rather than 34 automatic behavior fixes. Some differences are implicit interface implementation slots on value types, and absent declarations can hide additional override gaps. The method table retains every original flag, including Reflection's `VtableLayoutMask` spelling for the new-slot bit.

Concrete high-impact cases from the pinned public headers:

- `UIElement.Measure` and `Arrange` are nonvirtual in WPF and virtual in RPF. `FrameworkElement.MeasureCore` is a sealed override in WPF and remains overridable in RPF. These should be repaired together with the canonical layout extension hooks.
- WPF seals `TextBlock.OnRender` and `OnPropertyChanged` overrides. RPF leaves those override slots open. `TabItem` content-template hooks and `HwndHost.OnDpiChanged` introduce new slots where WPF reuses inherited slots; parent declarations need review before changing them.
- `DrawingContext` is abstract and inherits `DispatcherObject` in WPF. RPF currently has an object base and concrete methods where WPF supplies abstract rendering slots. `ImageSource` and `Pen` have incorrect base chains relative to `Animatable`; `BitmapSource` also has abstract/virtual differences.
- `Visual` and `Panel` should be abstract; `ContentPresenter` should derive directly from `FrameworkElement`. `ControlTemplate`/`DataTemplate`, `ItemCollection`, `UIElementCollection`, `RelativeSource` and several document classes have incorrect base chains. The full raw lists are included; no implementation was inspected for this inventory.

## Base-first worklist proposal

The regenerated planner verifies all 1,557 edges in a cycle-free order and passes its 19 self-tests. Presence does not close a prerequisite. Keep the full queue as a separately dated snapshot rather than replacing earlier evidence. The proposed repository filename is `docs/api-parity-worklist-2026-10-16-f71c.json`; its source is the separately guarded `worklist-candidate.json`, about 2.2 MB. It is intentionally outside this compact proof directory.

After the current notification-parameter, animation and `ValueSerializer` sections, prioritize these concrete contract boundaries:

1. Finish `DependencyObject.InvalidateProperty` (the remaining missing base operation; 663 transitive dependents). The recorded `OnPropertyChanged` parameter-name debt on DependencyObject/Freezable is already assigned separately.
2. Restore the Visual/physical parent and layout base contracts before derived controls. Visual, UIElement and FrameworkElement have fanouts 211, 206 and 205, with declared SDK debts 63, 580 and 122 rows respectively. These counts are triage leads, not independent confirmed failures. Include `IInputElement`/ContentElement route contracts before their implementers.
3. Repair event-argument inheritance (`InputEventArgs` → `KeyboardEventArgs` → `KeyEventArgs`, and mouse/text routes) before adding more handlers. Existing argument classes skip canonical bases.
4. Establish `FrameworkTemplate` and then ControlTemplate/DataTemplate ownership/extension contracts; complete already-prepared RelativeSource against its now-published markup prerequisite. Establish `ICollectionView` before CollectionView/ItemCollection. Repair `UIElementCollection` as its own ownership/override section.
5. Continue the graphics branches through Animatable/ImageSource/BitmapSource and DrawingContext/ContainerVisual/DrawingVisual. Keep animation work and rendering producer checks connected to these base contracts.

The mechanical queue also places the currently absent XamlException/XamlReader/IXamlLineInfo/XamlWriter families early. They are real public contract debt; their placement is not a reason to delay the user's ordinary application/control migration in favor of isolated signatures. `foundation-queue.json` and `eligible-missing-priorities.json` retain exact ranks/dependencies for orchestration.

## Guards and reproduction

The current eighteen products are the nonvirtual migration's fifteen files plus only the reviewed additive System.Xaml trio. Before/after checks cover all eighteen, 541 prior producer inputs plus the new attribute source, 303 current test sources and the two unchanged attribute fixture inputs. Reference and candidate paths, byte lengths and SHA-256 identities are embedded in `inputs-expanded.json`. Existing tool sources/binaries are pinned by `tools.sha256`; full raw scanner outputs and the candidate queue are pinned by `full-output-identities.sha256`. No product assemblies, test actors or native assets were built or copied for this inventory. Only the tiny C# manifest/summary helper was compiled.

Build the existing [planner](../../../tools/WpfApiPriorityPlan/README.md) and [metadata scanner](../../wpf-supporting-api-inventory/tool/SupportingAudit.csproj) with the activated .NET toolchain if their guarded executables are unavailable. Run:

```sh
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll self-test
dotnet docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll PINNED-INPUTS.json NEW-AUDIT-DIRECTORY
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll plan NEW-AUDIT-DIRECTORY PINNED-INPUTS.json NEW-WORKLIST.json
```

`tools/Program.cs` and `Status.csproj` provide the C# manifest/summary helper; its `prepare`, `analyze` and `report` commands are visible in the source. The `prepare` command uses the previous reviewed manifest as a reference scope template. Exact replay requires original hashed files; a new product snapshot requires a new manifest. No Python or jq dependency is introduced. The first summary-helper attempt used the wrong planner property name and failed with exit 134 before producing summary results; the corrected `workItems` reader passes. During later proof curation, the helper project accidentally included the copied source under its documentation subtree (CS8802); the immediately following guard invocation used the older binary and refused the new command. The final project explicitly includes only Program.cs, builds with zero warnings/errors, and the corrected guard command passes. These setup failures are retained. The metadata scanner/planner themselves passed on the first run.

This inventory runs no behavior, allocation, rendering or native-platform tests. Published feature receipts remain the authority for those particular tested fragments; the root's last reported suite count is 2,030, separate from declaration coverage. Linux metadata inspection cannot certify Windows/macOS behavior, full SDK-only conversion, or 100% API parity. Browser remains excluded from implementation work; its two type identities stay in the pinned denominator.
