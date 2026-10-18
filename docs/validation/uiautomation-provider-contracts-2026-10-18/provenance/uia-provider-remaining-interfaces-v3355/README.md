# Remaining UIAutomationProvider interfaces v3355

Five source-only declarations are ready for root review in `proposal/src/RPF.UIAutomationProvider/Automation/Provider`. No managed program, build, test, syntax check, Git operation, verification seal, or live-product write was performed. No native/backend implementation, dependency placeholder, or default interface method is supplied.

| Interface | Declared methods | Get-only properties | Base interface |
|---|---:|---:|---|
| IItemContainerProvider | 1 | 0 | None |
| IRawElementProviderAdviseEvents | 2 | 0 | IRawElementProviderSimple |
| ITransformProvider | 3 | 3 | None |
| IVirtualizedItemProvider | 1 | 0 | None |
| IWindowProvider | 3 | 6 | None |

Total: five public interfaces, ten ordinary methods, nine properties, nineteen declared CLR methods including getters. All members are abstract declarations with no bodies. Executable line/branch denominators are expected to be zero/N/A; root must measure them. No coverage percentage is claimed.

## Dependencies

| Dependency | Genuine defining assembly | Use | Integration status supplied by parent |
|---|---|---|---|
| IRawElementProviderSimple | UIAutomationTypes | Item-container return/startAfter types; AdviseEvents base interface | Genuine v3310 proposal pending root integration; no placeholder here |
| WindowVisualState | UIAutomationTypes | SetVisualState parameter and VisualState return type | Accepted enum-owner batch |
| WindowInteractionState | UIAutomationTypes | InteractionState return type | Accepted enum-owner batch |
| ComVisibleAttribute, GuidAttribute, InterfaceTypeAttribute, ComInterfaceType, MarshalAsAttribute, UnmanagedType | Framework interop contracts | COM contract attributes | Standard framework references |

The Provider project must reference the genuine-owner Types project containing those three contracts. This proposal adds no project file or project-reference change and does not duplicate any interfaces from v3310/v3352/v3353/v3354. Its five owners are UIAutomationProvider.

## Fidelity and provenance

Pinned genuine WPF source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied as the genuine 10.0.13 source. Source root: `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

Full original declarations are retained byte-for-byte in `upstream/`, together with the full UIAutomationProvider and UIAutomationTypes ref sources and full MIT license. Original declaration path prefix: `src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/`. Ref paths use each respective `UIAutomationProvider/ref/UIAutomationProvider.cs` or `UIAutomationTypes/ref/UIAutomationTypes.cs` beneath `src/Microsoft.DotNet.Wpf/src/UIAutomation/`.

`SHA256SUMS.txt` records retained upstream files and prepared sources. `evidence/input-sha256.txt` records the owner inventory and genuine reference assemblies. `evidence/genuine-inventory-types.excerpt.txt` retains the five owner-inventory records: Public, Flags 1048737 (0x001000A1; public/interface/abstract/beforefieldinit), IsEnum false. The inventory is not a complete method/custom-attribute oracle; its empty CustomAttributes arrays do not override the genuine source attributes.

The public branch of each original NO_INTERNAL_COMPILE_BUG1080665 condition is selected. Source declaration/member order, exact names, return/parameter types, interface inheritance, ComVisible(true), GUID strings and InterfaceIsIUnknown are preserved. `#nullable disable` preserves upstream oblivious reference signatures. No explicit MarshalAs is present upstream on FindItemByProperty or either AdviseEvents array; none is invented. Exact explicit Bool return marshalling is retained on three Transform getters, four Window getters, and WaitForInputIdle (eight locations). Nonsemantic changes are five-line repository/license headers, file-scoped namespaces, spacing, and multiword XML documentation with sentence periods.

## Remaining root gates

Root must integrate dependencies and run four-TFM builds/analyzers, compare full reference/runtime metadata and interface closure against genuine assemblies, prove all nineteen declared methods are abstract/bodyless, verify nullable and marshaling metadata including the two int[] parameters, compile genuine callers, and measure coverage denominators. Confirm UIAutomationProvider owns all five TypeDefs while the three dependency contracts retain UIAutomationTypes ownership. Linux source inspection is not Windows COM activation or behavioral evidence.

No source-preparation blocker was found. All five are review-ready; acceptance and verification remain pending root gates.
