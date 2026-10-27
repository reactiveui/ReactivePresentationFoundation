# ItemsControl item-property metadata (metadata330, completed in metadata332)

Native WPF reflection confirms that Items is getter-only ItemCollection, with Bindable(true), DesignerSerializationVisibility(Content), and internal System.Windows.CustomCategoryAttribute("Content"). ItemsSource has public get/set IEnumerable, Bindable(true), DesignerSerializationVisibility(Hidden), and the same custom category. Both reference contracts have oblivious nullable metadata. RPF now carries these property declarations.

The internal sealed custom category type derives from CategoryAttribute and retains an internal string constructor named name and a protected localization override. Its C# implementation follows UI-culture parents and supplies the content/navigation labels captured from all 13 native satellite cultures. The native selector chooses content only for the exact Content key and navigation otherwise.

The original audit mislabeled constructor enum value0 as Visible. Typed native reflection confirms Hidden; the source and TUnit cases were corrected before production acceptance. The original captured native primitive rows were correct.

## Same-source comparison

The same checked-in Program.cs was compiled against Windows WPF and RPF for net10/net11. All four 31-row outputs match; original UTF-8 SHA256 before Git normalization is E7B5FDEC7299EB1A1E5019F454B2447F045DBA65C4B30218882D3E8E7354F137. Rows cover property CLR accessors, nullable states, designer/bindable/category attributes, custom category type/constructor/override and all 13 installed satellite labels. This is a scoped property metadata comparison, not a complete ItemsControl API audit.

Native and RPF probes build Release with SDK11.0.100-rc.3.26522.148, zero warnings/errors. Native net10 uses the installed dotnet10 runtime and native net11 uses the isolated RC3 runtime. No desktop window was shown. Rpf.csproj records checkout-specific references; use separate output/intermediate paths when replaying.

## Analyzer resolution

SST2306 initially rejected the literal null branch in the oblivious ItemsSource wrapper. A suppression was requested but never added. The implementation now follows native delegation: ItemsControl.ItemsSource returns ItemCollection.ItemsSource, which exposes the stored applied source directly. This preserves null and rejected-source behavior, avoids reconstructing the applied source through SourceCollection/IsReadOnly, and compiles with all analyzers enabled. The pending suppression decision is no longer required.

## Verification

Fresh actual net10/net11 Presentation Release builds have zero warnings/errors, preserving nearest project props via CustomAfterMicrosoftCommonProps=C:/Temp/rpf-owner329-portable-after.props. TUnit DLLs run with --coverage --coverage-output-format cobertura --report-trx and dedicated C:/Temp/rpf-metadata332-* results.

Each target:6063 passed, retained Windows symlink privilege failure1 and expected native-dialog skip1. All six new metadata/culture cases pass; existing source rejection and retry cases remain intact. MTP inspected CustomCategoryAttribute coverage:14/25 lines and31/65 branches; the complete satellite labels are additionally exercised by the passing same-source comparison. No full-coverage claim is made. The previous HasItems increment's Skia408/SDK855 consumer gates passed both targets; this metadata-only increment reran Presentation and the native/RPF probes.

## Remaining work

The hasitems331 receipt retains native/RPF reentrant presence and local direct-insert/filter gaps. Full ItemCollection base/API/interface/notification ordering, binding-null source mode, ItemsControl lazy collection/accessor internals and remaining property metadata still need work. Generated-host reenable/retirement/public generator APIs, Control visual-state support, node-first tree walks, unattached initialization, other platform and native AOT cohorts remain incomplete. This increment does not establish full WPF parity.
