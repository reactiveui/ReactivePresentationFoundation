# UI Automation provider contracts

This guide describes 27 selected genuine WPF 10.0.13 public provider interface contracts: 25 physically defined in `UIAutomationProvider` and two in `UIAutomationTypes`. Corrected strict builds passed on four target frameworks, and a caller compiled against genuine reference assemblies resolved all 110 declared CLR members against the candidate owners without dispatching provider operations. All 27 complete genuine-runtime metadata comparisons passed; all 27 exact genuine-reference comparisons failed because genuine reference contracts omit COM attributes and some marshaling metadata. These remain separate results. This is a bounded provider-contract scope, not an inventory of all WPF interfaces or a claim of released package availability.

All interfaces use `System.Windows.Automation.Provider`. Applications and provider implementations supply their abstract and inherited members. These declarations provide no RPF automation backend, accessibility tree, event delivery, native COM accessibility, HWND hosting, focus or navigation behavior. Retaining exact COM GUIDs, `ComVisible`, `InterfaceType` and explicit `MarshalAs` metadata does not establish COM activation or Windows behavior.

| Group / useful contract roles | Interfaces | Physical defining assembly |
| --- | --- | --- |
| Core element identity and properties | `IRawElementProviderSimple` | `UIAutomationTypes` |
| Fragment navigation, root hit testing/focus, HWND override | `IRawElementProviderFragment`, `IRawElementProviderFragmentRoot`, `IRawElementProviderHwndOverride` | `UIAutomationProvider` |
| Invocation and values | `IInvokeProvider`, `IValueProvider`, `IRangeValueProvider` | `UIAutomationProvider` |
| Docking, expansion, scrolling and toggling | `IDockProvider`, `IExpandCollapseProvider`, `IScrollProvider`, `IScrollItemProvider`, `IToggleProvider` | `UIAutomationProvider` |
| Selection | `ISelectionProvider`, `ISelectionItemProvider` | `UIAutomationProvider` |
| Grids and tables | `IGridProvider`, `IGridItemProvider`, `ITableProvider`, `ITableItemProvider` | `UIAutomationProvider` |
| Views and synchronized input | `IMultipleViewProvider`, `ISynchronizedInputProvider` | `UIAutomationProvider` |
| Text documents | `ITextProvider` | `UIAutomationProvider` |
| Text ranges | `ITextRangeProvider` | `UIAutomationTypes` |
| Item lookup, virtualization and event subscription advice | `IItemContainerProvider`, `IVirtualizedItemProvider`, `IRawElementProviderAdviseEvents` | `UIAutomationProvider` |
| Transforms and windows | `ITransformProvider`, `IWindowProvider` | `UIAutomationProvider` |

For artifacts verified to contain these contracts, reference the needed RPF owners with aligned versions. The contract dependency graph uses `RPF.UIAutomationProvider`, `RPF.UIAutomationTypes` and `RPF.WindowsBase`; their canonical assembly names omit `RPF.`. The Provider project needs references to Types and WindowsBase. Types needs no added WindowsBase reference for these two interfaces. Simple-only consumers need Types; text range contracts also remain in Types despite their Provider namespace.

`IRawElementProviderFragment` inherits Simple; FragmentRoot inherits Fragment; HwndOverride and AdviseEvents inherit Simple. Table inherits Grid, and TableItem inherits GridItem. Implementers must supply inherited members as well as declared members. Other interfaces in this scope have no base interfaces.

| Dependency | Physical owner / relevant use |
| --- | --- |
| `ProviderOptions` | `UIAutomationTypes`; Simple provider options |
| `NavigateDirection` | `UIAutomationProvider`; fragment navigation |
| `DockPosition`, `ExpandCollapseState`, `ScrollAmount`, `ToggleState` | `UIAutomationTypes`; action/state patterns |
| `RowOrColumnMajor`, `SynchronizedInputType` | `UIAutomationTypes`; tables and synchronized input |
| `SupportedTextSelection` | `UIAutomationTypes`; text selection support |
| `TextUnit`, `TextPatternRangeEndpoint` | `UIAutomationTypes`, namespace `System.Windows.Automation.Text`; range operations |
| `WindowVisualState`, `WindowInteractionState` | `UIAutomationTypes`; window contracts |
| `System.Windows.Rect` | `WindowsBase`; fragment bounding rectangle |
| `System.Windows.Point` | `WindowsBase`; `ITextProvider.RangeFromPoint` |

The Types owner also contains the separately validated 25-enum scope; those earlier results describe an enum-only snapshot and do not validate these interface additions. Only the enum dependencies above are directly needed by these interfaces. `NavigateDirection` is a separate Provider-owned enum. Text-range `GetBoundingRectangles` returns `double[]`, not `Rect[]`. Framework primitives, arrays, `IntPtr` and interop attribute types require no replacement declarations. No later text-interface variants are included.

The scope totals 65 ordinary methods and 45 get-only properties: 110 declared CLR methods including accessors, excluding inherited duplicates. The guarded binding report observed 110 abstract methods and resolved all 110 emitted member references. Independent candidate, genuine REF and genuine-runtime body proofs each accepted all 27 interfaces and 110 methods: abstract, RVA zero and no P/Invoke. Executable line/branch denominators are zero, so coverage is N/A. Complete raw metadata and body-proof results are retained in the [dated validation packet](validation/uiautomation-provider-contracts-2026-10-18/README.md), alongside the initial failed build and preserved enum evidence. No executable provider implementation or backend is supplied.

The declarations derive from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied as genuine WPF 10.0.13. The dossier links retained full originals, source hashes and the [full upstream MIT license](validation/uiautomation-provider-contracts-2026-10-18/LICENSE.TXT). Source provenance and compatibility identity do not establish Microsoft authorship of RPF artifacts or a Microsoft signature.

The committed SDK/admission foundation registers 27 package IDs. A catalog entry and historical enum package tests do not establish interface package availability or a complete 27-package feed. The [common admission record](validation/enum-sdk-admission-2026-10-18/README.md) retains those actual results separately. The [twenty-five-enum Types evidence](validation/uiautomation-additional-enums-2026-10-18/README.md) and [Provider enum evidence](validation/uiautomation-provider-enums-2026-10-18/README.md) retain their original enum-only binaries, metadata differences and acceptance boundaries.
