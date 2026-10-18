# Remaining passive structure inventory v3552

**Result: zero new missing independent passive structs ready for implementation.** No product proposal or tests were prepared: doing so would require behavioral work or fake dependencies. This is source inspection, not a compiled metadata completeness claim.

Read `/workspace/scratch/rpf-agent-rules-v2322.md`, current `docs/wpf-enum-baseline.md`, `docs/ready-delegate-contracts.md`, `docs/client-side-provider-description.md`, and the earlier `/workspace/scratch/data-only-struct-inventory-v3259/README.md`. The enum baseline explicitly closes 310 owner-scoped definitions but retains metadata differences; delegate completion does not supply event production or native services.

Inspected genuine WPF source snapshot `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, supplied as WPF 10.0.13, at `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src`. This inspection does not independently attest release identity. `reference-struct-declarations.txt` contains 98 public struct declaration occurrences from owner reference files, including nested declarations; this is not a distinct public top-level count. All names were searched for declarations in BOTH current `src` and `schema`, followed by manual source review of missing leads. Short-name screening initially yields 22 missing names; the namespace-colliding `System.Printing.ValidationResult` adds one manually identified missing type (the existing Controls.ValidationResult class is unrelated).

## Prioritized follow-ups, all outside the requested passive scope

| Priority | Exact physical owner / type | Public shape and genuine dependency / behavior blocking a passive proposal |
| --- | --- | --- |
| 1 | PresentationCore / System.Windows.RoutedEventHandlerInfo | Internal `(Delegate handler, bool handledEventsToo)` constructor; getters `Handler`, `InvokeHandledEventsToo`; object/typed Equals, hash and ==/!=. Real internal invocation checks handled state and invokes typed handlers or RoutedEventArgs dispatch. Existing RPF dispatch has a third adapter parameter; carrying only getters would omit integration. Source `PresentationCore/System/Windows/RoutedEventHandlerInfo.cs`, REF line 1205. |
| 2 | PresentationFramework / System.Windows.Controls.DataGridClipboardCellContent | Public `(object item, DataGridColumn column, object content)` constructor, getters Item/Column/Content; reference-identity equality and null-sensitive hash. DataGridColumn remains absent from src/schema. Genuine dependency must precede this carrier; no placeholder column. Source `PresentationFramework/System/Windows/Controls/DataGridClipboardCellContent.cs`, REF 4302. |
| 3 | PresentationFramework / System.Windows.Controls.DataGridCellInfo | Constructors depend on DataGridCell or item/DataGridColumn; getters Column, Item, IsValid; equality. Genuine owner/ItemsControl.ItemInfo and column membership/validity behavior prevent an independent carrier. Source `PresentationFramework/System/Windows/Controls/DataGridCellInfo.cs`, REF 4268. |
| 4 | PresentationCore / System.Windows.Input.StylusPoint | Public coordinate/pressure constructors, mutable coordinates/pressure, Description, property access/mutation, point conversion and equality. Validates and normalizes values, packs extended properties, depends on StylusPointDescription/Property metadata. Not constructor/getter-only. Source `PresentationCore/System/Windows/Input/Stylus/Common/StylusPoint.cs`, REF 4401. |
| 5 | PresentationCore / System.Windows.Interop.HwndSourceParameters | Mutable window parameter structure with style/default/focus/opacity behavior and OS/platform checks; depends on HwndSource/Keyboard behavior. No constant substitutes for live defaults. Source `PresentationCore/System/Windows/InterOp/HwndSourceParameters.cs`, REF 4857. |
| 6 | ReachFramework / System.Printing.ValidationResult | `[ComVisible(false)]`; internal `(MemoryStream validatedPrintTicketStream, ConflictStatus conflictStatus)` constructor; getters ValidatedPrintTicket/ConflictStatus; equality/hash/operators. ConflictStatus NOW exists, unlike the earlier inventory, but PrintTicket remains absent. Ticket getter lazily creates and caches a real PrintTicket; hash materializes it. Source `ReachFramework/PrintConfig/PTManager.cs:49`, REF 525. |
| 7 | PresentationCore / System.Windows.Media.PixelFormat | Equality/hash plus BitsPerPixel/Masks; masks call WICPixelFormatInfo/GetChannelMask and pixel format creation uses WIC imaging/COM. Cannot be faithfully implemented as a passive Guid carrier. Source `PresentationCore/System/Windows/Media/PixelFormat.cs:144`, REF 7054. |

All REF lines above refer to that owner's `ref/<owner>.cs`. Source extracts retained under `source/` with MIT `LICENSE.TXT`; `SHA256SUMS` pins their exact bytes. They are evidence, not an implementation proposal. Genuine source reference parameters are oblivious; future work must preserve parameter names, attributes and genuine nullability rather than modernize them implicitly.

## Sixteen additional missing nested UIAutomationClient structures

Exact full names are `System.Windows.Automation.<outer>.<inner>`:

| Outer | Inner | REF line |
| --- | --- | --- |
| AutomationElement | AutomationElementInformation | 128 |
| DockPattern | DockPatternInformation | 234 |
| ExpandCollapsePattern | ExpandCollapsePatternInformation | 248 |
| GridItemPattern | GridItemPatternInformation | 264 |
| GridPattern | GridPatternInformation | 282 |
| MultipleViewPattern | MultipleViewPatternInformation | 324 |
| RangeValuePattern | RangeValuePatternInformation | 367 |
| ScrollPattern | ScrollPatternInformation | 400 |
| SelectionItemPattern | SelectionItemPatternInformation | 424 |
| SelectionPattern | SelectionPatternInformation | 440 |
| TableItemPattern | TableItemPatternInformation | 465 |
| TablePattern | TablePatternInformation | 485 |
| TogglePattern | TogglePatternInformation | 547 |
| TransformPattern | TransformPatternInformation | 564 |
| ValuePattern | ValuePatternInformation | 600 |
| WindowPattern | WindowPatternInformation | 629 |

These getter-only public shapes are **views over current or cached automation state**, not independent stored-value carriers. For example retained DockPattern.cs:167 has internal `(AutomationElement el, bool useCache)` constructor and its DockPosition getter calls `_el.GetPatternPropertyValue(DockPositionProperty, _useCache)` at line 199. Retained AutomationElement.cs:505 calls `UiaCoreApi.UiaGetPropertyValue`; its nested information struct begins at 1360. Adding fake outer automation classes or getters returning defaults would invent behavior. Native/cache/provider work must precede these structures.

## Already present: do not duplicate

ClientSideProviderDescription and ClientSideProviderFactoryCallback are now real declarations in RPF.UIAutomationClient/Automation; IRawElementProviderSimple is in its genuine UIAutomationTypes owner. The prior inventory's clean conditional carrier is therefore complete as a source-presence lead. HierarchicalVirtualizationConstraints, ThemeMode, RibbonControlLength and Manipulator2D likewise exist. `already-present.txt` retains declaration locations, including `MSG` generated by `schema/browser-base-api.cs.template:39`. Other already-existing passive candidates include DpiScale, CharacterHit, MinMaxParagraphWidth, PixelFormatChannelMask, LocalValueEntry, ValueSource, GeneratorPosition, virtualization desired-size structs and CustomPopupPlacement. Existing source presence is not a new parity certification.

`current-lead-hits.txt` retains whole-name searches over src/schema for the seven follow-up leads and key dependencies; its matches are incidental PrintTicket text, PixelFormat source attribution, Rust ABI field uses and a BAML known-type name, with no missing-type declarations. No managed program, build, test, Git command, or live repository write was performed. All new files belong solely to this private packet. Coverage and runtime results are unmeasured; no source proposal is marked ready for validation or merge.
