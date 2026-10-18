# UI Automation selection/grid/table contract proposal v3353

Private source-only proposal. Eight public interface types, 14 declared methods and 13 get-only properties (27 declared CLR methods including getters). All declarations are abstract; no default interface implementations, backend, provider behavior, or placeholder dependencies are supplied. Source inspection finds no executable bodies. Root must measure executable coverage denominators; expected zero/N/A is not a measured result.

## Types and canonical owners

| Interface | Genuine defining owner | Declared methods | Declared properties |
|---|---|---:|---:|
| IGridProvider | UIAutomationProvider | 1 | 2 |
| IGridItemProvider | UIAutomationProvider | 0 | 5 |
| IMultipleViewProvider | UIAutomationProvider | 3 | 1 |
| ISelectionProvider | UIAutomationProvider | 1 | 2 |
| ISelectionItemProvider | UIAutomationProvider | 3 | 2 |
| ITableProvider | UIAutomationProvider | 2 | 1 |
| ITableItemProvider | UIAutomationProvider | 2 | 0 |
| ISynchronizedInputProvider | UIAutomationProvider | 2 | 0 |

Ownership/public visibility is taken from `.Genuine[].Types` in `/workspace/scratch/wpf-enum-inventory-v3249/inventory.json`, retained as a narrow extract in `context/genuine-owner-extract.json`. All eight are genuine public Provider TypeDefs; none needs a Types-owner split. The two full genuine ref-source files provide a separate source cross-check. Ref-source alphabetical ordering does not replace implementation-source member ordering.

## Dependencies

| Dependency | Genuine owner | Existing versus proposed | Action |
|---|---|---|---|
| IRawElementProviderSimple | UIAutomationTypes | Proposed in `/workspace/scratch/uia-provider-interfaces-v3310/proposal/src/RPF.UIAutomationTypes/Automation/Provider/IRawElementProviderSimple.cs`; not accepted live | Integrate that genuine contract before compiling this proposal; do not duplicate here. |
| RowOrColumnMajor | UIAutomationTypes | Existing accepted enum, main a6d0b2c8 | Resolve existing type through the Types project reference. |
| SynchronizedInputType | UIAutomationTypes | Existing accepted enum, main a6d0b2c8 | Resolve existing type through the Types project reference. |
| IGridProvider | UIAutomationProvider | Proposed in this packet | ITableProvider inherits it. |
| IGridItemProvider | UIAutomationProvider | Proposed in this packet | ITableItemProvider inherits it. |
| int, bool, string, arrays; COM attribute types | Platform references | Existing framework types | No additional declarations. |

`provider-project-references.patch` adds only UIAutomationTypes against the retained live project before-image. Apply only if that reference is still absent; the v3310 proposal separately adds Types and WindowsBase, and the reference must not be duplicated. This eight-type group needs no direct WindowsBase reference. No project file was changed live.

## Fidelity and provenance

All eight preserve ComVisible(true), their verbatim Guid strings and InterfaceType(ComInterfaceType.InterfaceIsIUnknown). ISelectionProvider.CanSelectMultiple, ISelectionProvider.IsSelectionRequired and ISelectionItemProvider.IsSelected retain accessor-return MarshalAs(UnmanagedType.Bool). There are no other source MarshalAs attributes on these eight interfaces. Names, parameter names, signatures, source declaration order and table inheritance remain unchanged. `#nullable disable` retains oblivious reference signatures. Public branches of NO_INTERNAL_COMPILE_BUG1080665 are selected; internal alternatives are removed. Five license header lines retain original attribution and repository attribution. XML summaries are retained, with terminal punctuation normalized where needed.

Pinned genuine WPF 10.0.13 source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d` in dotnet/wpf. Source root: `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The eight full original implementation sources are under `upstream/`, copied from `src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/`. Full `UIAutomationProvider/ref/UIAutomationProvider.cs`, `UIAutomationTypes/ref/UIAutomationTypes.cs` and full original MIT `LICENSE.TXT` are also retained. `SHA256SUMS.txt` hashes retained inputs, proposed sources, context, the source inventory, and supplied genuine reference and runtime assemblies. These hashes record provenance; they are not a metadata parity seal.

## Pending root acceptance

Root must build/analyze the integrated owner graph, compare full genuine reference/runtime metadata (owners, interfaces, flags, GUID/COM/marshal attributes, nullability, order, signatures and names), prove zero method bodies and executable denominators, and run caller acceptance. The raw inventory provides public owner evidence but does not enumerate interface members or full COM metadata. Genuine source inspection is not completed metadata validation. No build, test, managed execution, Git operation, authored-script execution or live product write was performed here. No Windows UIA/COM behavior is claimed.
