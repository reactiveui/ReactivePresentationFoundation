# UI Automation action provider interfaces v3352

Private source-only proposal. Eight public pure abstract interfaces, 10 declared methods, 17 get-only properties, 27 declared CLR methods including getters. No base interfaces, provider implementations, executable bodies, default interface members, unsafe or obsolete annotations occur in the eight genuine declarations. Zero executable lines/branches are expected; root must measure denominators (N/A if zero), not infer a coverage percentage from this note.

## Ownership and dependencies

All eight types belong to UIAutomationProvider. The retained genuine inventory entries prove Public visibility, flags 1048737 (public interface, abstract, beforefieldinit), and physical owner. Full pinned Provider ref source independently confirms all complete public surfaces.

| Interface | Methods | Properties | Non-framework dependency |
|---|---:|---:|---|
| IInvokeProvider | 1 | 0 | None |
| IDockProvider | 1 | 1 | UIAutomationTypes: DockPosition |
| IExpandCollapseProvider | 2 | 1 | UIAutomationTypes: ExpandCollapseState |
| IRangeValueProvider | 1 | 6 | None |
| IScrollProvider | 2 | 6 | UIAutomationTypes: ScrollAmount |
| IScrollItemProvider | 1 | 0 | None |
| IToggleProvider | 1 | 1 | UIAutomationTypes: ToggleState |
| IValueProvider | 1 | 2 | None |

All four dependency enums are accepted in main a6d0b2c8 per parent task; retained inventory confirms genuine Public enum flags 257 and UIAutomationTypes owner. No duplicate enum is added. None of these eight interfaces references IRawElementProviderSimple or any other v3310 proposal; v3310 remains unaccepted and is not a prerequisite. System.Runtime.InteropServices attributes and primitive types come from the framework.

`proposal/src/RPF.UIAutomationProvider/Automation/Provider/` contains the eight candidate files. `provider-project-reference.patch` adds the required UIAutomationTypes project reference against the inspected current leaf project. Apply only if absent; combine with concurrent root project edits. No full project replacement is proposed. No WindowsBase reference is needed for these eight types. Existing provider project description should be updated by root if these contracts are integrated.

## Fidelity and provenance

Pinned dotnet/wpf commit: 4726a1a94599e1c2aa090f5326e2ca930f016c7d, supplied by parent as genuine WPF 10.0.13 source. Root: /tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.

Full original files are retained in upstream/, from src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/. Full Provider and Types ref sources and original MIT LICENSE.TXT are also retained. evidence/genuine-inventory-types.json is a direct jq selection from /workspace/scratch/wpf-enum-inventory-v3249/inventory.json, selecting the eight interfaces and four dependency enums. SHA256SUMS.txt covers retained files, proposal files, dependency patch, original inventory, and supplied 10.0.13 reference DLLs. SHA256SUMS.txt is a provenance record, not a root verification seal.

Candidate declarations select the genuine public branch of NO_INTERNAL_COMPILE_BUG1080665. They preserve declaration order, GUID strings, ComVisible(true), InterfaceType(InterfaceIsIUnknown), names, parameter names, signatures and all marshalling attributes. Four bool getter return attributes retain MarshalAs(UnmanagedType.Bool): RangeValue.IsReadOnly, Scroll.HorizontallyScrollable, Scroll.VerticallyScrollable, Value.IsReadOnly. Value.SetValue retains parameter MarshalAs(UnmanagedType.LPWStr); Value.Value intentionally has no invented return MarshalAs. #nullable disable preserves the genuine oblivious string contracts under repository nullable settings. XML summaries and parameter descriptions use multiple words and terminal periods; original complete documentation remains in retained sources. Five-word minimum is satisfied for every summary/parameter description. License headers remain intact. No source-generation or authored validation script was executed.

## Pending root gates

Ready count: 8 for source review. No source dependency blocker identified. This is not a build, metadata, caller, body-proof or runtime seal.

Root must verify genuine reference/runtime metadata for complete signatures, owner, public/abstract/interface flags, exact GUID/COM/MarshalAs metadata (including return placement), parameter names, method ordering and nullable obliviousness. The supplied inventory only covers type metadata, not complete member parity. Root must integrate the project reference, run required build/analyzer checks and genuine caller checks, prove every declared accessor/method abstract with zero body/RVA, and measure executable coverage denominators. No Windows UI Automation/COM behavior is supplied or claimed. No managed program, build, test, Git operation, live product write or authored-script execution was performed by this task.
