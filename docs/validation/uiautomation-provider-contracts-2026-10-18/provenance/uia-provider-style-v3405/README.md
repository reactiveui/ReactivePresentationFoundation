# Provider interface style proposal v3405

Ready for root source review and strict four-TFM validation. The replacement tree contains exactly 25 Provider interface files; 24 differ from the captured live input, while IVirtualizedItemProvider was already conformant. No UIAutomationTypes file, project configuration, runtime body, or backend was changed.

Common changes: retain/add the repository copyright header before the retained .NET Foundation attribution; use file-scoped namespaces with a following blank line; normalize whitespace; keep short summaries on one line; capitalize and punctuate documentation; add missing parameter and non-void return documentation; format multiple parameters on separate lines. Interface member order is deliberately unchanged to preserve canonical COM slots and metadata order.

| Interface | Additional changes | Conditional suppression |
| --- | --- | --- |
| IDockProvider | Header, namespace | SST1201 on interface |
| IExpandCollapseProvider | Header, namespace | SST1201 on interface |
| IGridItemProvider | Namespace, concise property summaries | None |
| IGridProvider | Namespace, cell return docs, parameter layout | SST1201 on interface |
| IInvokeProvider | Header, namespace | None |
| IItemContainerProvider | Parameter layout | None |
| IMultipleViewProvider | Namespace, view-ID param docs, return docs | SST1201 on interface |
| IRangeValueProvider | Header, namespace, Boolean summary | SST1201 on interface |
| IRawElementProviderAdviseEvents | Parameter layout | None |
| IRawElementProviderFragment | Header, namespace, concise summaries, return docs | SST1201 on interface |
| IRawElementProviderFragmentRoot | Header, namespace, concise point/focus docs, parameter layout | None |
| IRawElementProviderHwndOverride | Header, namespace, concise override docs | None |
| IScrollItemProvider | Header, namespace | None |
| IScrollProvider | Header, namespace, Boolean summaries, parameter layout | SST1201 on interface |
| ISelectionItemProvider | Namespace, concise selection/property docs | SST1201 on interface; CA1716 on Select |
| ISelectionProvider | Namespace, concise selection/property docs, remove regions | SST1201 on interface |
| ISynchronizedInputProvider | Namespace, inputType param docs, concise summaries | None |
| ITableItemProvider | Namespace, header return docs | None |
| ITableProvider | Namespace, header return docs, property summary | SST1201 on interface |
| ITextProvider | Namespace, concise text-range docs, remove regions | SST1201 on interface |
| IToggleProvider | Header, namespace | SST1201 on interface |
| ITransformProvider | Parameter layout | SST1201 on interface |
| IValueProvider | Header, namespace, Boolean summary | SST1201 on interface |
| IVirtualizedItemProvider | Already conforms; replacement retained unchanged | None |
| IWindowProvider | Preserve all existing docs and declarations | SST1201 on interface |

The 15 SST1201 attributes justify the canonical WPF COM member order. The single CA1716 attribute justifies the required public Select name. All use System.Diagnostics.CodeAnalysis.SuppressMessageAttribute, conditional on CODE_ANALYSIS, rather than emitted UnconditionalSuppressMessage metadata or warning pragmas. There are no array-valued properties in these 25 interfaces, so no CA1819 suppression was added; CA1819 is also explicitly disabled by current repository configuration. No interface name required CA1711 suppression during source preaudit.

Pinned upstream provenance is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to the genuine WPF 10.0.13 evidence used by the integration packet. The 25 retained upstream files and MIT license are under `upstream/`; `upstream-source-provenance.tsv` preserves the integration packet's upstream hashes and original packet paths. Its candidate hashes describe the earlier integration packet, not this style proposal. Current baseline/proposal/upstream hashes are in their respective `*-sha256.txt` files.

Source review only: stripped declaration-token comparisons in `source-review/` match for all 25 before/after pairs after omitting documentation, using/namespace wrappers, whitespace/braces, regions, and the newly added conditional suppression attributes. This is not a compiler or metadata proof. Original public declaration signatures, base interfaces, parameter names, nullable-disable directives, GUIDs, ComVisible/InterfaceType attributes and MarshalAs targets remain unchanged. All proposed C# lines are at most 120 characters, with no trailing whitespace or remaining regions.

No managed program, build, test, syntax check, authored-script execution, Git operation, or live-product/document write was performed by this agent. Root owns strict validation and compiled API/metadata comparison. Source preaudit flagged GetFocus as a possible enabled CA1024 candidate; if reported, its canonical method shape needs a scoped suppression rather than conversion to a property. Product files were frozen when root began integration; later build-driven corrections belong to root.
