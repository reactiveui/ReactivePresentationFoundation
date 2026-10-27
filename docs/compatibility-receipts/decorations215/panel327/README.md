# Panel construction and collection factory parity (327)

Panel now matches WPF's abstract declaration and protected parameterless constructor. Children routes through nonvirtual protected-internal InternalChildren, which lazily caches the result of protected virtual CreateUIElementCollection(FrameworkElement logicalParent). The reference-returning declarations retain native oblivious nullability. Two test fixtures use a concrete StackPanel instead of constructing the abstract base.

The factory's returned instance remains authoritative, including an independent logical parent. A null result is returned and retried on the next access; an exception also permits retry. Bounded factory reentry produces separate inner/outer collections, with the outer result cached last. Direct base-factory invocation leaves the cached collection unchanged. Empty logical enumeration does not invoke the factory or allocate a child collection; a shared stateless cursor handles that path.

SST1496 rejects an abstract class with no abstract members. The user explicitly approved a suppression on Panel on 2026-10-27 to preserve the native API. The class-level justification records the conflict; no abstract members or unrelated suppressions were introduced.

## Verification

The core folder's same-source C# program produces eight identical rows on native WPF and freshly built RPF for net10/net11. Original CRLF UTF-8 SHA256 for all four outputs: `9DEE0BED25606C2653F150FF99207D71A55923A646ED46C917FADAE6E8601AD7`. Native controls were obtained without displaying a desktop window.

The integrated source includes incoming inheritance implementation `529b5090a6e993c1fc59fbbbc3235ecf5f63b677` and its `c9f440600` handoff. The fresh Release Presentation build passes both frameworks with zero warnings/errors using SDK11.0.100-rc.3.26522.148. Each full TUnit run records 6022 passed, one existing SymbolicLinksRespectDereferenceOption failure caused by missing Windows symlink privilege, and one expected native-dialog skip. All eight new PanelCollectionFactoryTests pass; existing scenarios remain. Commands use coverage, Cobertura and TRX output. MTP reports no missed Panel lines and two partial branches in unrelated drawing-order traversal. No full framework coverage/parity claim follows from this file-level evidence.

Logs: `C:/Temp/rpf-panel327-integrated-build.log`, `C:/Temp/rpf-panel327-<TFM>-tests.log`, matching results directories and `C:/Temp/rpf-panel327-probe-build.log`. Copy a core project and Program.cs to separate scratch directories when replaying Native.csproj and Rpf.csproj. The RPF project references fresh FrameworkDllDirectory and SupportingDllDirectory outputs, with default paths recording this checkout; adjust them on another machine.

## Remaining generated-panel behavior

The ownership folder contains native-only controls, not passing RPF comparisons. IsItemsHost alone preserves cached manual children but hides logical enumeration; accessing Children on a standalone flagged panel throws because no ItemsControl owner exists. Cached collection writes still succeed until a generator actually owns the panel. A generated panel uses a collection with null logical parent and rejects public mutations despite IList.IsReadOnly remaining false. Toggling that host off clears generated children.

Implement these lifecycles with actual owner/generator state, IsItemsHost/GetItemsOwner and dedicated internal collection mutation methods. Cover default, group, tab-header and detached ComboBox popup hosts, as well as template transfer/retirement. An update-wide public mutation bypass would incorrectly authorize application callbacks during generation. Node-first inheritance processing, layout initialization and wider API/platform/AOT cohorts remain separately incomplete.

Official declaration cross-check: [Panel.cs](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Panel.cs). Pinned native outputs are the authority for this cohort.
