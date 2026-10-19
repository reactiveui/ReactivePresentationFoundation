# Reactive Presentation Foundation (RPF)

The [client-side provider description](docs/client-side-provider-description.md) adds the complete managed struct and callback contract: four-target builds, 22 focused cases, exact public reference/runtime metadata and 100% executable line and branch coverage pass.

The [resize and packaging event data](docs/guides/simple-event-carriers.md) add two payload classes and their delegates, with exact public reference/runtime metadata, typed caller checks and complete executable line coverage. Official PresentationCore behavior remains unverified because its module initializer requires DirectWriteForwarder on this Linux host.

The [enum baseline](docs/wpf-enum-baseline.md) records all 310 scoped public top-level enum definitions in their expected owners. The [UI Automation provider contracts](docs/wpf-uiautomation-provider-contracts.md) supply 27 interfaces with 110 abstract members: four-target builds, genuine-runtime metadata comparison, callable binding and zero-body proofs pass. The [theme enum contracts](docs/wpf-theme-enum-contracts.md) add seven declarations across six owners with verified [SDK admission](docs/validation/theme-sdk-admission-2026-10-18/README.md). Exact reference and Printing runtime metadata differences remain recorded.

The [enum owner admission record](docs/validation/enum-sdk-admission-2026-10-18/README.md) covers 46 new declarations across [ReachFramework](docs/wpf-reach-enum-contracts.md), [Printing](docs/wpf-printing-enum-contracts.md), and [UI Automation Client/Provider](docs/wpf-uiautomation-client-provider-enums.md): four-target builds, 11 SDK selection tests, 18 admission tests, genuine-reference caller binding, and complete changed-code coverage. Four reference COM differences and 14 Printing runtime flag differences remain explicit gaps.

The [managed contract record](docs/validation/managed-contracts-2026-10-18/README.md) retains passing full builds, 63 focused tests and complete-file coverage for [inertia wrappers](docs/presentationcore-inertia-behaviors.md), [ValueSource](docs/value-source.md), [XML attributes](docs/xml-attribute-properties.md), the [hierarchical virtualization interface](docs/guides/hierarchical-virtualization-interface.md) and [ValidationError alignment](docs/validation-error.md). All seven public types match genuine runtime metadata; XmlAttributeProperties preserves a reference-only flag difference. Genuine Windows behavior remains unverified.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/rpf-header-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/rpf-header-light.svg">
  <img alt="Reactive Presentation Foundation — Build once. Run everywhere. Reactively." src="assets/branding/rpf-header-light.png" width="1200">
</picture>

**Build once. Run everywhere. Reactively.**

## WPF feature structure and development status

The [Windows native clipboard repair record](docs/validation/windows-clipboard-repair-2026-10-17/README.md) retains 21 passing focused Rust tests and the independent changed-source coverage gate (98.6207% lines, 100% branches). Actual Windows clipboard runtime validation remains pending.

RPF lets WPF application and control-library source select Microsoft WPF on Windows or an independently authored portable runtime through `RPF.Sdk`. The portable implementation combines C#, an XML XAML compiler, ReactiveUI.Primitives, CPU Skia rendering and Rust desktop adapters. **Development preview: portable WPF compatibility is incomplete.** Native Windows builds use Microsoft WPF.

### Implemented and checked within a defined scope

“Implemented” means the linked scenarios exist and have scoped evidence. It does not mean the entire WPF feature family is complete.

| WPF feature area | Available portable behavior | Consumer guide |
| --- | --- | --- |
| Application, windows and dispatcher | Generated startup, ownership, Loaded/Unloaded, close/shutdown contracts, dispatcher operations and exception handling | [Startup and lifetime](docs/consumer/compatibility-evidence.md#application-binding-ownership-and-custom-control-contracts), [reactive scheduling](docs/consumer/reactive-programming.md) |
| Properties and inheritance | Dependency properties, metadata, local/current values, coercion, inherited values and Freezable resources | [Property and API contracts](docs/consumer/compatibility-evidence.md), [reactive storage](docs/consumer/reactive-programming.md) |
| XAML and reusable libraries | Supported App/Page XAML, generated members, dictionaries, events, component URIs, supported BAML and binary loading | [SDK migration](docs/consumer/getting-started.md), [XAML and libraries](docs/consumer/controls-and-xaml.md) |
| Layout and controls | Panels, decorators/content, buttons, selectors/lists/tabs, ranges, scrolling, menus and desktop interaction controls | [Control catalog and limits](docs/consumer/controls-and-xaml.md), [full ledger](docs/control-compatibility.md) |
| Bindings and collections | Runtime Binding, INPC paths, source/target updates, converters, relative sources, observable items | [Binding and resources](docs/consumer/controls-and-xaml.md#bindings-resources-and-templates-in-practice) |
| Resources, styles and templates | Merged dictionaries, StaticResource/DynamicResource, implicit/explicit styles, setters/triggers, control/data templates | [XAML guide](docs/consumer/controls-and-xaml.md), [scoped evidence](docs/consumer/compatibility-evidence.md) |
| Text, fonts and documents | Text editing, font fallback, partial FlowDocument/RichTextBox editing, formatting, clipboard and stream formats | [Text and RichText](docs/consumer/text-and-documents.md) |
| Drawing and animation | Retained CPU Skia drawing, brushes, clipping, headless PNG output and independent leaf animations | [Controls and drawing](docs/consumer/controls-and-xaml.md), [animation](docs/consumer/reactive-programming.md#leaf-animations) |
| Geometry values and transforms | Mutable coordinates, displacements, sizes and bounds, affine transformations, converters and XAML serializers | [Point](docs/point-contracts.md), [Vector](docs/vector-contracts.md), [Size](docs/size-contracts.md), [Rect](docs/rect-contracts.md), [Matrix](docs/matrix-contracts.md) |
| Browser | Provider-backed WebBrowser, navigation, input, tabs/popups, script and selected WebGL/WebAudio scenarios | [Browser deployment and limits](docs/consumer/browser-media-and-3d.md) |
| Media and 3D | Provider-backed transport/clocks, MediaElement, Media3D scene/math contracts, picking and optional Vulkan viewport rendering | [Media and 3D](docs/consumer/browser-media-and-3d.md) |
| Reactive APIs | ReactiveProperty storage, effective-value/event streams and dispatcher-backed ReactiveUI.Primitives `ISequencer` | [Reactive programming](docs/consumer/reactive-programming.md) |
| Developer workflow | SDK selection, .NET 8–11 assets, RID publishing, local packages, native WPF design-time route and Rider/VS Code preview plugins | [Platforms and frameworks](docs/consumer/platforms-and-targeting.md), [editors/designers](docs/consumer/designers-and-mobile.md) |

### In development or awaiting validation

| Area | Current boundary |
| --- | --- |
| Complete WPF API and behavior parity | Many types/members remain missing or partial; declarations and test counts do not establish behavioral completeness. See the [inheritance-ordered work list](docs/api-parity-worklist.md), [control ledger](docs/control-compatibility.md) and [roadmap](docs/desktop-compatibility-backlog.md). |
| Compiled bindings | The compiler emits C# for supported XAML but bindings use the runtime binding engine. Typed `x:Bind` / `x:DataType` compiled bindings are not supplied. |
| Full document/input/rendering model | Complete document structures/printing, accessibility/automation, IME, interop, virtualization, arbitrary markup/BAML, effects and full animation/clock trees remain incomplete. |
| Desktop engine coverage | Windows and Linux have scoped portable validation; current external browser/media/viewport engine evidence is Linux-specific. macOS and untested ARM engine execution remain unverified. Six RID names or adapter packages are not proof of working engines on all six targets. |
| Designers and hot reload | Native WPF design-time selection and Rider/VS Code portable preview plugins are available. Plugin previews cover the supported portable subset; application hot reload and complete designer parity remain unverified. |
| Android and iOS | Experimental roadmap work after desktop compatibility; no supported mobile SDK/deployment workflow is supplied. |
| Distribution | Obtain preview packages from verified GitHub Actions artifacts or build a local feed. NuGet publication is not enabled by default. |

The pinned [API inventory](docs/validation/api-parity-inventory-f71c/README.md) at `f71c0be1` records 380 of 2,428 WPF type identities present, with 2,048 absent; 5,227 SDK-signature and 4,928 stricter declaration matches among 37,100 reference rows. This dated snapshot includes accessors and predates later slices. The [element inventory](docs/wpf-control-compatibility.json) separately records 185 entries: 53 partial, 132 missing, none complete. Use [scoped implementation evidence](docs/consumer/compatibility-evidence.md) and its raw receipts for later changes.

The [current declaration baseline](docs/api-parity-baseline.md) points to the [accepted typography snapshot](docs/api-parity-baseline-2026-10-18-v2534.md): 880 of 2,428 type names present and 1,548 absent within six frozen candidates; 9,604 SDK-signature and 9,363 strict declared-row matches among 37,100 reference rows. CharacterMetrics is outside this frozen cohort. See the [provenance dossier](docs/validation/api-parity-inventory-v2534/README.md) for the actual 22-reference/six-candidate scope and owner/alias limitations. Declaration counts establish no functional percentage or complete-type certification; behavior and platform execution require separate verification.

The [manipulation and inertia processor acceptance record](docs/validation/manipulations-processors-2026-10-17/README.md) advances actual-source acceptance to all 15 types and 171 owner rows on Linux/.NET 10. Three complete genuine caller comparisons pass all 11,684 observations; every changed executable file passes both 98% coverage gates. All four target frameworks build, while strict .NET 8/9/11 comparisons retain 42 BCL assembly-version differences each. [Verified local package delivery](docs/validation/manipulations-package-delivery-2026-10-17/README.md) now covers the 21-package version-538 feed: 60 SDK cases and 50 CLI tests, with separate archive/metadata guards; full release acceptance remains HOLD.

## Consumer guide map

The shared-source [MultiBinding workspace sample](samples/MultiBindingParitySample/README.md) composes live name editors, summaries and item templates in two independent workspaces. Its [validation routes](validation/MultiBindingParitySample/README.md) cover Windows WPF, Windows Portable, WSL2 X11/Wayland and native Linux with deterministic semantic receipts; the [19 October evidence](docs/validation/multi-binding-parity-2026-10-19/README.md) retains four passing local routes and Windows typed-input parity.

The [WPF enum declaration guide](docs/wpf-enum-contracts.md) lists six WindowsBase enums with exact reference and runtime metadata validation in the [dated evidence](docs/validation/windowsbase-enums-2026-10-18/README.md). Separate guides cover [three Ribbon enums](docs/wpf-ribbon-enum-contracts.md) and [RightsManagementFailureCode's 94 named values](docs/wpf-rights-management-failure-code.md). These are declaration contracts; they do not establish Ribbon control behavior or rights-management services.

The [Binding consumer guide](docs/consumer/controls-and-xaml.md#bindings-resources-and-templates-in-practice) links the [compiler follow-up evidence](docs/validation/binding-compiler-followups-2026-10-18/README.md): duplicate attached-assignment diagnostics and nested converter resource lookup, including generated-consumer compilation and execution. These checks do not expand supported Binding syntax or establish full WPF binding parity.

The [FamilyTypefaceCollection guide](docs/family-typeface-collection.md) explains mutable face storage, equality-based lookup, copying and live enumeration. Its [validation record](docs/validation/family-typeface-collection-2026-10-18/README.md) retains passing portable and actual-main results, bounded source/output binding, and the shared archive status (`PASS, independent review V2955`). This scope supplies no public construction or FontFamily owner path.

The [FontFamilyMap guide](docs/font-family-map.md) explains standalone Unicode ranges, language/target storage and scale validation. Its [validation record](docs/validation/font-family-map-2026-10-18/README.md) retains passing portable and actual-main results, bounded source/output binding, and the shared archive status (`PASS, independent review V2955`). Composite-font ownership and native font integration remain outside scope.

The [CharacterMetrics guide](docs/character-metrics.md) covers invariant metric strings, atomic validation, mutable values and canonical equality/hash behavior. Its [dated validation record](docs/validation/character-metrics-2026-10-18/README.md) records passing net10.0 compilation, actual-product behavior, exact metadata, 140-check genuine-reference replay and whole two-file coverage. Public device-font dictionary ownership is covered by the FamilyTypeface guide below; formatter integration remains outside scope.

The [CharacterMetricsDictionary guide](docs/character-metrics-dictionary.md) covers BMP device-font storage, generic and nongeneric collection behavior, snapshots and enumeration. Its [dated validation record](docs/validation/character-metrics-dictionary-2026-10-18/README.md) records passing integrated net10.0 tests, exact metadata, 160-check genuine-reference replay and whole two-file coverage. The dictionary has no public constructor; the FamilyTypeface guide below covers its public owner path. Source-only evidence sealing and independent extraction review passed.

The [FamilyTypeface guide](docs/family-typeface.md) covers public face construction, mutable metrics, adjusted names and real device-font dictionary ownership. Its [dated validation record](docs/validation/family-typeface-2026-10-18/README.md) records strict net10.0 compilation, 14 passing main-project tests, exact raw metadata, 158-check genuine-reference replay and 100% whole three-file coverage. Source-only evidence sealing and independent extraction review passed; font loading, shaping and formatter integration remain outside scope.

The [LanguageSpecificStringDictionary guide](docs/language-specific-string-dictionary.md) covers real mutable/read-only backing, generic and nongeneric collections, copying and live views. Its [dated validation record](docs/validation/language-specific-string-dictionary-2026-10-18/README.md) records a strict installed-main build, nine passing main tests, exact metadata, ten-section genuine-SDK caller replay, 28 exact-cause negative controls and 100% whole two-file fixture coverage. [Post-seal acceptance](docs/validation/language-specific-string-dictionary-2026-10-18/POSTSEAL-ACCEPTANCE.md) binds the immutable source-only archive, passing root main context and fresh independent final review; public FontFamily/Typeface ownership and native font behavior remain outside scope.

The [text run typography guide](docs/text-run-typography-properties.md) covers the 43-getter abstract contract, protected cache invalidation and bounded internal feature representation. Its [scoped validation record](docs/validation/text-run-typography-properties-2026-10-18/README.md) records actual-product behavior, exact public metadata, 107-check genuine-reference consumer replay and whole new-file executable coverage. Font-feature production, shaping and formatter integration remain outside scope.

The [foundation ownership and migration guide](docs/foundation-ownership.md) describes canonical WindowsBase, the unsigned legacy shim and dependency-only Facade. Its [dossier](docs/validation/foundation-ownership-2026-10-18/README.md) records passing four-TFM strict builds, 20 consumer compile cases, 16 package runtimes, the unchanged 80-check legacy caller, 16 SDK evaluations, full selected managed DLL provenance and final changed-tool coverage of 185/188 lines and 128/130 branches. The migration closes all nine [NumberSubstitution](docs/number-substitution.md) raw owner differences; its original dossier retains its frozen actor results. Source is installed in the main working tree. Actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending.

The [project runtime identity guide](docs/project-runtime-identity.md) explains the SDK 11 project-name/output-name mismatch that can make canonical typed-attribute binding fail after a successful build. The [bounded repair record](docs/validation/project-runtime-identity-2026-10-18/README.md) retains the failing baseline, passing build/publish and clean custom-output probes, restored main-project filters and 28 passing actual-task tests with 100% whole new-file line/branch coverage.

The [collapsed range guide](docs/text-collapsed-range.md) covers the sealed result payload, unrestricted signed values, exact width-bit storage and inherited reference identity. Its [scoped validation record](docs/validation/text-collapsed-range-2026-10-18/README.md) records actual-product tests, exact public metadata comparison, twelve bounded genuine-reference public-shape/null-path checks and whole new-file coverage. Public construction, a populated-range producer and formatter integration remain absent.

The [embedded object metrics guide](docs/text-embedded-object-metrics.md) covers the constructor, exact double-bit storage, reference identity and derivation of TextEmbeddedObjectMetrics. Its [scoped validation record](docs/validation/text-embedded-object-metrics-2026-10-18/README.md) records actual-product tests, exact public metadata comparison, 38-check genuine-reference consumer replay and whole new-file coverage. Embedded-object production, glyph measurement, layout and native formatter integration remain outside scope.

The [TextTabProperties guide](docs/text-tab-properties.md) covers the four-argument tab-stop data carrier and existing alignment enum. Its [scoped validation record](docs/validation/text-tab-properties-2026-10-18/README.md) records actual-product tests, exact public metadata comparison, 40-check genuine-reference consumer replay and whole new-file coverage. Tab calculation, shaping and native formatter integration remain outside scope.

The [paragraph width guide](docs/minmax-paragraph-width.md) covers default values, component equality and XOR hashing for MinMaxParagraphWidth. Its [scoped validation record](docs/validation/minmax-paragraph-width-2026-10-18/README.md) records actual-product tests, public metadata comparison, genuine-reference consumer replay and whole new-file coverage. Formatter integration and a public nondefault-value producer remain absent.

The [CharacterHit guide](docs/character-hit.md) covers signed component storage, value equality and XOR hashing. Its [scoped validation record](docs/validation/character-hit-2026-10-18/README.md) records actual-product tests, exact public metadata comparison, genuine-reference caller replay and whole new-file coverage. Text layout and hit-testing integration remain outside this contract.

The [logical tree traversal guide](docs/logical-tree-traversal.md) and [accepted record](docs/validation/logical-tree-traversal-2026-10-18/README.md) cover five helper methods and the FCE.LogicalChildren hook: strict build, genuine SDK caller, raw scoped metadata equality and 100% whole new-file line/branch coverage. The source-only archive is independently verified. BringIntoView, document-range generation and full FCE/helper parity remain outside acceptance.

[Horizontal key tip placement](docs/key-tip-horizontal-placement.md), [vertical key tip placement](docs/key-tip-vertical-placement.md), and [Ribbon popup dismissal mode](docs/ribbon-dismiss-popup-mode.md) have an [accepted declaration-contract record](docs/validation/ribbon-enum-contracts-2026-10-17/README.md): raw metadata equality, 185 rejected metadata mutations and three passing isolated genuine-reference callers. The source-only archive is independently verified. Executable coverage is N/A; key tip placement and popup dismissal behavior remain outside acceptance.

The [KeyTip accessed event data guide](docs/key-tip-accessed-event-args.md) and its [validation dossier](docs/validation/ribbon-key-tip-accessed-event-args-2026-10-18/README.md) cover the passive event carrier and typed delegate. `RPF.Ribbon` directly references `RPF.PresentationCore` for `RoutedEventArgs`; four strict target builds, 4 focused tests, 100% changed executable-line coverage, runtime metadata equality, and the documented two-accessor REF projection difference passed. `KeyTipService`, routed-event production, and Ribbon UI behavior remain outside this scope.

The [ResourceDictionaryInfo guide](docs/resource-dictionary-info.md) and its [validation dossier](docs/validation/resource-dictionary-info-2026-10-18/README.md) cover the passive information carrier in physical `PresentationFramework`. Consumers can read supplied values, while construction remains internal and the Loaded/Unloaded event payloads, `ResourceDictionaryDiagnostics`, event production, resource loading/unloading, and Windows UI behavior remain outside this scope.

[Calendar mode changes](docs/calendar-mode-changed-event-args.md), [rendering timestamps](docs/rendering-event-args.md), and [download progress](docs/download-progress-event-args.md) have standalone event-payload guides and a shared [accepted validation record](docs/validation/media-event-payloads-2026-10-17/README.md). The record covers raw metadata equality, 17 passing payload and incoming RuntimeXamlServices cases, three passing official-reference callers, and complete new-file line coverage. Rendering and download constructors are internal and reflected only in the standalone fixture; Calendar, CompositionTarget and bitmap event producers and full WPF parity remain outside acceptance. The source-only evidence archive is independently verified.

The [Application host admission guide](docs/application-host-admission.md) and [accepted validation record](docs/validation/application-host-admission-2026-10-17/README.md) cover the managed host foundation: strict build passed in 50.76 seconds with no warnings or errors, 79 tests passed with none skipped, and all 12 selected methods reached 108/108 lines and 52/52 branches (100%). The source-only archive is independently verified. The separately accepted [Startup integration](docs/application-startup-lifecycle.md) extends these managed host seams; native hosting remains outside acceptance.

The [Application Startup guide](docs/application-startup-lifecycle.md) and [accepted validation record](docs/validation/application-startup-2026-10-17/README.md) cover event subscription, the protected raiser, process arguments and queued startup before default content resolution. RPF reserves an inactive constructor operation and promotes it to `Send` on host admission; this is an adaptation, not a promise of literal WPF constructor scheduling. The Startup source-only evidence archive is independently verified. Native hosting, operating-system session notifications and whole-WPF lifecycle parity remain outside acceptance.

The [Application Exit integration record](docs/validation/application-exit-2026-10-17/README.md) retains selected-member raw metadata equality, 12 passing portable lifecycle tests, a genuine-reference caller and 100% whole changed-method line/branch coverage. Its evidence archive is independently extracted and verified; whole-Application and OS lifecycle parity are outside this scope.

The [Application SessionEnding guide](docs/application-session-ending.md) and [accepted validation record](docs/validation/application-session-ending-2026-10-17/README.md) cover event subscription and the protected raiser: six passing tests, raw metadata equality, an official-reference-compiled caller, 145 rejected mutations, and 10/10 lines plus 2/2 branches covered. The source-only evidence archive is independently verified; operating-system notifications remain outside acceptance.

The [TextBox wrapping guide](docs/textbox-wrapping.md) and [accepted validation record](docs/validation/textbox-wrapping-2026-10-17/README.md) cover editable visual lines, source offsets, selection and caret navigation: 26 passing tests, raw metadata equality, an official-reference-compiled caller, 107 rejected mutations, and whole four-file coverage of 262/264 lines and 155/158 branches, passing both 98% gates. The source-only evidence archive is independently verified; complete text-engine and native rendering fidelity remain outside acceptance.

The [focus eligibility and control guide](docs/focus-eligibility-contracts.md) covers queued focus repair, detach cleanup, control defaults and TextBox insets. Its [bounded validation record](docs/validation/focus-eligibility-2026-10-17/README.md) retains 115 passing private-fixture actual-product tests, whole changed-member coverage and a verified evidence archive for the frozen actor.

The [Linux popup scaling and local geometry guide](docs/wayland-popup-scaling.md) describes the bounded native geometry contract, its Linux validation, and remaining platform limits.

The latest [03:13 UTC hourly producer/consumer receipt](docs/validation/hourly-regression-2026-10-17-0313/report.md) records 2,884 passing Linux .NET 10 tests and two successful samples against 1,021 pinned files, with source/input and producer/copy hash guards for the enum, CSV and official Extensions composition. Focused declaration/behavior receipts retain their separate scope.

The optional [Linux D-Bus transport](docs/linux-dbus.md) supports session, system, and explicit-address connections for applications and headless libraries through `RPFEnableLinuxDbus=true`. See the [SDK options](docs/consumer/sdk-and-packages.md) and [console sample](samples/LinuxDbusProbe/README.md). This transport is a foundation for future AT-SPI2 integration; it does not expose an accessibility tree.

The [live-shaping interface ownership guide](docs/live-shaping-interface-ownership.md) records direct canonical WindowsBase ownership, the required rebuild for old RPF.WindowsBase-qualified consumers, and bounded dispatch validation without a genuine WindowsDesktop runtime oracle.

Recent upstream contracts include [HeaderedContentControl layout](docs/guides/headered-content-layout-dispatch.md), [explicit-source nonvisual OneWay binding](docs/nonvisual-oneway-binding.md), [group descriptions](docs/group-descriptions.md), and the [collection-view interface](docs/collection-view-interface.md). Markup additions cover [TypeExtension](docs/type-extension.md), [StaticExtension](docs/static-extension.md), [NullExtension](docs/null-extension.md), and [ValueSerializer base contracts](docs/guides/value-serializer-base-contracts.md). The [runtime attribute audit](docs/validation/public-runtime-attributes/README.md) records further compatibility prerequisites. Each linked guide scopes its validation and remaining limits.

Foundation changes include [dispatcher synchronization contexts](docs/dispatcher-synchronization-context.md), [explicit dispatcher frames](docs/dispatcher-frames.md), and [canonical data-context event payloads](docs/framework-element-data-context.md). Markup additions supply [IXamlNameResolver](docs/xaml-name-resolver.md), [Reference lookup through supplied resolvers](docs/reference-extension.md), and the [FrameworkContentElement.Name dependency property](docs/framework-content-element-name.md). Each guide records its verification and remaining limits; the earlier [continuation checkpoint](docs/validation/parity-continuation-2026-10-16/README.md) retains the initial context, event and resolver evidence.

Recent scoped contracts cover [attachable member identifiers](docs/attachable-member-identifier.md), [attached-property services](docs/attached-property-services.md), [XAML node types](docs/xaml-node-type.md), [node streams and buffers](docs/xaml-node-pipeline.md), [background XAML readers](docs/xaml-background-reader.md), [object event arguments](docs/xaml-object-event-args.md), the [XAML exception family](docs/xaml-exception-family.md), and [writer settings](docs/xaml-writer-settings.md). Conversion and layout guides cover [Visibility](docs/visibility-enum.md), [ValueConversionAttribute](docs/value-conversion-attribute.md), [GridLength](docs/grid-length.md), its [converter](docs/grid-length-converter.md), [BooleanToVisibilityConverter](docs/boolean-to-visibility-converter.md), [AlternationConverter](docs/alternation-converter.md), and [ExpressionConverter](docs/expression-converter.md). Each guide retains its own evidence and limits; these links do not refresh the dated declaration baselines.

Further API contracts document [data synchronization callbacks and unavailable values](docs/data-synchronization-contracts.md) and the scoped namespace storage and lookup behavior of [XmlnsDictionary](docs/xmlns-dictionary.md). Each guide describes its own validation scope and limits.

Value and conversion guides cover [DependencyPropertyConverter qualified-name conversion, identity conversion and discovery](docs/dependency-property-converter.md) and [CornerRadius hashing and invariant formatting](docs/corner-radius-values.md). CornerRadius acceptance covers only `GetHashCode()` and `ToString()`; each guide retains its scoped evidence and limits.

[Date-picker validation event arguments](docs/datepicker-validation-event-args.md) cover the event-data primitive without DatePicker control integration. [Selection change event arguments](docs/selection-changed-event-args.md) document the corrected existing generated payload and typed dispatch, without full Selector integration. The [dependency-property name registry](docs/dependency-property-name-registry.md) covers strong registration retention, owner aliases and name lookup as prerequisites; it does not establish the full style system.

The [dependency-property callback ownership guide](docs/dependency-property-callback-ownership.md) explains ordinary original-owner metadata, attached global metadata and actual-base virtual merging for added owners. Its [dated evidence](docs/validation/dependency-property-callback-ownership-2026-10-18/README.md) records focused tests, 135 genuine-reference caller checks, preserved RPF public metadata and 100% line/branch coverage across ten whole methods. RPF retains explicit validation/publication/key-timing differences from WPF.

The [consumer metadata guide](docs/dependency-property-consumer-metadata.md) covers inherited text formatting, content-element DataContext and ToolTip's default two-way binding. Its [original scoped evidence](docs/validation/dependency-property-consumer-metadata-2026-10-18/README.md) records actual consumer tests and complete changed-initializer coverage; the separate [added-owner integration record](docs/validation/dependency-property-added-owner-integration-2026-10-18/README.md) covers Control text-owner metadata and the source-derived content Name flag correction. ToolTip retains RPF's existing Popup property alias.

[Drag event arguments](docs/drag-event-arguments.md) cover payloads and typed dispatch without full Thumb input lifecycle acceptance. [Generic routed-property event arguments](docs/routed-property-typed-dispatch.md) cover payload metadata and typed dispatch, with verified PresentationFramework ownership and PresentationCore forwarding.

[Adding-new-item](docs/adding-new-item-event-args.md), [initializing-new-item](docs/initializing-new-item-event-args.md), [filter](docs/filter-event-args.md), and [collection registration event arguments](docs/collection-registering-event-args.md) document standalone payload contracts. [FilterEventHandler](docs/filter-event-handler.md), [UpdateSourceExceptionFilterCallback](docs/update-source-exception-filter-callback.md), and [GroupDescriptionSelectorCallback](docs/group-description-selector-callback.md) document standalone delegate contracts. Their scoped evidence does not establish DataGrid integration, filtering or registration pipelines, binding or grouping pipelines, or full WPF certification.

The [collection-view registration event arguments guide](docs/collection-view-registering-event-args.md) documents a separate passive carrier whose internal constructor and public getter preserve the exact `CollectionView` reference, including null. RPF exposes neither `BindingOperations.CollectionViewRegistering` nor another producer, so applications cannot obtain this event data through a supported public RPF path. The slice adds no view-registration notification or collection-view engine behavior.

The [input-language event payload guide](docs/input-language-event-payloads.md) documents `InputLanguageEventArgs`, its changed and changing carriers, and `InputLanguageEventHandler` in `PresentationCore`. The [validation dossier](docs/validation/input-language-event-payloads-2026-10-19/README.md) records WPF 10.0.13 authority, strict .NET 8–11 builds, 9/9 focused tests per target, 13/13 executable lines with no branch points, exact selected metadata and IL, callers, package delivery, and guarded replay on `a0310310`. RPF still supplies no input-language event producer, manager, OS language switching, or native integration.

The [DisableDpiAwarenessAttribute assembly-marker guide](docs/disable-dpi-awareness-attribute.md) documents the assembly-only, single-use marker in canonical `WindowsBase`. Its [validation dossier](docs/validation/disable-dpi-awareness-attribute-2026-10-19/README.md) records WPF 10.0.13 authority, strict .NET 8–11 builds, 3/3 focused tests per target, final-source 2/2 executable lines with no branches, exact metadata, mutation controls, callers, package evidence, and guarded current-base composition. RPF does not currently consume the marker; applying it alone does not select or change process, thread, or window DPI awareness.

The [HwndSourceParameters guide](docs/hwnd-source-parameters.md) documents the bounded passive `PresentationCore` creation-parameter struct and its existing generated `HwndSourceHook` type. Its [dated validation dossier](docs/validation/hwnd-source-parameters-2026-10-19/README.md) records WPF 10.0.13 authority, strict four-target owner and focused builds, 5/5 focused tests per target, 100% whole-file line and branch coverage, exact normalized-reference/runtime metadata, negative controls, package-byte binding, guarded exact-base composition, and independent clean replay. RPF supplies no `HwndSource`, native HWND creation, hook installation, or mutable default owners; unset focus getters expose the canonical effective values `RestoreFocusMode.Auto` and `true` directly.

The [print-system property-change event-data guide](docs/print-system-object-property-changed-event-args.md) documents `PrintSystemObjectPropertyChangedEventArgs` in physical `System.Printing`: exact nullable-oblivious property-name storage and the canonical `IDisposable` surface with an empty portable base hook. Its [validation dossier](docs/validation/print-system-object-property-changed-event-args-2026-10-19/README.md) records WPF 10.0.13 authority, exact selected metadata and disposal IL, a 5/5 strict focused run, 9/9 covered product lines, callers, package delivery, mutation controls, and exact-base guarded composition. RPF supplies no event producer, property watcher, spooler integration, or native printing behavior for this passive carrier.

[DataObject event contracts](docs/validation/dataobject-events-2026-10-17/README.md) cover payloads, delegates and nine attached-event owner members, including real UIElement and ContentElement routing. See the linked record for the corrected nullable metadata, frozen actor boundaries and independently verified evidence archive.

The [give-feedback event payload guide](docs/give-feedback-event.md) and its [accepted validation dossier](docs/validation/give-feedback-event-2026-10-18/README.md) cover the passive `GiveFeedbackEventArgs` carrier and typed delegate in `RPF.PresentationCore`. Strict four-target builds, five focused tests, 100% measured executable-line coverage, exact genuine REF/runtime metadata, and package inclusion passed for stored drag effects, mutable default-cursor intent, and typed managed dispatch. This scope does not add a drag service, routed-event production, cursor/native integration, or Windows behavior.

The [QueryContinueDrag event guide](docs/query-continue-drag-event.md) and its [bounded accepted validation dossier](docs/validation/query-continue-drag-2026-10-18/README.md) cover the passive Escape/key-state snapshot, mutable `Continue`/`Drop`/`Cancel` decision, exact localized invalid-action behavior, and typed routed dispatch in `PresentationCore`. Strict four-target owner builds, a clean analyzer-corrected fixture, six passing focused tests, 100% selected-file coverage, the final normal package, and selected metadata/IL parity with WPF 10.0.13 passed. Per-TFM no-load resource-manifest extraction, the complete repository project matrix, and the planned mutation suite remain open. The later analyzer-only repair in commit `de05ff80` removes the recorded `RoutedCommandTests` source blocker; this documentation rebase did not rerun the full test project or expand the retained QueryContinueDrag evidence boundary. This slice adds no drag loop, event producer, input/native integration, or Windows behavior.

The [page media size and resolution guide](docs/page-media-size-and-resolution.md) documents the managed `PageMediaSize` and `PageResolution` carriers in `RPF.ReachFramework`: permissive stored values, nullable components, reference identity, current-culture diagnostic formatting, and the separate WPF `PrintTicket` validation boundary. The [dated validation record](docs/validation/page-media-resolution-2026-10-18/README.md) retains four successful owner and four successful focused Release builds, 5/5 focused tests per TFM, complete selected-file line and branch coverage with a coherent negative, exact official/candidate caller MemberRefs, passing standalone/package carrier and enum comparisons, an exact 17-path package, and four passing package callers. Documentation and durable evidence are integrated. This slice adds no printer, `PrintTicket`, `PrintCapabilities`, Print Schema, XPS backend, spooler, driver, signing, native Windows behavior, or Windows execution result.

The [DataFormat value-carrier guide](docs/data-format.md) and [accepted validation dossier](docs/validation/data-format-2026-10-19/README.md) describe the five-row public WPF 10.0.13 contract in physical `PresentationCore`: exact nonempty-name and signed-ID storage, null and empty-name failures, and one neutral plus 13 localized diagnostics. Strict four-target builds/tests/callers, complete product coverage, 98%+ validator coverage, no-load metadata/IL/resources, the normal package, empty-cache closure, and the full loss suite pass. The carrier does not register clipboard formats, call OLE, alter the plural `DataFormats` catalog, or implement the runtime-private `IDataFormat<T>` helper.

The accepted [SpotLocation guide](docs/spot-location.md) describes mutable page-URI and exact coordinate-bit storage in `ReachFramework`. Its [18 October validation dossier](docs/validation/spot-location-2026-10-18/README.md) records the sealed v3928 technical closure, the exact v3938 current-main rebase, and the [root result ledger](docs/validation/spot-location-2026-10-18/ROOT-RESULTS.md): strict `net8.0`-`net11.0` owner builds, 4/4 focused tests, 8/8 product lines, at least 98% per-file and aggregate tool coverage, exact selected metadata/direct bodies/layout/inventory, genuine-reference caller marker 43, and the complete special-version package audit pass. Root independently replayed the 26-path overlay and reran the strict net10 focused build and all four focused tests against those exact postimages. Upstream MultiBinding fast-forwards advanced the integration base through `0bde4b60` to `63288f6f`; at that rebase boundary the later README navigation addition was merged and the other 25 mapped postimages remained exact. The final results overlay intentionally updates six mapped documentation paths and adds one closure-results path. This bounded carrier acceptance supplies no XPS package, page resolution, signature, signing, printing, rendering, native, Windows-runtime, or broad-suite result.

The [XamlSourceInfo guide](docs/xaml-source-info.md) documents the bounded accepted passive `PresentationCore` carrier for an exact URI reference and unrestricted signed line coordinates. Its [validation dossier](docs/validation/xaml-source-info-2026-10-19/README.md) retains strict four-target builds, 56 selected test executions, 100% whole-file product and tool coverage, official REF/runtime metadata and symbolic-IL comparisons, 13/13 rejected mutations, resource nondependency, source/package callers, and the final normal package inventory. The slice adds no source-info producer, XAML/BAML parser, attachment or lookup service, URI or file access, native behavior, or Windows execution evidence.

The [gesture-recognition result guide](docs/gesture-recognition-result.md) documents the bounded accepted passive `System.Windows.Ink.GestureRecognitionResult` carrier in `PresentationCore`. The retained parity packet records strict four-target builds, 7/7 focused tests, 12/12 selected executable lines, exact official metadata and selected runtime shape, matching symbolic IL, 12/12 rejected mutations, a genuine reference-compiled caller, and four matching package actors. The slice adds no `GestureRecognizer`, result producer, native ink recognition, or Windows execution evidence.

The [geometry hit-test result guide](docs/geometry-hit-test-result.md) and its [exact-current validation dossier](docs/validation/geometry-hit-test-result-2026-10-19/README.md) document the bounded passive `System.Windows.Media.GeometryHitTestResult` carrier and internal `HitTestResult` construction seam in `PresentationCore`. The exact-`421dd8b8` admission records strict four-target builds, 5/5 focused tests per target, 7/7 changed-product lines with zero branch points, exact selected WPF 10.0.13 reference/runtime metadata and source agreement, 140/140 passing metadata-verifier mutations, an official-reference caller, and four byte-matching package actors. The slice adds no hit-test traversal, result producer, rendering/native behavior, or Windows execution evidence.

The [attribute-gated attached-property browsing guide](docs/attached-property-browsable-when-attribute-present.md) documents `System.Windows.AttachedPropertyBrowsableWhenAttributePresentAttribute` in canonical `WindowsBase`. The [validation dossier](docs/validation/attached-property-browsable-when-attribute-present-2026-10-19/README.md) records exact WPF 10.0.13 source/reference/runtime authority, strict four-target builds, 6/6 focused tests, 13/13 lines and 4/4 branches, source/package callers, selected metadata agreement, and four byte-matching package actors. The direct predicate honors inherited and instance-specific nondefault attributes; production descriptor/property-grid integration and Windows execution remain outside the accepted scope.

[Application event argument contracts](docs/validation/application-event-args-2026-10-17/README.md) cover three standalone payloads and their delegates: 18 unique passing focused tests, six raw-exact metadata comparisons and 100% selected-file coverage, with an independently verified evidence archive. Separate accepted records cover [Startup integration](docs/validation/application-startup-2026-10-17/README.md), [Exit integration](docs/validation/application-exit-2026-10-17/README.md) and the [SessionEnding event and raiser](docs/validation/application-session-ending-2026-10-17/README.md); native hosting, operating-system session-ending notifications and whole-WPF lifecycle parity remain outside acceptance.

[DataTransferEventArgs](docs/data-transfer-event-args.md) documents the standalone routed event payload and typed dispatch; it does not establish a binding transfer engine or source/target transfer notifications.

[GeneratorPosition](docs/generator-position.md) covers the mutable position value contract. [RequestBringIntoViewEventArgs](docs/request-bring-into-view-event-args.md) and [ScrollChangedEventArgs](docs/scroll-changed-event-args.md) cover standalone routed-event payloads and typed dispatch; [ItemsChangedEventArgs](docs/items-changed-event-args.md) covers the standalone item-change payload and delegate. Their linked evidence scopes acceptance to these contracts; it does not establish scrolling, bring-into-view, item-container generation, virtualization, or control integration.

[ContentPosition](docs/content-position.md) documents the standalone content-position marker and missing-position sentinel. [GetPageNumberCompletedEventArgs and its handler](docs/get-page-number-completed-event-args.md) cover the completion payload and delegate. [Pages-changed](docs/pages-changed-event-args.md) and [pagination-progress event arguments](docs/pagination-progress-event-args.md) cover standalone document payloads and their delegates. These contracts do not establish paginator integration, a pagination engine, or document layout.

[Fragment navigation](docs/fragment-navigation-event-args.md), [navigation progress](docs/navigation-progress-event-args.md), [navigation events](docs/navigation-event-args.md), and [navigation failures](docs/navigation-failed-event-args.md) document event payloads and their delegates. [DpiScale](docs/dpi-scale.md) and [DPI change event arguments](docs/dpi-changed-event-args.md) document scale values and event data. The accepted cohort covers all 13 public types with passing raw metadata checks and 100% scoped full-source coverage, including two browser notification helpers and DpiEventFactory. It does not establish a full navigation engine or DPI pipeline, Windows WPF runtime oracle execution, or acceptance across all target frameworks.

The [size change and tooltip event contract record](docs/validation/size-tooltip-contracts-2026-10-17/README.md) records 10 passing focused tests, raw metadata equality and genuine caller checks, with 100% scoped line and branch coverage. Full tooltip and layout lifecycle behavior remain outside this acceptance.

The [FrameworkContentElement resources guide](docs/framework-content-resources.md) and [accepted validation record](docs/validation/framework-content-resources-2026-10-18/README.md) cover local and ancestor lookup and live content resource expressions: a strict build with zero warnings/errors in 46.56 seconds, one comprehensive test on runtime 10.0.13, an official-reference caller, raw metadata equality and 180 rejected mutations. The five-file scope (two whole files and six whole members) reached 74/74 lines and 62/62 branches. The source-only archive is independently verified; results apply to the frozen v1750 cohort. Theme/system/template lookup, implicit content styles and complete WPF parity remain outside acceptance.

Resource and Freezable guides cover [dynamic resources](docs/dynamic-resources.md), [FreezableCollection<T>](docs/freezable-collection.md), [inheritance contexts](docs/freezable-inheritance-contexts.md), and [clone callbacks](docs/freezable-clone-callbacks.md). Their linked evidence defines the accepted behavior and coverage scope; Binding/resource-expression mentoring through Freezable contexts and complete WPF parity remain outside that acceptance. The [XAML markup-extension receiver guide](docs/xaml-markup-receiver.md) describes receiver dispatch and its separate validation limits.

The [IReceiveMarkupExtension compatibility guide](docs/receive-markup-extension.md) describes the deprecated WindowsBase declaration, verified metadata, compiler restrictions and bounded consumer dispatch; the declaration does not establish runtime XAML dispatch.

The [InternalTypeHelper contract](docs/internal-type-helper.md) describes the five consumer-supplied abstract operations, external override access rules, and measured production constructor coverage. Markup compiler and BAML integration remain outside this contract.

The [markup primitives guide](docs/markup-primitives.md) covers MarkupObject and MarkupProperty metadata, default getters and internal construction boundaries. These abstract contracts do not supply a MarkupWriter or a public object factory.

The [IEasingFunction contract guide](docs/easing-function-contract.md) describes the direct PresentationCore interface, verified consumer dispatch and consumer-supplied transformation. Animation engine integration remains outside this declaration.

The [IKeyFrame contract guide](docs/key-frame-contract.md) documents the two read/write key-frame properties and verified consumer-owned storage. The declaration supplies no animation or key-frame pipeline integration.

The [IKeyFrameAnimation contract guide](docs/key-frame-animation-contract.md) documents the read/write `IList KeyFrames` property and verified consumer-owned list storage. Collection and animation integration remain outside this declaration.

The [IInputLanguageSource contract guide](docs/input-language-source-contract.md) documents culture/list properties and initialization dispatch using consumer-owned state. The declaration supplies no input-language manager, registration or OS language switching.

See [Grid definition RemoveRange](docs/grid-remove-range.md) for row/column range removal, validation and zero-count behavior, bounded WPF compatibility, and measured focused validation.

[Text change event data](docs/text-change-events.md) documents TextChange, TextChangedEventArgs, collection retention and typed dispatch. Existing TextBox and RichTextBox events report UndoAction.None with empty changes; edit-delta and undo-stack compatibility are outside this scope.

The [TextFormattingMode contract guide](docs/text-formatting-mode-contract.md) documents the WindowsBase enum, static official runtime metadata agreement and bounded candidate replay. The shipped reference-facade attribute discrepancy remains explicit; text rendering and formatting engine behavior are outside this declaration.

The [Color value-core guide](docs/color-value-core.md) explains synchronized byte/linear channels, alpha rounding, equality, formatting and migration from earlier preview binaries. The [numeric API evidence](docs/validation/color-numeric-api-2026-10-18/README.md) covers arithmetic and approximate comparison; [ColorConverter](docs/color-converter.md) documents culture-aware ordinary-color conversion and discovery. The [historical value-core evidence](docs/validation/color-value-core-2026-10-18/README.md) retains its original measurements and then-current gaps. The [named-colors guide](docs/named-colors.md) describes the 141 static properties and the sealed Colors class. ICC and rendering remain outside these contracts.

The [pixel format channel mask guide](docs/pixel-format-channel-mask.md) covers default null masks, read-only byte snapshots, equality and hashing. Its [scoped validation record](docs/validation/pixel-format-channel-mask-2026-10-18/README.md) records the metadata, behavior and coverage checks. PixelFormat producer integration remains absent.

[XAML scalar type-converter receivers](docs/xaml-type-converter-receivers.md) covers bounded scalar dispatch, excluding initialization, all directives and dictionary receiver handling; Setter, style and trigger activation remain outside its scope.

[XAML deferred loading](docs/xaml-deferred-loading.md) covers generic subtree capture, loader dispatch and factory namespace/settings snapshots. [Saved ambient parent context](docs/xaml-saved-ambient-context.md) now has bounded acceptance for generic writer services; framework template activation remains unaccepted.

[KeyInterop](docs/key-interop.md) supplies managed numeric virtual-key conversion, without keyboard-layout or text translation. [RoutedEventConverter](docs/routed-event-converter.md) resolves existing registered events through XAML context services; its acceptance does not establish EventSetter or style-engine acceptance. Both guides distinguish official-reference API checks from product execution evidence; genuine Windows WPF runtime behavior was not executed.

The [XAML schema foundation overview](validation/XamlSchemaFoundationParity/README.md) links the context, type, member, invocation, names, and reader guides and their accepted validation evidence.

Further scoped guides cover [font size](docs/font-size-converter.md), [font style](docs/font-style-converter.md), [font weight](docs/font-weight-converter.md) and [font stretch converters](docs/font-stretch-converter.md), [XML-writer settings](docs/xaml-xml-writer-settings.md), [FigureLength](docs/figure-length.md) and [LengthConverter](docs/length-converter.md). The [18:45 hourly report](docs/validation/hourly-regression-2026-10-16-1845/report.md) preserves its 2,821 passing tests, one failure, two successful headless samples and separately verified focused correction.

Recent value guides cover [ModifierKeys serialization](docs/modifier-keys-value-serializer.md), [Point conversion](docs/point-conversion.md), [Vector conversion](docs/vector-conversion.md), and [Int32Rect](docs/int32-rect.md). Resource and namespace contracts are documented in [ResourceKey](docs/resource-key.md), [BamlLocalizableResourceKey](docs/baml-localizable-resource-key.md), [NamespaceMapEntry](docs/namespace-map-entry.md), and [XmlNamespaceMapping](docs/xml-namespace-mapping.md). For real-engine investigation, see [Servo popup-close diagnostics](docs/servo-popup-diagnostics.md) and [Servo scaled-input/hover diagnostics](docs/servo-hover-diagnostics.md); these record failure evidence limits and do not resolve the underlying failures. The [21:04 hourly report](docs/validation/hourly-regression-2026-10-16-2104/report.md) records 2,884 passing tests and two successful samples against its frozen inputs. [Runtime build reports](docs/runtime-build-reports.md) retains external report context and limits.

[CalendarDateRange](docs/calendar-date-range.md) documents the date-range primitive, bound coercion and change notifications; it does not establish Calendar control or date-picker implementation.

New grouping guides cover [collection-view group data](docs/collection-view-group.md) and [property group descriptions](docs/property-group-description.md), including the latter's bounded property-path support. Localization guides describe [BAML resource values](docs/baml-localizer-values.md) and the [localization dictionary](docs/baml-localization-dictionary.md); BAML extraction remains separate work. [XAML reader and writer exceptions](docs/xaml-reader-writer-exceptions.md) documents the two additional exception contracts and their managed validation.

The [collection-view workspace sample](samples/CollectionViewWorkspaceSample/README.md) composes reusable owner, nested and multiple-membership grouping controls with `GroupStyle` header templates, an independent ungrouped default view, selector currency, source mutations, and WPF-compatible editable collection transactions. Its [shared-source validation routes](validation/CollectionViewWorkspaceSample/README.md) define deterministic `--full` receipts for Windows WPF, Windows Portable RPF, WSL2 X11/XWayland, WSL2 Wayland and native Linux Wayland. The [compiler grammar](src/RPF.Xaml.Compiler/README.md) describes declarative view resources and located diagnostics; the routes explicitly track remaining portable gaps such as group panels, grouped ComboBox popups, live shaping, and slash binding paths.

This README is the canonical entry point. The [complete guide index](docs/consumer/README.md) links task-focused instructions and the existing detailed contracts, validation receipts and samples. The [17 October scratch runner retirement record](docs/validation/scratch-runner-retirement-2026-10-17-0423/README.md) documents the failed original attempt, successful bounded recovery, retained evidence, and process-inspection limits.

[Computed header state](docs/guides/headered-content-computed-flag.md) repairs a reentry case in `HeaderedContentControl`: clearing `Header` during a mutation or getter callback now leaves `HasHeader` false. The public API and subclassing hooks are preserved; broader header representation and template reentry remain documented work.

[ArrayExtension](docs/array-extension.md) adds the canonical extensible array markup API, stable mutable items and fresh typed results. Its 27 focused tests and 45 managed public behavior comparisons pass; the shared Linux regression with the header fix passes 2,688 cases. Warmed item-list reads allocate zero bytes in the local probe. Automatic XAML reader integration and native Windows/macOS validation remain separate work.

[ValueSerializer context selection](docs/guides/value-serializer-context-authority.md) now precedes null-identity validation, preserving the application's selected instance and original callback exceptions. The public API is unchanged; 26 focused cases and a shared Linux regression of 2,697 cases pass. Converter adaptation remains separate work.

The [automation enum foundation](docs/automation-enums.md) adds six canonical WPF enums with all 97 values. Exact declaration checks and unchanged-source WPF/SDK callers pass, alongside the shared 2,697-case Linux regression. Automation peers, providers and an AT-SPI2 accessibility tree remain pending.

| Task | Guide |
| --- | --- |
| Start an app or switch an existing WPF app/library SDK | [Getting started and migration](docs/consumer/getting-started.md) |
| Choose Windows native or portable, OS, RID and .NET 8–11 targets | [Platforms and targeting](docs/consumer/platforms-and-targeting.md) |
| Build, run and publish a distribution | [Build and publish](docs/consumer/build-and-publish.md) |
| Select packages, SDK properties or compatible vendor replacements | [SDK and packages](docs/consumer/sdk-and-packages.md) |
| Use controls, runtime bindings, resources, styles and templates | [Controls and XAML](docs/consumer/controls-and-xaml.md) |
| Use reactive properties, events, dispatcher scheduling and animation | [Reactive programming](docs/consumer/reactive-programming.md) |
| Configure fonts, text editing and rich documents | [Text and documents](docs/consumer/text-and-documents.md) |
| Deploy browser, media and viewport engines | [Browser, media and 3D](docs/consumer/browser-media-and-3d.md) |
| Use Visual Studio, VS Code or Rider; assess mobile readiness | [Designers and mobile](docs/consumer/designers-and-mobile.md) |
| Diagnose a failure or assess compatibility | [Troubleshooting](docs/consumer/troubleshooting.md), [scoped evidence](docs/consumer/compatibility-evidence.md) |
| Build/test packages and understand signed release artifacts | [Repository and releases](docs/consumer/repository-and-releases.md), [release procedure](docs/releasing.md) |
| Reuse the name, logo or theme-aware header | [Brand assets and usage](assets/branding/README.md) |
| Review licensing and external engines | [Licensing](docs/licensing.md), [native window licenses](docs/native-window-licensing.md) |

## Get started

Resolve `RPF.Sdk` at the actual version from your package set using a local/verified artifact feed and `global.json` or an SDK version suffix. Preserve your app's WPF source for its first check:

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

On Windows this selects Microsoft WPF. Use `-p:RPFBackend=Portable` to check the portable runtime on Windows; Linux selects Portable automatically for this source TFM. Install the .NET 10 runtime for the packaged XAML compiler even when the application targets .NET 8, 9 or 11. The repository SDK is pinned in [global.json](global.json). Follow [complete feed, SDK and migration instructions](docs/consumer/getting-started.md).

## Migrate an application or control library

See [SDK swap, libraries, binary compatibility and supported BAML](docs/consumer/getting-started.md#migrate-an-application-or-control-library). Validate Windows dependencies and the [supported UI subset](docs/consumer/controls-and-xaml.md) before portable deployment.

## Choose the backend and operating system

See [selection rules and RID matrix](docs/consumer/platforms-and-targeting.md#choose-the-backend-and-operating-system). `RPFBackend` accepts exactly `WindowsWpf` or `Portable`; target OS comes from the RID/TFM and host selection rules, with no separate RPF `TargetOS` switch.

## Target frameworks and multiple TFMs

See [.NET 8–11 and safe multi-target examples](docs/consumer/platforms-and-targeting.md#target-frameworks-and-multiple-tfms). Portable normalization strips a Windows TFM suffix, so avoid duplicate effective targets and shared generated output.

## Build, run and publish

See [framework-dependent/self-contained publishing and per-RID commands](docs/consumer/build-and-publish.md). Test each distribution on the target OS and architecture.

## Implemented UI features

See the [control/XAML feature table and examples](docs/consumer/controls-and-xaml.md), [text/documents](docs/consumer/text-and-documents.md), [browser/media/3D](docs/consumer/browser-media-and-3d.md), and [preserved scoped receipts](docs/consumer/compatibility-evidence.md).

## Reactive properties, events and scheduling

See [property observation, portable routed-event streams and dispatcher `ISequencer`](docs/consumer/reactive-programming.md). Shared-source adapters and portable-only APIs are identified separately.

## SDK options and package replacements

See [actual property names, automatic package graphs and backend-specific replacements](docs/consumer/sdk-and-packages.md). Native engine payloads and dependencies require [explicit deployment](docs/consumer/browser-media-and-3d.md).

## Troubleshooting and compatibility limits

See [diagnostics, fonts, loading and portable limits](docs/consumer/troubleshooting.md). Historical counts and performance observations retain their original scope in [implementation evidence](docs/consumer/compatibility-evidence.md).

## Repository tooling, verification and releases

See [native/pack/inspect/test commands, sample map and release artifacts](docs/consumer/repository-and-releases.md). Full native release sets and local partial packages have different validation requirements; NuGet publication is an independent opt-in.

The portable manipulation owner has [all 15 types and 171 strict rows accepted in source](docs/validation/manipulations-processors-2026-10-17/README.md) against the .NET 10 baseline, including manipulation/inertia processors and event payloads. The earlier [pivot record](docs/validation/manipulation-pivot-2026-10-17/README.md) preserves its bounded validation history. [Local package delivery is verified](docs/validation/manipulations-package-delivery-2026-10-17/README.md) for version 538; native gesture integration and full release acceptance remain unverified.

The [ValidationResult guide](docs/validation-result.md) covers shared success, payload identity equality and hashing. Its [shared managed API evidence](docs/validation/managed-api-cohort-2026-10-18/README.md) includes exact metadata, bounded genuine observations, 100% measured changed-product coverage, integrated tests and an independently checked source archive.

The [hierarchical virtualization constraints guide](docs/hierarchical-virtualization-constraints.md) describes the canonical contract and its verified scope.

The [hierarchical header desired sizes guide](docs/hierarchical-virtualization-header-desired-sizes.md) describes the canonical contract and its verified scope.

The [hierarchical item desired sizes guide](docs/hierarchical-virtualization-item-desired-sizes.md) describes the canonical contract and its verified scope.

The [DocumentPage guide](docs/document-page.md) describes the canonical contract and its verified scope.

The [PageRange guide](docs/page-range.md) describes the canonical contract and its verified scope.

[Thread-message and initializing-new-item callbacks](docs/ready-delegate-contracts.md) document two standalone managed delegate declarations using the existing MSG and event-args payloads. The linked record retains four-target builds, exact genuine REF/runtime metadata checks and a 34-callback managed replay. Its scope excludes message pumping, native Windows messages and DataGrid event production.

The [remaining passive contract inventory](docs/validation/passive-contract-inventory-2026-10-18/README.md) records the 442 excluded enums' genuine ownership and a discovery snapshot at main `8c5fb9ea`: zero additional independent passive structs ready for implementation, seven prioritized dependent structures and 55 delegates then blocked by missing payloads. Subsequent BCL carrier work clears some blockers; the snapshot does not give a current remaining or ready count. The [310-enum baseline](docs/wpf-enum-baseline.md) retains matching values and underlying types alongside 42 full-metadata differences. These bounded findings guide continued implementation; they do not establish overall WPF completion.
