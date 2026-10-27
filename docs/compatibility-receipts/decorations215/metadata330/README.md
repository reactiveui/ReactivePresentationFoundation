# ItemsControl item-property metadata (metadata330)

Native WPF net10/net11 reflection confirms that Items is getter-only ItemCollection, with Bindable(true), DesignerSerializationVisibility(Content), and internal System.Windows.CustomCategoryAttribute("Content"). ItemsSource has public get/set IEnumerable, Bindable(true), DesignerSerializationVisibility(Hidden), and the same custom category. Both reference contracts have oblivious nullable metadata.

The custom category type is internal sealed, derives from CategoryAttribute, has an internal string constructor named name, and overrides protected virtual GetLocalizedString. Native localization returns the content category only for the exact Content selector and the navigation category otherwise. The probe includes all 13 satellite cultures present in both native runtime installations. Its complete 31-row outputs match across net10/net11; SHA256 of the recorded UTF-8 output is E7B5FDEC7299EB1A1E5019F454B2447F045DBA65C4B30218882D3E8E7354F137 before Git line-ending normalization.

NativeProbe.csproj was built Release with SDK11.0.100-rc.3.26522.148, zero warnings/errors; native net10 ran with the installed dotnet10 runtime and native net11 with the isolated RC3 runtime. No desktop window was shown. Native.csproj is the reproducible project copy; Rpf.csproj records checkout-specific reference paths for the later comparison. Use separate output/intermediate paths.

## Pending implementation

A C# property metadata patch, internal category implementation with culture-parent fallback, and six TUnit cases are prepared in the working tree. They are not yet accepted or committed as production changes. The build rejects the native ItemsSource null-returning oblivious signature with SST2306. Returning an empty collection would break captured native behavior; a property-scoped documented suppression was requested under repository AGENTS.md and is pending. No suppression has been added. The last accepted implementation is owner329 (0aeecd362c03f655271bf01a8b7f1af04fee7b66), whose seven-module matrix is recorded separately.

After the decision, finish the actual dual-target build, same-source RPF comparison and TUnit/MTP validation before committing the metadata implementation. This receipt currently provides native evidence only and does not claim RPF metadata parity.

## Lifecycle audit follow-up

The independent read-only audit confirms that composed-host false/true transitions clear children without dirtying ItemsControl. Clean controls then skip refresh; native host328 requires lazy Children-triggered regeneration, including retained collection identity. A next patch must handle recursion/factory exceptions and preserve native disable-during-preparation continuation. Group retirement discards registered GroupItem owners in current source, but its exact native contract still requires a dedicated probe.

Interpretation correction: the original native row records constructor argument 0 for ItemsSource serialization visibility. Typed native reflection confirms that 0 is Hidden; the initial audit mislabeled it Visible. The pending implementation and tests now use Hidden. The captured primitive native output itself was correct.
