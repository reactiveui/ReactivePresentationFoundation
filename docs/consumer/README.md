# RPF consumer guides

[Canonical README and feature status](../../README.md)

Start with the workflow you need. These guides separate application setup from the dated implementation and validation evidence.

| Guide | Contents |
| --- | --- |
| [Get started and migrate](getting-started.md) | Prerequisites, local/artifact package feeds, exact SDK versions, SDK-only app/control-library migration and binary limits |
| [Platforms and targeting](platforms-and-targeting.md) | Native Windows/Portable rules, target OS, six desktop RIDs, .NET 8–11 and safe multi-TFM examples |
| [Linux popup scaling and local geometry](../wayland-popup-scaling.md) | Wayland local geometry, poll-scale epochs, nested popup lifetime, and bounded Linux validation |
| [Build and publish](build-and-publish.md) | Running, per-RID publishing, framework-dependent/self-contained output and symbols |
| [SDK and packages](sdk-and-packages.md) | Public SDK options, automatic dependency graph, central versions and vendor replacements |
| [Controls and XAML](controls-and-xaml.md) | Layout, controls, events, runtime bindings, collections, resources, styles and templates |
| [XAML object writing](../xaml-object-writer.md) | Graph construction, settings, callbacks, names and scoped writer services |
| [XAML services](../xaml-services.md) | Parse, Load, Save and Transform overloads, stream ownership and failure behavior |
| [XAML XML writing](../xaml-xml-writer.md) | Node writing, output ownership, namespaces and the verified compatibility scope |
| [Duplicate XAML member errors](../xaml-duplicate-member-exception.md) | XamlDuplicateMemberException construction, stored member/type references, messages and serialization contract |
| [Reactive programming](reactive-programming.md) | Composition-based property storage, observables, UI thread ownership, ISequencer, dispatcher exceptions and leaf animation |
| [Text and documents](text-and-documents.md) | Font setup, TextBox/PasswordBox, FlowDocument/RichTextBox, formatting, clipboard and serialization |
| [Browser, media and 3D](browser-media-and-3d.md) | Optional provider defaults, engine payloads, licensing, playback/clocks, Vulkan scenes and exact platform limits |
| [Designers and mobile](designers-and-mobile.md) | Visual Studio, VS Code, Rider, generated members, portable preview plugins, designer limits, application hot reload boundaries and experimental Android/iOS status |
| [Troubleshooting](troubleshooting.md) | Diagnostics, unsupported features, font/assembly failures and measurement boundaries |
| [Repository and releases](repository-and-releases.md) | Native/pack/inspect/test tooling, examples, six-RID requirements, signed artifacts and opt-in publication |
| [Scoped compatibility evidence](compatibility-evidence.md) | Preserved contract summaries and links to raw receipts; historical counts are attributed to their own source snapshot |

For the distinction between declaration-shape counts and raw assembly identity, see the [WindowsBase identity guide](../windowsbase-identity.md) and its [review evidence](../../validation/WindowsBaseIdentityReviewV90/REPORT.md).

For custom APIs, start with [inheritance and extensibility](../api-extensibility.md), [value serializers](../guides/value-serializers.md), [DateTime serialization](../guides/date-time-serialization.md), [constructor metadata](../constructor-arguments.md), [dependency-property invalidation](../dependency-property-invalidation.md) and the [inheritance-ordered API work list](../api-parity-worklist.md).

For dispatcher and markup foundations, see [synchronization contexts](../dispatcher-synchronization-context.md), [explicit frames](../dispatcher-frames.md), [data-context event payloads](../framework-element-data-context.md), [XAML name resolution](../xaml-name-resolver.md), [Reference](../reference-extension.md), [XML XAML reading](../xaml-xml-reader.md), [object graph reading](../xaml-object-reader.md), and [FrameworkContentElement.Name](../framework-content-element-name.md).

For specific dispatcher, markup, resource and event contracts:

- Dispatcher: [processing scopes](../dispatcher-processing.md), [synchronous invocation](../dispatcher-invoke.md), [legacy delegate invocation](../dispatcher-legacy-invoke.md), [thread lookup](../dispatcher-thread-lookup.md), [Run](../dispatcher-run.md), [queued shutdown](../dispatcher-begin-invoke-shutdown.md), and [queue and execution hooks](../dispatcher-hooks.md).
- Input values: [input enum contracts](../input-enum-contracts.md) and [KeyInterop numeric virtual-key conversion](../key-interop.md), without keyboard-layout or text translation.
- Media values: [media enum contracts](../media-enum-contracts.md) and [Int32Collection conversion and its validation limits](../int32-collection-conversion.md).
- Presentation values: [layout, drag/drop, diagnostics, ink, interop, animation, effects, and imaging enum contracts](../presentation-enum-contracts.md).
- Framework values: [95 PresentationFramework enum declarations and consumer migration requirements](../validation/framework-enum-contracts-2026-10-17/README.md).
- Text and font values: [text enum contracts](../text-enum-contracts.md).
- Key frame timing: [KeyTime and its converter](../key-time.md).
- XAML foundations: [schema contexts and language catalog](../xaml-schema-context.md), [XamlType reflection and converters](../xaml-type.md), [XamlMember and directives](../xaml-members-directives.md), [invocation](../xaml-invocation.md), [type names and definitions](../xaml-type-names-definitions.md), [reader and loader](../xaml-reader-loader.md), [attachable member identifiers](../attachable-member-identifier.md), [attached-property services](../attached-property-services.md), [node types](../xaml-node-type.md), [node streams and buffers](../xaml-node-pipeline.md), [background XAML readers](../xaml-background-reader.md), and [object event arguments](../xaml-object-event-args.md). The combined
  [schema foundation validation record](../../validation/XamlSchemaFoundationParity/README.md)
  explains the cohort scope and evidence.
- XAML errors and XML content: [exception family](../xaml-exception-family.md), [XamlException](../xaml-exception.md), [XamlParseException](../xaml-parse-exception.md), and [XData](../xdata.md).
- Further managed contracts: [reader and writer exceptions](../xaml-reader-writer-exceptions.md), [collection-view groups](../collection-view-group.md), [property group descriptions and path limits](../property-group-description.md), [BAML resource values](../baml-localizer-values.md), [BAML localization dictionaries](../baml-localization-dictionary.md), [data synchronization callbacks and unavailable values](../data-synchronization-contracts.md), and [XmlnsDictionary scope, lookup and collection behavior](../xmlns-dictionary.md).
- XAML metadata: [deferred-load attribute](../xaml-defer-load-attribute.md), [set-handler attributes](../xaml-set-attributes.md), [name attributes](../xaml-name-attributes.md), [member dependencies](../depends-on-attribute.md), [language and whitespace attributes](../xaml-language-whitespace-attributes.md), and [namespace assembly attributes](../xaml-namespace-attributes.md).
- XAML settings: [writer settings](../xaml-writer-settings.md), [reader settings](../xaml-reader-settings.md), [object-reader settings](../xaml-object-reader-settings.md), [XML-reader settings](../xaml-xml-reader-settings.md), and [schema-context settings](../xaml-schema-context-settings.md), and [XML-writer settings](../xaml-xml-writer-settings.md).
- Conversion and layout: [Visibility](../visibility-enum.md), [ValueConversionAttribute](../value-conversion-attribute.md), [GridLength](../grid-length.md), [GridLengthConverter](../grid-length-converter.md), [BooleanToVisibilityConverter](../boolean-to-visibility-converter.md), [AlternationConverter](../alternation-converter.md), and [ExpressionConverter](../expression-converter.md), [FigureLength](../figure-length.md), and [LengthConverter](../length-converter.md).
- Dependency-property conversion: [qualified names, identity conversion and converter discovery](../dependency-property-converter.md).
- CornerRadius values: [hashing and invariant formatting](../corner-radius-values.md), with acceptance limited to `GetHashCode()` and `ToString()`.
- Font converters: [size](../font-size-converter.md), [style](../font-style-converter.md), [weight](../font-weight-converter.md), and [stretch](../font-stretch-converter.md).
- Resources: [resource lookup annotations](../resource-lookup-annotations.md), [lookup failures and stored null values](../resource-reference-exception.md), and [dynamic resource expressions, lookup and invalidation](../dynamic-resources.md).
- Freezables: [typed collections](../freezable-collection.md), [inheritance contexts and ownership](../freezable-inheritance-contexts.md), and [clone callbacks](../freezable-clone-callbacks.md). Binding/resource-expression mentoring through Freezable contexts remains unimplemented; each guide retains its scoped acceptance limits.
- Markup-extension receivers: [XAML receiver dispatch and assignment](../xaml-markup-receiver.md), with separate validation limits for style and template activation.
- Type-converter receivers: [bounded scalar dispatch](../xaml-type-converter-receivers.md), excluding initialization, all directives and dictionary receiver handling. Setter, style and trigger activation remain outside its scope.
- Deferred XAML: [generic subtree capture, loader dispatch and factory namespace/settings snapshots](../xaml-deferred-loading.md). [Saved ambient parent context](../xaml-saved-ambient-context.md) now has bounded acceptance for generic writer services; framework template activation remains unaccepted.
- Routed events: [handled-event routing](../handled-event-routing.md), [event registration](../routed-event-registration.md), [event arguments](../routed-event-arguments.md), [class handlers](../class-event-handlers.md), and [RoutedEventConverter lookup through XAML context services](../routed-event-converter.md). Converter acceptance does not establish EventSetter or style-engine acceptance.
- Content and input: [content parent association](../content-operations.md), [keyboard and mouse wheel event registration](../input-event-registration.md), [ContentElement routed-event delivery](../content-element-routing.md), and [ContentElement keyboard focus](../content-element-focus.md).
- Control event payloads: [date-picker validation event arguments](../datepicker-validation-event-args.md) cover the event-data primitive without DatePicker control integration; [selection change event arguments](../selection-changed-event-args.md) document the corrected existing generated payload and typed dispatch, without full Selector integration.
- Typed event payloads: [drag event arguments](../drag-event-arguments.md) cover payloads and typed dispatch without full Thumb input lifecycle acceptance; [generic routed-property event arguments](../routed-property-typed-dispatch.md) cover payload metadata and typed dispatch, with verified PresentationFramework ownership and PresentationCore forwarding.
- Data payloads and callbacks: [adding-new-item](../adding-new-item-event-args.md), [initializing-new-item](../initializing-new-item-event-args.md), [filter](../filter-event-args.md), and [collection registration event arguments](../collection-registering-event-args.md) cover standalone payload contracts. [DataTransferEventArgs](../data-transfer-event-args.md) covers its standalone routed-event payload and typed dispatch, without establishing a binding transfer engine or source/target transfer notifications. [FilterEventHandler](../filter-event-handler.md), [UpdateSourceExceptionFilterCallback](../update-source-exception-filter-callback.md), and [GroupDescriptionSelectorCallback](../group-description-selector-callback.md) cover standalone delegate contracts. Their scoped evidence does not establish DataGrid integration, filtering or registration pipelines, binding or grouping pipelines, or full WPF certification.
- Generator positions and event payloads: [GeneratorPosition](../generator-position.md) covers the mutable position value contract. [RequestBringIntoViewEventArgs](../request-bring-into-view-event-args.md) and [ScrollChangedEventArgs](../scroll-changed-event-args.md) cover standalone routed-event payloads and typed dispatch; [ItemsChangedEventArgs](../items-changed-event-args.md) covers the standalone item-change payload and delegate. Their linked evidence scopes acceptance to these contracts; it does not establish scrolling, bring-into-view, item-container generation, virtualization, or control integration.
- Document position and event payloads: [ContentPosition](../content-position.md) covers the content-position marker and missing-position sentinel. [GetPageNumberCompletedEventArgs and its handler](../get-page-number-completed-event-args.md) cover the completion payload and delegate. [Pages-changed](../pages-changed-event-args.md) and [pagination-progress event arguments](../pagination-progress-event-args.md) cover standalone document payloads and their delegates. These scopes do not establish paginator integration, a pagination engine, page generation, or document layout.
- Navigation and DPI contracts: [fragment navigation](../fragment-navigation-event-args.md), [navigation progress](../navigation-progress-event-args.md), [navigation events](../navigation-event-args.md), and [navigation failures](../navigation-failed-event-args.md) cover event payloads and their delegates; [DpiScale](../dpi-scale.md) and [DPI change event arguments](../dpi-changed-event-args.md) cover scale values and event data. All 13 public types in the accepted cohort pass raw metadata checks, with 100% scoped full-source coverage including two browser notification helpers and DpiEventFactory. This does not establish a full navigation engine or DPI pipeline, Windows WPF runtime oracle execution, or acceptance across all target frameworks.
- [Size change and tooltip event contracts](../validation/size-tooltip-contracts-2026-10-17/README.md): 10 passing focused tests, raw metadata equality, genuine caller checks, and 100% scoped line/branch coverage; full tooltip and layout lifecycle behavior are outside this acceptance.
- Dependency-property names: [registry retention, owner aliases and lookup](../dependency-property-name-registry.md) cover strongly retained registrations as prerequisites, without establishing the full style system.

Each linked guide defines its own contract and validation limits; these navigation links do not revise the frozen historical snapshots below.

Geometry guides cover [Point](../point-contracts.md), [Vector](../vector-contracts.md), [Size](../size-contracts.md), [Rect](../rect-contracts.md), and [Matrix](../matrix-contracts.md), including their converters and XAML serializers. The [current declaration baseline](../api-parity-baseline-2026-10-16-current.md) and [geometry continuation checkpoint](../validation/api-parity-continuation-2026-10-16/README.md) retain their frozen measurements and composed verification. Each guide retains its scoped operational evidence.

Collection guides cover [DoubleCollection](../double-collection.md), [VectorCollection](../vector-collection.md), [PointCollection conversion](../point-collection-conversion.md), [Point3DCollection conversion](../point3d-collection-conversion.md), and [Vector3DCollection conversion](../vector3d-collection-conversion.md). Value converter guides cover [Point3D](../point3d-conversion.md), [Point4D](../point4d-conversion.md), [Vector3D](../vector3d-conversion.md), and [Quaternion](../quaternion-conversion.md).

The [current aliases](../api-parity-baseline-2026-10-16-current.md) point to the [V771 eight-owner snapshot](../api-parity-baseline-2026-10-17-v771.md): 752 of 2,428 present type names, 8,682 SDK-key matches and 8,448 strict declaration matches against 37,100 reference rows. Its older frozen version-538 products exclude subsequent converter and collection additions; zero types are certified complete. The [17 October, 00:09 snapshot](../api-parity-baseline-2026-10-17-0009.md), its [dated queue](../api-parity-worklist-2026-10-17-0009.json), and the earlier [21:21](../api-parity-baseline-2026-10-16-2121.md) and [17:40](../api-parity-baseline-2026-10-16-1740.md) snapshots remain historical records. These are declaration observations with source/build provenance limits, not functional parity measures.

The [17:39 UTC hourly validation receipt](../validation/hourly-regression-2026-10-16-1739/report.md) records 2,822 passing tests and two successful headless samples against its pinned binary composition; it does not establish that all concurrent source edits were tested or that ContentFocus was complete at that boundary.

The later [18:45 UTC hourly report](../validation/hourly-regression-2026-10-16-1845/report.md) retains 2,821 passing tests and one failure, two successful headless samples, and a separately verified focused correction. It does not claim a full-suite rerun after the correction or coverage of every concurrent source edit.

The [16 October 2026, 16:30 UTC declaration baseline](../api-parity-baseline-2026-10-16-1630.md) preserves its frozen six-product metadata observation, with explicit source/build provenance limits.

The [desktop validation record](../desktop-validation.md), [control ledger](../control-compatibility.md), [supporting API inventory](../wpf-supporting-api-inventory/README.md), [historical API snapshot](../validation/api-parity-inventory-f71c/README.md), and [earlier continuation checkpoint](../validation/parity-continuation-2026-10-16/README.md) answer different questions. A declaration match, fixture pass or packaged RID does not establish complete WPF behavior.
Linux integrations can use the optional [D-Bus transport](../linux-dbus.md). The [automation enums](../automation-enums.md) provide canonical WPF declaration prerequisites; an operational AT-SPI2 accessibility bridge remains in development.

- Clipboard CSV: [format values, migration, Rust string handling, and validation limits](../clipboard-csv-contracts.md).

Use the supplied [brand assets](../../assets/branding/README.md) for headers and icons; retain their margins and choose the light/dark or monochrome variant for its surface.

The latest [03:13 UTC hourly report](../validation/hourly-regression-2026-10-17-0313/report.md) records 2,884 passing tests and two successful headless samples after rebuilding eight consumers against the hash-guarded enum/CSV/Extensions composition. Its 1,021 pinned files remained unchanged; the failed Media.Rust build selection was never executed and is retained honestly. The [01:44 UTC report](../validation/hourly-regression-2026-10-17-0144/report.md), [23:56 UTC report](../validation/hourly-regression-2026-10-16-2356/report.md) and earlier hourly receipts remain preserved. The [external build report guide](../runtime-build-reports.md) separately records Windows/Linux solution, packaging and dashboard verification at its reported source, including the latest Windows checkout-path correction; external Servo engine failures remain open.

[Data grid lengths](../data-grid-length.md) covers the value type, converter and bounded [17 October actual-assembly validation](../validation/data-grid-length-2026-10-17/README.md); it does not establish DataGrid control implementation.

[Virtualization cache lengths](../virtualization-cache-length.md) covers the before/after value and converter, with bounded [17 October actual-assembly validation](../validation/virtualization-cache-length-2026-10-17/README.md); it does not establish a complete virtualization control.

[CalendarDateRange](../calendar-date-range.md) covers the date-range primitive, bound coercion and change notifications; it does not establish Calendar control or date-picker implementation.

The [Freezable default-value guide](../freezable-default-values.md) explains per-owner defaults, first-change promotion, and clone/freeze behavior.

The [bitmap size options guide](../bitmap-size-options.md) covers dimension and rotation factories and their current validation scope.

The [GeneralTransform3DCollection guide](../general-transform3d-collection.md) covers child ownership, cloning, and freezing.

The [GeneralTransform3DGroup guide](../general-transform3d-group.md) covers ordered composition, inverse transforms, and default child collections.
