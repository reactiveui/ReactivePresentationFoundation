# Item presence and local-view refresh (hasitems331)

Adds native public ItemsControl.HasItems and HasItemsProperty: Boolean getter, Bindable(false), Browsable(false), a read-only dependency property, false default and FrameworkPropertyMetadata flags. Static initialization shares the existing ItemsControl constructor safely. Accepted item notifications publish presence before the protected item hook. A throwing presence callback leaves the item and flag committed and skips that hook, as native WPF does; a later clear recovers.

Logical enumeration now follows accepted HasItems. During first child initialization the item has a model parent and committed slot, but enumeration is empty. Filtering to an empty view hides logical enumeration while retaining model parents; restoring the view restores enumeration.

Local view refreshes previously lost notifications and could enumerate their own filtered projection as source. A private IList adapter now exposes raw local storage to the composed ListCollectionView and sends raw changes on a separate internal channel. Explicit projected refresh notifications reach the owner/public observers without feeding back into that source channel. Ordinary raw changes retain a single public publication. IsEmpty reads committed raw membership during raw publication, consistently with Count.

## Same-source native comparisons

The parity and logical programs were built against Windows WPF and RPF on net10/net11. All four outputs within each program match. Hashes refer to UTF-8 output before Git normalization.

| Program | Rows | SHA256 |
| --- | ---: | --- |
| parity | 15 | B615896937589F300EB09954F36E4099B4DEEE1DE07E5E812EC08B952F5C3A6E |
| logical | 4 | 266D0E3EBD245595F33876217C6AEA5E0F3893E7006A8FA804BAE4253F931893 |

The parity program covers declarations/metadata flags, read-only writes/binding, local add/remove/reset hooks, initialization, source-view filtering and local filter refresh. Logical covers initialization enumeration and hidden/visible model ownership. Probe builds report zero warnings/errors. Projects contain checkout-specific reference paths; use separate output/intermediate paths when replaying. No desktop window was shown.

The native-diagnostics and edge-diagnostics folders are broader controls, not passing parity programs. Edge outputs expose remaining reentrant publication state: native ends the captured nested clear with HasItems=true/count0, while RPF ends false/count0. Native local insertion under a false filter remains visible until explicit refresh; RPF still filters that new item immediately. Native source-publisher callback timing also differs from RPF's snapshot model. The throwing callback and later recovery rows do match. No tests were removed or suppressed to hide these gaps.

## Validation

SDK11.0.100-rc.3.26522.148, Release, actual net10.0/net11.0 targets. Builds preserve nearest Directory.Build.props via CustomAfterMicrosoftCommonProps=C:/Temp/rpf-owner329-portable-after.props. TUnit DLL execution uses --coverage --coverage-output-format cobertura --report-trx and dedicated result directories.

Presentation: 6057 passed, retained symlink privilege failure1 and native-dialog skip1 per target. All eight new cases pass each. Wpf.Skia:408 passed each. SDK:855 passed each. Presentation/Skia/SDK builds have zero warnings/errors.

MTP inspected current net10 coverage: ItemsControl183lines/177covered,108branches/98covered; ItemCollection294lines/234covered,191branches/127covered; private LocalItemSource18lines/6covered. HasItems getter, logical getter, owner collection handler, IsEmpty and local-view refresh handler are covered. Adapter editing/collection surface and wider view operations remain partially untested; no full-coverage claim.

Logs and TRX/Cobertura remain under C:/Temp/rpf-hasitems331-*. The earlier six-case run and failed local-view feedback attempt are superseded by the final accepted eight-case run; the feedback loop was fixed by composition before acceptance.

## Remaining work

- Reentrant item-presence publication, native local direct insertion/filter semantics, full ItemCollection CollectionView base/API/interface/notification order, source binding-null mode and deferred refresh behavior.
- Native visual-state invalidation callback on HasItems metadata: the broader Control/VisualStateManager machinery remains absent; this increment does not certify that behavior.
- Items/ItemsSource designer/nullability metadata patch, kept separately while SST2306 is assessed. Its receipt now correctly identifies DesignerSerializationVisibility.Hidden for ItemsSource (native constructor value0).
- Full native generated-host lifecycle and public generator/template APIs; node-first tree changes and unattached initialization; wider API/platform/native AOT parity.

The official ItemsControl source also provides structural context: https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs . Native outputs are the behavioral authority for this cohort. This scoped increment does not establish full WPF parity.
