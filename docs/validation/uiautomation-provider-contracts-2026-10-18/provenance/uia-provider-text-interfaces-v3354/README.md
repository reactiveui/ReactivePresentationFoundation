# UI Automation text interfaces proposal v3354

Private source proposal only. No live files, managed programs, builds, tests, Git operations, or runtime checks were performed.

| Canonical namespace | Interface | Defining assembly | Declared methods | Get-only properties |
|---|---|---|---:|---:|
| System.Windows.Automation.Provider | ITextProvider | UIAutomationProvider | 4 | 2 |
| System.Windows.Automation.Provider | ITextRangeProvider | UIAutomationTypes | 18 | 0 |

Total: 2 public interfaces, 22 declared methods, 2 properties, 24 CLR methods including property accessors. Both interfaces have no base interfaces, method bodies, default interface implementations, native calls, provider backend, fields, or constructors. Coverage denominators are expected to be zero/N/A; root measurement remains pending.

## Exact contract details

ITextProvider retains ComVisible(true), Guid("3589c92c-63f3-4367-99bb-ada653b77cf2"), and InterfaceType(ComInterfaceType.InterfaceIsIUnknown). ITextRangeProvider retains ComVisible(true), Guid("5347ad7b-c355-46f8-aff5-909033582f63"), and the same InterfaceType.

Range.Compare retains [return: MarshalAs(UnmanagedType.Bool)]. Range.FindAttribute.backward, FindText.backward, FindText.ignoreCase, and ScrollIntoView.alignToTop retain [MarshalAs(UnmanagedType.Bool)]. These are the only explicit MarshalAs attributes on the two upstream interfaces. Array returns GetSelection, GetVisibleRanges, GetBoundingRectangles, and GetChildren have no explicit return MarshalAs attribute in pinned implementation source; no SafeArray, LPArray, subtype, or size metadata is invented. There are no ref/out, optional/default arguments, or parameter-level In/Out annotations. All parameter names, declaration ordering, signatures, and get-only properties follow source verbatim.

The public branch of NO_INTERNAL_COMPILE_BUG1080665 is selected. #nullable disable preserves upstream oblivious reference signatures under repository nullable enablement. Five license header lines follow the existing repository pattern; original documentation and comments are retained. Original unmodified source is in upstream/.

## Dependency table

| Dependency | Canonical owner | Status / required action |
|---|---|---|
| ITextRangeProvider | UIAutomationTypes | Supplied here; ITextProvider must reference this owner. |
| IRawElementProviderSimple | UIAutomationTypes | Genuine v3310 proposal, not accepted at task start; must be integrated first or alongside these declarations. Not duplicated here. |
| SupportedTextSelection | UIAutomationTypes | Accepted enum available in live source. |
| TextUnit | UIAutomationTypes | Accepted enum, namespace System.Windows.Automation.Text. |
| TextPatternRangeEndpoint | UIAutomationTypes | Accepted enum, namespace System.Windows.Automation.Text. |
| Point | WindowsBase | Existing System.Windows.Point; used by ITextProvider.RangeFromPoint. |
| Rect | WindowsBase | No dependency: GetBoundingRectangles returns double[], not Rect[]. |
| MarshalAsAttribute, ComVisibleAttribute, GuidAttribute, InterfaceTypeAttribute | Framework | Existing System.Runtime.InteropServices contracts. |

provider-project-references.patch proposes Provider references to Types and WindowsBase. It has the same intended project edges as v3310; apply once while preserving concurrent project changes. context/RPF.UIAutomationProvider.csproj is the before-image. Types needs no additional project edge for ITextRangeProvider.

## Unsupported later interfaces

ITextProvider2, ITextRangeProvider2, and ITextEditProvider are absent from Genuine[].Types across the supplied pinned inventory and from both pinned public ref sources. No declaration or stub is proposed for those names. Their existence in other UI Automation SDKs does not establish a WPF managed public contract.

## Provenance and retained evidence

Pinned dotnet/wpf commit: 4726a1a94599e1c2aa090f5326e2ca930f016c7d, supplied as genuine WPF 10.0.13 source.

Source root: /tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.

- Provider implementation: src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/ITextProvider.cs.
- Range implementation: src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/Provider/ITextRangeProvider.cs.
- Both complete corresponding ref/UIAutomationProvider.cs and ref/UIAutomationTypes.cs files, and full MIT LICENSE.TXT, are retained in upstream/.
- context/genuine-owner-extract.json is selected directly from /workspace/scratch/wpf-enum-inventory-v3249/inventory.json, Genuine[].Types. ITextProvider is physically defined by UIAutomationProvider; ITextRangeProvider is physically defined by UIAutomationTypes. Exported/forwarded occurrences elsewhere are not TypeDef ownership.
- SHA256SUMS.txt hashes retained authorities, proposal sources, dependency patch, project context, inventory, and genuine reference DLLs. Hashes authenticate captured inputs, not completed metadata validation.

## Pending root gates

Root must integrate the genuine Simple dependency and project edges, verify defining owners and full metadata against genuine ref/runtime inputs (including GUID/COM and marshaling metadata, complete signatures, parameters, nullability, interface flags, ordering and assembly references), build all four target frameworks with required analyzers, compile callers against each interface, and prove no executable bodies/measure coverage denominators. No such verification has run here. No Windows provider, selection, COM activation, or text behavior is implemented or claimed.
