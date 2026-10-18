# UI Automation provider interface proposal v3310

Source-only, private proposal. No managed program, build, test, Git operation, syntax check, or live write was performed. No runtime provider implementation is proposed.

## Counts and owners

| Interface | Genuine defining assembly, from pinned ref source | Declared methods | Declared properties |
|---|---|---:|---:|
| IRawElementProviderSimple | UIAutomationTypes | 2 | 2 |
| IRawElementProviderFragment | UIAutomationProvider | 4 | 2 |
| IRawElementProviderFragmentRoot | UIAutomationProvider | 2 | 0 |
| IRawElementProviderHwndOverride | UIAutomationProvider | 1 | 0 |

Total: 4 public interface types, 9 declared methods, 4 get-only properties (13 declared CLR methods including getters), zero bodies, zero executable lines/branches by source inspection. Executable coverage denominators require root measurement; expected N/A, not an achieved percentage. There are no default interface implementations or backend stubs.

Critical ownership correction: IRawElementProviderSimple is physically and canonically owned by UIAutomationTypes. Pinned `UIAutomationTypes/ref/UIAutomationTypes.cs` lines 529–535 declares it; pinned Provider ref source declares only the other three (lines 74–91). Therefore the proposal intentionally splits four contracts across the two projects. Placing Simple in UIAutomationProvider would produce an incorrect TypeDef owner.

## Contract fidelity

All four retain source ComVisible(true), their exact Guid strings, and InterfaceType(ComInterfaceType.InterfaceIsIUnknown). Simple.GetPatternProvider retains [return: MarshalAs(UnmanagedType.IUnknown)]. Names/signatures remain verbatim, including patternId, propertyId, direction, x, y, hwnd and IntPtr hwnd. Inheritance remains Simple <- Fragment <- FragmentRoot and Simple <- HwndOverride. Root's transitive Simple interface is supplied by C# inheritance.

The public branches of upstream NO_INTERNAL_COMPILE_BUG1080665 conditions are selected; internal alternatives are removed. ProviderOptions and NavigateDirection enums are excluded from these extracted files to avoid duplicating their separately prepared contracts. All upstream documentation/comments are preserved around each interface. `#nullable disable` preserves the upstream oblivious reference signatures under this repository's Nullable=enable setting. No nullable annotation is invented; exact metadata nullable/custom-attribute parity remains pending root checks.

## Dependencies and proposed project patch

`proposal/src` contains one Simple file for RPF.UIAutomationTypes and three for RPF.UIAutomationProvider. ProviderOptions must first be available in UIAutomationTypes; the assigned dependency is the private ProviderOptions-v3253 proposal (live UIAutomationTypes had 17 enums before that proposal). NavigateDirection already exists in the live, uncommitted Provider project. Rect is the existing WindowsBase type. No duplicate dependency enum or Rect is introduced here.

`provider-project-references.patch` adds only the two necessary Provider references: RPF.WindowsBase and RPF.UIAutomationTypes. Its before-image is retained in context/. A complete candidate csproj is included solely as a review aid; apply the separate patch to preserve concurrent leaf-project edits. No UIAutomationTypes project reference is needed for Simple. Description text remains the current leaf's text and may need root follow-up now that interfaces are added.

## Provenance

Pinned source commit: 4726a1a94599e1c2aa090f5326e2ca930f016c7d in dotnet/wpf, provided as the genuine 10.0.13 source by the parent task.

Source root: /tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d

- Simple: src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/Provider/IRawElementProviderSimple.cs
- Fragment, FragmentRoot, HwndOverride: src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/IRawElementProvider*.cs
- Ref sources: corresponding UIAutomationTypes/ref/UIAutomationTypes.cs and UIAutomationProvider/ref/UIAutomationProvider.cs

Full source files, both full ref sources, and full MIT LICENSE.TXT are retained under upstream/. SHA256SUMS.txt records those retained sources and the supplied genuine ref/runtime DLLs, including UIAutomationTypes because Simple is defined there.

## Pending root gates / blockers

1. Use genuine ref and actual runtime metadata to confirm each owner, public interface flags, complete interface closure, GUID/COM/MarshalAs attributes, method/property ordering and signatures, parameter names, nullable metadata and assembly references. Source/ref-source inspection here is not a completed metadata verification.
2. Integrate ProviderOptions in UIAutomationTypes and the uncommitted NavigateDirection into the intended isolated validation graph. Ensure only one definition per owner.
3. Root builds/analyzer checks for all intended target frameworks; source-derived layout has not been compiled. Existing analyzer conventions may need formatting-only adaptation.
4. Root caller-compilation and metadata parity checks against genuine reference/runtime assemblies. In particular assert Simple and ProviderOptions resolve to UIAutomationTypes, Fragment members bind Rect to WindowsBase, and HwndOverride uses IntPtr.
5. Root measures executable coverage denominators and applies the required gate. No Windows COM activation, focus, host HWND, navigation, runtime ID, or automation behavior is supplied or claimed by these declarations.

Ready for root source review and metadata validation; not sealed or build-verified.
