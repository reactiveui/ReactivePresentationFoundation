# GTK folder dialog Native AOT smoke test

A fresh strict `net11.0` Linux x64 publish on Fedora 45 on 6 December 2026,
using SDK 11.0.100 and ILCompiler 11.0.0, failed native analysis and produced no
executable. The working checkout was based on `7081d52c4` and included unrelated
uncommitted changes. The retained log contained 440 IL3050 and 32 IL2026
analysis-error lines, including enum registration and XAML reflection paths.
These counts describe this checkout and invocation; they do not establish that
those diagnostics can be removed without preserving provider behavior.
The log is at `/home/rpf/rpf-folder-aot-7081.log` on the Fedora host.

On 6 December 2026, a strict `net11.0` Linux x64 publish of the working
checkout based on `a07cc8a6e88fbe5fa2f1cc4680dfb5e0ad01162c` failed with
SDK 11.0.100 and ILCompiler 11.0.0. Reported errors include `IL3050` in generated
runtime registration through `Enum.GetValues(Type)` and `IL2026` in XAML
reflection fallback paths. No smoke-test executable was produced. The checkout
included local changes and used a fresh artifacts directory, so this result is
not a controlled comparison with the older snapshots below. The emitted output
was truncated and does not support an exact diagnostic count.

A subsequent strict publish of the same working checkout reused the managed
build artifacts and forced native analysis through `StrictAotAnalysis.targets`.
It again failed without an executable. Its retained output at
`C:/Temp/rpf-folder-aot-net11-20261206.log` contains 472 distinct emitted
analysis-error lines: 440 `IL3050` and 32 `IL2026`. These counts describe this
command and checkout only; they do not indicate that replacing enum conversion
or disabling reflection would preserve WPF provider behavior.

A registered-only strict publish on Fedora 45 based on `786b2ac4` with the nullable Boolean converter preservation change overlaid failed with 626 emitted analysis-error lines and produced no executable. It no longer reported the converter's `NullableConverter` constructor diagnostic; other generated registration and reflection diagnostics remain. The [source-linked converter fixture](../../NullableBoolConverterAot/README.md) checks that bounded path independently and does not establish full folder-dialog Native AOT support.

On the subsequent `c9185ba9` baseline, a registered-only publish with the binding-list filter registration change overlaid failed with 625 emitted analysis-error lines. Comparing the logs removed only the `BindingListCollectionView.ApplyFilter` setter diagnostic. The [registry fixture](../../CollectionViewTypeRegistryAot/README.md) and [collection-view integration fixture](../../COHORTS.md) cover the bounded registered path; the full folder dialog still has no verified Native AOT executable.

A registered-only publish based on `12b7ecaf` with the explicit serializer-attribute reader overlaid also failed with 625 emitted analysis-error lines; its sorted analysis diagnostics matched that baseline. The source-linked [attribute reader fixture](../../ValueSerializerAttributeReaderAot/README.md) avoids broad registration for a caller-supplied `System.Type` reader, but the existing generator still emits broad registrations in the full dialog.

This opt-in TUnit executable exercises `OpenFolderDialog.ShowDialog` with a real GTK 3 chooser on a Linux display. It requires Native AOT, selects an existing folder through GTK, vetoes the first `FolderOk`, and checks the accepted result and both callback observations. Use fresh separate XDG directories for each run, before GTK or GLib has initialized:

A strict publish of the `5db97ddf` working checkout on Fedora 45 failed with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain. The publish retained managed build outputs, used the local restore configuration and forced native analysis through `StrictAotAnalysis.targets`. It emitted 482 analysis-error lines, including 334 `IL3050`, 92 `IL2111` and 38 `IL2026` lines, and produced no executable. Generated enum registrations still root dynamic-code-dependent APIs; expression serialization also reports an instance converter lookup. This result is specific to this checkout and command and is not directly comparable to the clean-archive counts below. No warnings were suppressed, and Windows runtime verification was unavailable.

A clean archive of `ac51e59ac` on Fedora with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain failed the default strict publish with 414 emitted analysis-error lines (including 283 `IL3050`, 92 `IL2111`, and 31 `IL2026`); no executable was produced. This measures that snapshot and configuration, not the later nonblocking history change.

A clean Fedora source archive of `b77448313` failed the default strict publish with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain. Its log contained 414 analysis-error lines, including 283 `IL3050`, 92 `IL2111` and 31 `IL2026` lines; no executable was produced. Repeating with the collection-view constant registration change yielded the same counts and also failed. These measurements apply only to those source snapshots and this configuration.

To evaluate the existing registered-only paths together, add `-p:RPFRegisteredOnlySmoke=true` to the publish command below. This experimental configuration disables the listed RPF reflection and dynamic-code fallbacks and requires registered `TypeDescriptor` types; it does not change the default smoke configuration or establish that every required type is registered. The configuration test checks the selected runtime switches in a managed run as well as in a successful Native AOT run.

The experimental configuration now also disables private-access type reflection. Private-access types must be registered and their invoked private members separately preserved; see [the focused fixture](../../XamlPrivateAccessAot/README.md). On Fedora 45, two strict publishes of the same `bc05db55` source, before and after this switch, failed with 630 and 629 analysis-error lines respectively. Both reran native analysis, and the private-access lookup `IL2026` was absent in the second run. Neither produced a verified chooser executable. Both default and registered-only managed smoke configuration checks passed, as did five managed private-access writer cases. Windows runtime and full dialog Native AOT support remain unverified.

The experimental configuration also disables attribute type-name reflection; applications must register each required lookup as described in [System.Xaml](../../../src/RPF.System.Xaml/README.md). Two Fedora 45 strict publishes of the same production source, before and after enabling that option in the smoke configuration, failed with 627 and 625 analysis-error lines. Both reran native analysis; the two attribute-name reflection `IL2026` lines disappeared in the second run. Neither produced a verified chooser executable. The focused registry and managed metadata tests do not establish that the dialog's required registrations are complete.

A clean Fedora WSL source archive of `bf4a231c2` failed the default strict publish with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain. A repeat, using the same archive and managed build outputs, reran native analysis and failed with 421 emitted analysis-error lines, including 283 `IL3050` and 92 `IL2111` lines; no executable was produced. The errors still include dependency-property descriptor special-method discovery. A registered-only replacement must preserve provider-projected reflection types, inherited and nonpublic method discovery, delayed nonpublic-method errors, and descriptor caching and retry behavior. Native AOT support for this dialog remains incomplete.

With registered descriptor convention lookup and generated known-empty registrations overlaid on that archive, a repeat strict publish emitted 417 analysis-error lines and did not report the four former special-method lookup diagnostics. It still failed and produced no executable. The [isolated registry fixture](../../DescriptorSpecialMethodAot/README.md) passes under Linux Native AOT; it does not verify the complete descriptor or dialog.

On a clean `91564a5d5` Fedora source archive, strict analysis emitted 417 errors. With registered attached-accessor
provider inputs and their generator changes overlaid, it emitted 415, without the two former accessor-input diagnostics.
The publish still failed and produced no executable; attached attribute reflection and other diagnostics remain.

On a clean `e449740f5` Fedora archive, strict analysis emitted 415 errors; after rebuilding with registered
attached value-type attribute input lookup, it emitted 414 without the former attribute-input diagnostic. The publish
still failed and produced no executable. Dynamic `AttributeProvider` name and member resolution remains incomplete.

An explicit registered-only `AttributeProvider` mapping path has since been added and validated in an isolated
[Native AOT fixture](../../AttributeProviderRegistryAot/README.md). A clean `b026a1df6` Fedora snapshot emitted 414
strict analysis errors before and after the change and produced no dialog executable. Automatic registration of
runtime-supplied names and full descriptor Native AOT validation remain incomplete.

A clean Fedora source archive of `f7b28251b`, with the combined switches added locally before publication, failed strict Native AOT analysis with 490 emitted IL error lines (295 IL3050 and 165 IL2111). A repeat with the opt-in project property and its configuration test overlaid, retaining managed build outputs, also failed with 490 IL error lines. No executable was produced. The archive used SDK 11.0.100-rc.3 and .NET 10.0.14; these results are not directly comparable with earlier runs that used other sources or switches.

A separate Fedora archive of `9be721f49`, published with the default smoke configuration and strict analysis, failed with 421 emitted IL analysis-error lines, including 283 IL3050 and 92 IL2111 lines. The compiler was 10.0.14 under SDK 11.0.100-rc.3. A second strict publish also failed after rerunning native analysis. No Native AOT executable was produced; the errors still include generated enum registration and reflection discovery.

The ordinary runtime-converter candidate path still emits enum registrations under the registered-only switch, independently of the dynamic-code guard used for serializer-only enum candidates. Those registrations preserve the current TypeDescriptor provider callback contract; removing them would leave enum conversion unregistered. A provider-compatible Native AOT solution is still needed.

A clean Fedora source archive of `36852b7cd`, published with SDK 11.0.100-rc.3 and .NET 10.0.14 Native AOT,
failed with 359 emitted trim and AOT analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines. No executable
was produced. This is a baseline for that exact revision and configuration, not evidence of full dialog AOT support.
The same archive with the later descriptor convention-cache and projected-reflection-type changes overlaid also failed
with 359 emitted analysis-error lines; the new reflection-type cache helpers were not named in the emitted diagnostics.
The existing descriptor method-discovery diagnostics remain, and this comparison does not prove trim safety.
With the subsequent lazy direct-descriptor and registered fallback changes overlaid, the strict publish still failed
with 359 emitted analysis-error lines. Neither the lazy resolver nor its configured fallback was named in the emitted
diagnostics. The isolated factory fixture and registered-only managed fixture cover only their documented paths.
With the strict component-model provider bootstrap also overlaid, a repeat publish emitted 359 analysis-error lines
and failed. This smoke configuration does not enable `TypeDescriptor.RequireRegisteredTypes`; the result does not
establish Native AOT support for that strict component-model path.
With the reflection-guarded registered extended descriptor also overlaid, the same publish still failed with 359
analysis-error lines. Reflection-disabled attached-property discovery remains incomplete; this comparison does not
establish Native AOT support for registered extended descriptors.
With the registered CLR-wrapper lookup overlaid on that snapshot, the strict publish failed with 357 analysis-error
lines; the earlier `IsDirectProperty` and `HasPublicOwnerProperty` reflection diagnostics were absent. Attached
accessor discovery and other descriptor, XAML and dynamic-code diagnostics remain, and no executable was produced.
With the subsequent attached-wrapper and registered accessor method changes overlaid, the same snapshot failed with
356 analysis-error lines. The previous `GetAttachedAccessor` method-enumeration `IL2075` was absent, but its provider
reflection-type `IL2072` errors remain. These overlays also include the wrapper identity change, so this count is not
an isolated measurement of the method registration change and does not establish end-to-end Native AOT support.
After generated owner method registrations were added to that snapshot, strict analysis initially reported 359
errors: the retained methods exposed one text split constructor diagnostic and two text formatting converter
diagnostics. With registered text split constructors and registered converter lookup also overlaid, the publish again
reported 356 errors and those three text diagnostics were absent. The publish still failed; no dialog executable was
produced, and the comparison does not establish Native AOT text editing or folder-dialog support.
With the subsequent generated text split registrations overlaid, the same strict snapshot still emitted 356
analysis-error lines and failed. The focused source-linked fixture verifies generated constructor registration, not
the complete dialog or text-editing pipelines.
With generated collection-view registrations also overlaid, the same strict snapshot again emitted 356
analysis-error lines and failed; no generated collection-view initializer was named in those diagnostics.
This comparison does not establish Native AOT support for the full collection view or dialog.
Extending that generator to direct default-view and collection-source inputs kept the same 356 analysis-error
lines in this snapshot. The publish still failed without producing a dialog executable.
Including direct binding and data-context list assignments likewise left 356 analysis-error lines in this
snapshot; the full dialog publish still failed.
Adding stable local-source and alias discovery to that snapshot also left 356 analysis-error lines; no dialog
executable was produced.

On the Fedora integrated source snapshot based on `98e62a882`, with the later schema generator changes overlaid and both
`RPF.XamlSchemaDynamicCodeFallbackEnabled` and `RPF.ReflectionFallbackEnabled` set to false at publish time,
three strict publishes failed: the baseline emitted 352 analysis-error lines; additionally disabling
`RPF.XamlValueConverterReflectionFallbackEnabled` emitted 351 and removed the converter constructor `IL2072` line;
instead disabling `RPF.ValueSerializerReflectionFallbackEnabled` emitted 447 and removed the two serializer discovery
`IL2026` lines. The serializer configuration emitted 73 `IL2111` lines attributed to a generated serializer registration
initializer, among other diagnostics. Disabling both converter and serializer fallbacks emitted 446 lines. These are
emitted-line counts for this snapshot and configuration, not distinct diagnostic counts. All four publishes failed,
so none verifies complete registrations or dialog behavior. The temporary switches used `Trim="true"`; the checked-in
smoke project and WPF-compatible defaults were not changed.

A strict Fedora publish on a snapshot based on `98e62a882`, with dictionary-entry task files overlaid and managed caches retained, disabled `RPF.XamlDictionaryEntryReflectionFallbackEnabled` and still failed with 358 emitted analysis-error lines. The two earlier `ReadDictionaryEntry` `IL2075` diagnostics were absent; other reflection and dynamic-code diagnostics remain. No new executable was verified. The [dictionary-entry fixture](../../XamlDictionaryEntryAot/README.md) covers only registered metadata lookup, not this full application.

A synchronized Fedora WSL source snapshot of `cc7c54e1c`, retaining managed build caches but forcing the fixture's native analysis to rerun, failed the strict publish with 361 emitted analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines. The errors include collection-view reflection fallback, generated registrations, XAML reflection and array dynamic-code paths. No new executable or chooser run was verified. The WPF-compatible collection-view reflection fallback remains enabled by default; applications opting into registered-only behavior must provide the required registrations.

On a clean Fedora source snapshot of `cbbfcbb3c`, a strict publish produced 365 analysis-error lines. With the registered representative-item property lookup applied to the same snapshot, a second strict publish produced 364 lines and no longer reported its instance `TypeDescriptor.GetProperties` diagnostic. Both failed; generic and custom runtime-type discovery and other diagnostics remain, and no Native AOT chooser run was verified.

With the subsequent registered type-descriptor lookup applied to that snapshot, a strict publish emitted 362 analysis-error lines and no longer reported the two generic item-type `TypeDescriptor.GetProperties(Type)` diagnostics. It still failed; custom runtime-type lookup and other diagnostics remain.

With the registered custom-type property reader applied as well, a strict publish emitted 361 analysis-error lines and no longer reported the custom-type `GetProperties` diagnostic. It still failed; the reader requires explicitly preserved metadata and the full folder-dialog Native AOT application remains unverified.

After aligning collection-view representative constructor selection with WPF on the same snapshot, a strict publish emitted 360 analysis-error lines and no longer reported the representative `TypeDescriptor.GetReflectionType` diagnostic. The publish still failed on constructor metadata, generic interface inference and other diagnostics.

A source archive of `e5bb25d22` on Fedora 45 WSL was published with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain. The strict publish failed and produced no executable. A second publish of that archive reran native analysis under the fixture's strict safeguard and emitted 365 analysis-error lines, including 279 `IL3050` and 30 `IL2111` lines. The counts describe that archive and command only; they do not establish Native AOT support.

The strict Native AOT publish currently fails on `main`. A clean Linux source snapshot of `48e06104f` produced 383 AOT and trimming errors with .NET 10.0.14 ILCompiler and no executable, so the earlier passing run below does not establish current Native AOT support. Most diagnostics are attributed to generated type registrations; separate XAML, binding, and property-descriptor paths also require attention. `TypeDescriptor.RegisterType<T>()` requires public-method preservation, which can root dynamic-code-dependent enum APIs. A replacement must preserve existing, subsequently added, and instance-specific type providers as well as converter behavior; replacing an enum converter alone has not been shown to resolve the registration diagnostics.

A synchronized source snapshot of `a05a93c78` on Fedora 45 WSL failed a fresh strict net10.0 Linux AOT analysis with SDK 11.0.100-rc.3 and ILCompiler 10.0.14. It emitted 364 analysis-error lines, including 274 `IL3050` lines attributed to generated registration initialization and `Enum.GetValues(Type)`, and 30 `IL2111` lines attributed to generated registration initialization. Schema reflection and collection-view paths also remain in the diagnostics. No executable was produced by this publish, so the chooser test was not run. The snapshot retained managed build caches, while the strict target forced native analysis to rerun. Its default switches differ from the opt-in snapshots documented in the inventory; the counts are not directly comparable.

A fresh archive of `a2e28b960` was published on Fedora 45 WSL with SDK 11.0.100-rc.3 and the .NET 10.0.14 Linux AOT toolchain using the strict command below. It failed with 356 emitted AOT and trimming diagnostic lines (353 distinct), including 277 `IL3050` and 30 `IL2111` lines, and produced no executable. Generated registrations, dynamic XAML type resolution and dependency-property descriptors remain among the reported paths. The archive had no Git metadata, so MinVer used its fallback version. This result supersedes earlier snapshot counts only for this exact source revision; it does not demonstrate Native AOT support.

With the registered default property-path name lookup applied to that same archive, the strict publish still failed and produced no executable. It emitted 353 analysis diagnostic lines (352 distinct), with 277 `IL3050` lines; the three earlier `PropertyPathTextConversion.ResolveType` `IL2026` lines were no longer reported. The archive comparison does not establish safety of the remaining paths or full converter support.

A clean Fedora source snapshot of `161e182d5`, built with SDK 11.0.100-rc.3 and the net10.0 Linux AOT toolchain, failed with 353 emitted analysis-error lines (350 distinct lines), including 275 emitted `IL3050` lines. A subsequent incremental publish exited successfully without repeating the analysis diagnostics and produced an executable; that executable passed the isolated X11 veto-and-accept smoke test under Native AOT. The incremental result does not replace the failing clean publish or prove that the reported trim and AOT issues are safe. This snapshot predates the subsequent dynamic collection visibility correction, so the result does not measure that correction.

The strict smoke project now removes its generated native object before each strict AOT compilation, preventing a failed analysis from being skipped by a later incremental publish. Two consecutive strict publishes of the same Fedora snapshot both reran analysis and failed with 353 error lines. This safeguard applies to this fixture; it does not fix the underlying diagnostics or remove previously published executables.

Separate clean Linux Native AOT probes showed `IL3050` for `System.Enum.GetValues(Type)` both when registering an enum with `TypeDescriptor.RegisterType<T>()` and when only preserving its public methods. Replacing an enum converter alone therefore does not remove this rooted API; a complete solution must also preserve the registered-provider and parsing contracts.

On a later Fedora source snapshot, a clean baseline produced 382 analysis errors. Matching the internal dependency-property adapter's trim annotations and suppressing three public override mismatches to preserve WPF 10.0.13 metadata reduced the subsequent publish to 376, with no `IL2046` errors. The public methods still use trim-sensitive operations, and the publish still failed.

Routing dictionary-key converter lookup through registered schema metadata removed its `IL2026` diagnostic in a later clean Fedora publish, which reported 375 analysis errors and still failed. After dictionary-key discovery was extended, a clean Fedora publish reported 377 analysis errors and still failed; additional generated enum registrations can root dynamic-code-dependent enum APIs. A subsequent clean publish after removing unused overload-key registrations also reported 377 errors. A focused external-key fixture passes as a Linux Native AOT executable. These focused fixtures do not establish Native AOT support for the full XAML writer.

A clean snapshot of `b74d306b0` produced 385 AOT and trimming errors. With the subsequent typed binding-markup identity change applied, the same strict Linux publish produced 382; the three former reflection diagnostics in the installed-value checks disappeared. Dependency-property lookup and many other reflection paths still fail, and neither publish produced an executable.

The `KeyTime` and `RepeatBehavior` converters use registered built-in converters for number and duration lookups, and `Duration` uses the registered instance lookup for formatting; a separate [focused Native AOT fixture](../../AnimationConverterAot/README.md) checks those paths and custom providers. The key, modifier and mouse-action value serializers and ParserContext XML whitespace conversion also use current registered converters; a separate [input serializer fixture](../../InputSerializerAot/README.md) checks provider behavior. Enum registration and the other registration and reflection diagnostics still prevent a strict folder smoke publish.

The read-only `CollectionViewSource` property registration helper propagates its property-type constructor preservation requirement. A Fedora strict publish no longer reports its former IL2067 diagnostic, but still fails on other diagnostics and does not produce a verified Native AOT smoke executable.

The private `DocumentViewer`, `DocumentViewerBase`, `FlowDocumentReader` and `Glyphs` registration helpers now propagate the same property-type requirement. A Fedora 45 strict publish of the working checkout based on `01697b58` rebuilt the framework and emitted 483 analysis-error lines; it did not report the four corresponding IL2067 warnings present in an earlier source revision's log. The differing revisions make the totals unsuitable for a controlled comparison. The publish failed and produced no verified chooser executable. Twenty-nine existing managed viewer, reader and glyph tests passed on Fedora against the rebuilt framework; Windows execution remains unverified.

Those document and glyph registrations now use concrete property types instead of annotated private helper parameters. A Fedora 45 strict publish of a working checkout based on `81d912bb`, using the source-built framework and forced native analysis, emitted 472 analysis-error lines. The earlier four IL2067 and subsequent eight IL2111 diagnostics associated with those helpers were absent. Source revisions and build options differ, so the totals are not a controlled comparison. The publish still failed and produced no verified chooser executable. Thirty-one focused document and glyph tests and a headless Wayland fixed-report showcase smoke passed; the Windows WPF showcase cross-built, while Windows and macOS execution and visual comparison remain unverified.

The private DataGrid property registration helpers now propagate their property-type constructor requirements. On Fedora 45, a strict publish of a working checkout based on `135a4a85` emitted 470 analysis-error lines; the two earlier DataGrid helper IL2087 diagnostics were absent, and no DataGrid helper IL2111 diagnostic appeared. The publish still failed and produced no verified chooser executable. The different revisions and build conditions make the totals unsuitable for a controlled comparison. Nine focused grid cases passed on Fedora; Windows execution remains unverified.

The XAML writer's array-extension comparison now uses registered vector types when the array dynamic fallback is disabled. A Fedora 45 strict folder-dialog publish of a working checkout based on `d79e063d` with `RPFRegisteredOnlySmoke=true` emitted 633 analysis-error lines and did not report an error in the array-type helper. It failed and produced no verified chooser executable. The source and switches differ from the earlier default publishes, so the totals are not a controlled comparison. A separate strict Native AOT fixture checks the registry, and the managed writer and showcase array example pass on Fedora; Windows runtime and full Native AOT support remain unverified.

With the writer's type-attribute reflection fallback also disabled, a Fedora 45 strict registered-only publish of a working checkout based on `0b274efb` emitted 630 analysis-error lines. The previous `GetWrapperTypes`, `ElementMarkupObject.Attributes` and `FrameworkElementFactoryMarkupObject.Attributes` type-attribute diagnostics were absent; the publish still failed and produced no verified chooser executable. Source and switch settings differ from the prior run, so the totals are not a controlled comparison. The [focused fixture](../../XamlWriterAttributesAot/README.md) records the provider-order limitation; Windows runtime and full Native AOT support remain unverified.

The XAML writer's null-default collection check now uses the same typed attribute lookup and equality as `AttributeCollection.Contains`. A Fedora 45 strict publish of the working checkout based on `4f1c6571` rebuilt the framework, reran native analysis and emitted 481 analysis-error lines; the earlier `NeedToWriteExplicitTag` call to `AttributeCollection.Contains` was not reported, and neither was an error in the replacement helper. The source revisions differ, so the total is not a controlled comparison. The publish still failed and produced no verified chooser executable. Forty-two non-explicit managed writer cases and the headless Wayland showcase smoke passed; the late-registration regression remains explicit and failing, and Windows execution remains unverified.

The writer's dictionary key-type lookup now uses the existing collection-schema interface registry. A Fedora 45 strict publish of the working checkout based on `5333bece` rebuilt the framework, reran native analysis and emitted 480 analysis-error lines. The previous direct `GetDictionaryKeyType` interface-scan diagnostic was absent; the registry's reflection fallback diagnostic remained because the default fallback was enabled. The source revisions differ, so the totals are not a controlled comparison. The publish failed and produced no verified chooser executable. Forty-five non-explicit managed writer cases and the headless Wayland showcase smoke passed; the late-registration regression remains explicit and failing, and Windows execution remains unverified.

```sh
dotnet publish validation/FileDialogs/AotSmoke/RPF.FileDialogs.AotSmoke.csproj -c Release -f net10.0 -r linux-x64 --self-contained true -p:IlcTreatWarningsAsErrors=true
data=$(mktemp -d /tmp/rpf-dialog-test-data-XXXXXX)
state=$(mktemp -d /tmp/rpf-dialog-test-state-XXXXXX)
config=$(mktemp -d /tmp/rpf-dialog-test-config-XXXXXX)
cache=$(mktemp -d /tmp/rpf-dialog-test-cache-XXXXXX)
RPF_FILE_DIALOG_NATIVE_TESTS=1 GSETTINGS_BACKEND=memory GDK_BACKEND=x11 G_FILENAME_ENCODING=UTF-8,ISO-8859-1 \
  TESTINGPLATFORM_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  XDG_DATA_HOME="$data" XDG_STATE_HOME="$state" XDG_CONFIG_HOME="$config" XDG_CACHE_HOME="$cache" \
  timeout 45s xvfb-run -a validation/FileDialogs/AotSmoke/bin/Release/net10.0/linux-x64/publish/RPF.FileDialogs.AotSmoke
```

Run inside an isolated display session, and remove the four temporary directories after the process exits. The test refuses to start GTK unless the data and state directories are distinct, fresh direct children of the temporary directory and GLib uses the specified data directory. Repeat for each runtime target. This covers only the exercised GTK folder-dialog path on that host.

The veto-and-accept test passed from a source snapshot of commit `d50ce8948` on Fedora 45 under WSL and isolated Xvfb, using the pinned SDK and a .NET 10.0.14 Native AOT runtime. The fixture also built on Windows with AOT publishing disabled. Windows Native AOT, Wayland, macOS and other dialog paths were not verified by that run.

On 6 December 2026, a strict Fedora 45 `net11.0` publish of the working
checkout based on `8730b1189` with `RPFRegisteredOnlySmoke=true` failed with
456 distinct analysis-error lines: 453 IL3050 and three IL2026. The three
trimming diagnostics concern the compiled component and root loaders used by
application, XPS and navigation paths. The earlier default-mode `FindClrType`
diagnostic was not present in this registered-only run. Its disabled reflection
fallbacks change the supported configuration, and differences in source and
options mean its counts are not a controlled comparison with the default run.
No published executable was produced or executed. The full log is outside the
repository at `/home/rpf/rpf-folder-aot-registered-20261206.log`.

On 7 December 2026, a fresh strict default-mode `net11.0` publish of the
uncommitted working checkout on Fedora 45 WSL used SDK 11.0.100 and the 11.0.0
Linux AOT toolchain. Its separate artifacts directory was
`/home/rpf/rpf-folder-aot-audit-20261207`. Native compilation failed with 472
analysis-error lines: 440 IL3050 and 32 IL2026. The log includes generated
registration paths rooting `Enum.GetValues(Type)` and XAML reflection fallback
paths. No published executable was found. The full log is outside the repository
at `/home/rpf/rpf-folder-aot-audit-20261207.log`. The shell wrapper did not
preserve the publish exit status, but the log records the native compiler's
exit code 1 and MSB3073. This run differs in source and configuration from the
registered-only run above and is not a controlled comparison. No dialog smoke
test was run, and Windows and macOS Native AOT remain unverified.

The 440 IL3050 lines in that log all name `Enum.GetValues(Type)`: 174 are
attributed to PresentationFramework generated registrations, 169 to
PresentationCore, 39 to WindowsBase, 31 to ReachFramework, 19 to
System.Printing and 8 to UIAutomationProvider. A separate managed WindowsBase
rebuild with generated files emitted showed enum converter registrations in the
main `converters` list, inside the reflection-fallback switch but outside the
dynamic-code guard. The generator currently classifies serializer-derived enum
candidates separately; its general `CollectType` candidates enter the main list.
The separate rebuild succeeded with zero warnings and errors; it was not an AOT
publish and does not prove that its source was identical throughout the earlier
publish. The emitted file is outside the repository at
`/home/rpf/rpf-generated-audit-20261207/RPF.Aot.Generators/RPF.Aot.Generators.RuntimeRegistrationGenerator/RpfRuntimeRegistrations.g.cs`.

`RuntimeTypeRegistration<T>.RegisterConverter` preserves public methods and
registers the type through `TypeDescriptor`, including forwarding typed
registration to later providers. The existing
`validation/InputSerializerAot/EnumProviderRegistrationTests.cs` exercises that
provider lifecycle in managed registered-only mode. Moving general enum
candidates behind the dynamic-code guard would omit those registrations under
Native AOT; it is not a complete fix. The .NET runtime discussion on
[inherited enum methods and Native AOT analysis](https://github.com/dotnet/runtime/discussions/112562)
explains why preserving enum methods can surface `Enum.GetValues(Type)` even
without an explicit call in generated code. An AOT-compatible solution still
needs to preserve converter selection, provider registration and parsing
behavior, and pass strict native analysis and the provider-lifecycle tests.
