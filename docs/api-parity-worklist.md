# WPF API parity worklist

RPF's compatibility goal is an SDK substitution that preserves ordinary WPF application and library source. Existing WPF public and protected contracts take priority over optional RPF extensions. This plan orders the work from framework foundations to derived controls; it does not certify the existing implementation as complete.

The latest [dated machine-readable queue](api-parity-worklist-2026-10-16-f71c.json) contains **2,428 assembly-qualified public/protected types**, their prerequisites, inheritance depth, transitive dependent counts, and declared API debt. Every in-scope base class, directly implemented interface and containing type precedes its dependent. Agents can work concurrently on independent eligible slices; a prerequisite is closed only after operational implementation and review, not because its name already exists. The earlier [Events queue](api-parity-worklist.json) remains unchanged as historical evidence.

## Latest reviewed snapshot: f71c0be1

The [2026-10-16 inventory receipt](validation/api-parity-inventory-f71c/README.md) pins six candidate assembly families, eighteen managed product files and the same 22 public reference assemblies. The [root and peer checks](validation/api-parity-inventory-f71c/root-independent/README.md) verify its counts and ordering. The snapshot precedes the notification-parameter delivery recorded below. Later deliveries do not silently change these counts.

| Measurement | Present or matching | Missing | Total |
| --- | ---: | ---: | ---: |
| Assembly-qualified type identities | 380 | 2,048 | 2,428 |
| SDK-signature declaration rows | 5,227 | 31,873 | 37,100 |
| Stricter scanner declaration rows | 4,928 | 32,172 | 37,100 |

The two new identities since the Events snapshot are `DispatcherOperationCallback` and `MarkupExtensionReturnTypeAttribute`. All 380 present identities match their expected assembly owner or facade forward. Missing declared rows on present types total 4,136 in the SDK projection and 4,435 in the stricter projection. Rows include properties/events and accessor methods; inherited resolution, full custom attributes, recursive nullable contracts, rendering and runtime behavior require separate verification. These are inventory counts, not API or functional completion percentages.

No scanned canonical-open class is incorrectly sealed. The reverse sealing discrepancy is `PasswordBox`, which is sealed in WPF and open in RPF. There are also 34 same-signature method-slot differences and 28 base/abstractness differences requiring review. Interface implementation carriers and declaration placement mean these are triage findings, not automatically confirmed defects. No type is certified complete solely from declaration presence.

After the current animation, serializer and annotation sections, prioritize these remaining base contracts before derived controls:

1. Extend the remaining dependency-object contracts over the delivered `InvalidateProperty` refresh path and animation publication bridge. Finish eligible markup interfaces and framework name-service contracts alongside this work. Child synthetic notifications remain separate from accepted owner-property replacement.
2. Restore Visual/physical-parent and remaining UIElement/FrameworkElement protected layout contracts. The canonical nonvirtual `Measure`/`Arrange` entries are delivered below; Control's protected override dispatch, `ArrangeCore(Rect)` and coherent Core sealing remain separate work. Preserve the user-owned browser integration boundary.
3. Repair input-device and event-argument inheritance before extending `IInputElement` handlers. Keyboard focus needs canonical `IInputElement` signatures and real preview/bubble producers; ContentElement needs mixed visual/nonvisual routing, parent ownership and handled-event delivery before mouse capture and stylus coverage.
4. Establish FrameworkTemplate before its derived templates; extend the delivered FrameworkElement.TemplatedParent contract to canonical template and nonvisual origins. Establish ICollectionView before CollectionView/ItemCollection, and close UIElementCollection ownership separately.
5. Repair the Animatable/ImageSource/BitmapSource and DrawingContext/ContainerVisual/DrawingVisual branches with real rendering and resource-lifetime checks.

The dated queue verifies all 1,557 graph edges and retains absent prerequisites. Existing behavioral gaps and source/SDK caller failures determine bounded implementation sections within that order. Linux metadata inspection does not certify native Windows/macOS behavior or SDK-only conversion of an arbitrary application.

## Historical Events planning snapshot

The earlier queue uses the six tested assembly families from the Dispatcher events closure, executed over `36674ea9` and published in `aee78ede`. The [historical inventory receipt](validation/api-parity-inventory-current/README.md) pins all 18 products, 538 producer inputs and the same 22 public reference assemblies. That JSON embeds exact input identities. Its comparison baseline was the `3c60d95` extensibility snapshot, with 373 present names. Subsequent delivery records remain separate: this metadata snapshot is not live functional completion.

| Inventory | Present type names | Absent types | Total |
| --- | ---: | ---: | ---: |
| Four core WPF assemblies | 378 | 1,550 | 1,928 |
| Additional selected framework, theme, automation and document assemblies | 0 | 500 | 500 |
| Expanded planning scope | **378** | **2,050** | **2,428** |

Type presence is **15.6% of this expanded scope**. It is not functional completion or exact API coverage. All 378 present identities match their expected assembly owner or facade forward. Present-type declared SDK row debt is 4,140; inherited placement and private-writer artifacts require triage, so this is not a missing-feature count. The separate control inventory remains 185 entries: 53 partial, 132 missing, zero certified complete. Matching declarations also require behavioral tests.

## Delivery order

The table groups work into reviewable delivery batches. The JSON's dependency order takes precedence within and between groups. Member-signature dependencies, XAML services and runtime integration add prerequisites beyond inheritance; analyze those before assigning an implementation slice. Existing foundational failures take priority over expanding a leaf control's surface.

| Priority | Foundation and implementation work | Evidence required to close a batch |
| --- | --- | --- |
| 1 | `DispatcherObject`, dispatcher operations/priorities/frames, cancellation and shutdown; `DependencyObject`, dependency-property registration/metadata/coercion/inheritance; `Freezable` ownership, cloning and freeze lifecycle | Genuine reference-compiled callers, protected override dispatch, exception/cancellation/reentrancy behavior, thread ownership and lifetime tests |
| 2 | Markup contracts and services: `MarkupExtension`, `INameScope`/`INameScopeDictionary`, `NameScope`, initialization/URI context, value serializers, XAML readers/writers and resource foundations | Source and binary signatures; generated and runtime XAML integration; name lifetime and scope boundaries; resource invalidation |
| 3 | `Visual`, `IInputElement`/`IAnimatable`, `UIElement`, `ContentElement`, `FrameworkElement`, `FrameworkContentElement`; routed events, logical/visual trees, resources, styles, templates and binding | Real ownership, event routing, layout and template lifecycle; derived callers; binding updates without manual refresh; visual examples |
| 4 | `Panel`/`UIElementCollection`, `Control`/`ContentControl`/`UserControl`, commands/input, `ItemsControl`, collection views, item-container generation, selectors and virtualization | Actual collection mutations and notifications; ownership/reentrancy; recycled-item behavior; keyboard/focus; bounded allocation and dashboard examples |
| 5 | Derived layout and input controls, lists/trees/tabs/menus/toolbars, scrolling, popups/windows, navigation, data controls and Ribbon | Every inherited contract retained; complex examples, template states, input and accessibility; visual and lifecycle checks |
| 6 | Animation/rendering, text/imaging/effects, documents/printing/XPS, media and 3D, automation providers/peers and theme contracts | Real output and resource lifetime; animations and text metrics; cleanroom media/3D integration; provider behavior and platform policy |
| 7 | Desktop platform completion and interoperability | Linux and Windows native validation, OS-specific service behavior; intended macOS support explicitly pending an available native host; compatibility policies for Windows-specific interop |
| 8 | Whole-codebase optimization after operational base coverage, followed later by Android/iOS | Repeatable representative workloads and microbenchmarks, allocation/leak/thread checks, unchanged canonical API and functional/visual regression gates |

Dependencies outside the 22-assembly scope remain explicit prerequisites, including BCL collection and component-model interfaces. They must be resolved through the available runtime or a deliberate compatibility implementation; they are not silently counted as reproduced WPF types.

### Initial foundational implementation slices

These initial assignments explain the first delivery batches. Their scoped
results are recorded below; the wider foundations remain open:

1. **Resource dictionary hooks and lookup policy:** implement the canonical protected `OnGettingValue` hook with observable `canCache` behavior. Preserve actual lookup, invalidation, weak ownership and reentrant mutation behavior.
2. **Resource dictionary ABI correction:** the starting implementation exposed `ObservableCollection<ResourceDictionary>` where WPF callers expect `Collection<ResourceDictionary>`, causing a genuine reference-compiled caller to fail with `MissingMethodException`. The [canonical getter correction](resource-dictionary-collections.md) retains the existing concrete collection and invalidation behavior. Other dictionary signatures, interfaces and initialization remain separate work.
3. **Namescope foundations:** provide canonical `INameScope`/`INameScopeDictionary` and `NameScope`, then integrate explicit framework-element namescope behavior. Public lookup, generated pages and template boundaries need operational tests; an isolated dictionary implementation is insufficient.
4. **Relative source markup:** align `RelativeSource` inheritance, constructors, modes and `MarkupExtension.ProvideValue`, preserving binding behavior for self, ancestor and templated-parent scenarios.
5. **Dispatcher operation contracts:** close canonical operation result/generic-operation and scheduling contracts with real execution, cancellation, waiting, exception and owner-thread semantics.

The early slices do not close the larger foundations they touch. In particular, missing template, binding, property-system and BAML behavior remains tracked even when a narrowly scoped API fix passes.

### Confirmed foundation prerequisites

Current read-only probes identify additional work before the next dependent APIs can be closed:

1. Source-preserving `DependencyObject.SetCurrentValue` is implemented for existing source layers, installed expressions, cloning and freezing. Binding callbacks before expression installation and canonical binding-expression projection from `ReadLocalValue` remain follow-ups; the broader refresh-authority work below is still required.
2. Ordinary dependency-object publication rejects obsolete continuations after newer accepted raw/effective writes, preserving hidden lower-source binding transfers. The animation bridge below adds accepted clock/handoff/evaluation boundaries. Existing same-reference child-subproperty notifications are synthetic notifications, not new accepted owner storage writes; no additional cancellation bridge is inferred from them.
3. `InvalidateProperty` is delivered over the existing refresh pipeline, preserving accepted source modes and authority without introducing forced binding `UpdateTarget`. Broader unnotified provider requery and native ordering questions remain separate evidence work.
4. Extend actual binding targets beyond `FrameworkElement`. `BindingOperations` currently rejects ordinary dependency objects, Freezable/Animatable and framework content elements, even where the public signature accepts them. Explicit-source binding is the first proposed slice.
5. Correct framework event and remaining template-parent contracts. The current `DataContextChanged` delegate rejects genuine WPF callers. FrameworkElement's canonical `TemplatedParent` getter is delivered below; FrameworkContentElement's getter and the broader template hierarchy remain open.

These records distinguish delivered slices from remaining RPF gaps and dependency plans; they do not claim native WPF behavior observed on Linux. Inherited declarations also require care: `Animatable` already inherits the protected dependency-object serialization hook; adding a public instance `ShouldSerializeProperty` would invent an API. Its distinct canonical `ShouldSerializeStoredWeakReference` helper remains separate work.

### Delivery records

The undated JSON retains the reviewed Events-era metadata snapshot; the dated JSON captures `f71c0be1`. These records describe scoped implementations, including later behavioral corrections, without marking their enclosing types or foundations complete.

| Feature | Implemented scope | Remaining scope |
| --- | --- | --- |
| [Template parent compatibility](templated-parent.md) | Canonical getter-only DependencyObject return and effective nullable-oblivious contract on FrameworkElement; one retained Control owner slot, unchanged template/name/relative-binding lifecycle, 25 paired operational checks and 2,217 composed Linux cases; unchanged genuine/actual SDK callers and measured allocations | FrameworkContentElement, FrameworkTemplate hierarchy, nonvisual origins and native Windows/macOS policies; two explicit nullable compiler carriers remain, and binaries compiled against the old RPF Control-returning getter require rebuilding |
| [Resource dictionary collection contracts](resource-dictionary-entry-contracts.md) | Canonical nongeneric dictionary interfaces, local keys/values/entry snapshots, void removal and validated entry copying; retained explicit generic operations, dynamic invalidation and owner-independent iterator storage; 2,215 composed Linux cases, unchanged genuine/actual SDK callers and unchanged construction/warmed lookup allocations | Initialization, URI/namescope/resource-system contracts and native Windows/macOS comparisons; twelve selected callable projections match, but the pre-existing indexer property-parameter nullability discrepancy remains open (five of six property views match) |
| [Value serializer foundations](guides/value-serializers.md) | Canonical abstract/nonsealed base and context interface, all fourteen callable contracts, provider-aware attribute/context discovery, converter adapters and string policy; unchanged genuine/actual SDK callers, bounded thread/lifetime checks and 2,067 composed Linux cases | Other named serializers and intrinsic factory selections, schema/read/write/compiler integration, collectible plugin unloading and native Windows/macOS verification; DateTime is delivered separately below |
| [DateTime serialization](guides/date-time-serialization.md) | Canonical open class, constructor/four overridable methods, exact nineteen new/retained callable records and named factory precedence; 2,110 composed Linux tests, UTC/New York genuine/SDK callers, bounded thread/lifetime checks and zero-allocation warmed discovery/capability cases | Native WPF lexical/capability/singleton comparison, other named serializers and automatic schema/compiler integration; documented BCL offset/DST behavior is the portable policy |
| [Constructor argument metadata](constructor-arguments.md) | Exact sealed class, required constructor argument/getter and raw property-only, single-use, noninherited usage; operational reflection/TypeDescriptor consumers, strict compiler negatives, bounded thread/lifetime tests and 2,116 composed Linux cases; existing System.Xaml bodies/fields retained at that delivery | Constructor-based XAML serializer/reader integration and native Windows/macOS runtime edge comparisons; RelativeSource consumes Mode metadata in the separate delivery below |
| [Initialization usability metadata](usable-during-initialization.md) | Exact sealed System.Xaml attribute, bool constructor/getter, class-only single inherited usage; real reflection/TypeDescriptor, genuine/actual SDK callers and compiler negatives; 2,223 composed Linux cases, unchanged old System.Xaml bodies/fields and retained allocation controls | ResourceDictionary class attachment, actual initialization/URI publication and XAML schema/object-writer integration; native Windows/macOS verification |
| [Dependency-property invalidation](dependency-property-invalidation.md) | Canonical nonvirtual entry and effective nullable-oblivious call contract; accepted source/current/animation resolution, read-only refresh, callback authority and bounded thread/lifetime checks; 2,146 current Linux cases and unchanged genuine/actual SDK callers | Other dependency-object APIs and native provider/exception ordering; existing nullable context requires the explicitly recorded compiler carrier, and warmed refresh retains the measured 48 B publication phase |
| [Relative binding sources](relative-source.md) | Canonical extensible markup base, constructors, initialization and enum values; live self/template/ancestor/previous-occurrence updates, reentry authority, generated markup and dashboard interactions; 2,192 current Linux cases, genuine/actual SDK callers and real raster checks; the canonical FrameworkElement TemplatedParent getter is delivered separately above | Native Windows/macOS initialization/error policies, general same-context INPC reentry and broader collection-view/template inheritance; earlier RPF enum binaries require rebuilding, and allocation tradeoffs are documented |
| [Layout entrypoints](guides/layout-entrypoints.md) | Exact selected nonvirtual UIElement Measure/Arrange declarations, inherited FE entrypoints, resource preparation after dispatcher verification and preserved cache/reentry/exception behavior; 2,205 composed Linux cases, unchanged genuine/actual SDK callers and explicit invalid-override compiler negatives | Control-derived protected dispatch, canonical Core signatures/sealing and native Windows/macOS comparison; earlier RPF-only public overrides require migration, and no full layout parity is claimed |
| [Ambient-service call contract](iquery-ambient-contract.md) | Canonical IQueryAmbient nullable-oblivious input; strict unchanged nullable forwarding compiles, genuine/actual SDK runtime callers pass, full System.Xaml/PF body and field continuity verified; 2,099 composed Linux cases | Broader ambient loader/schema services, application-level contracts and native Windows/macOS verification |
| [Markup-extension return metadata](markup-extension-return-type.md) | Canonical sealed attribute, inherited class/single-use metadata, three constructors/two properties and exact obsolete/nullable contracts; original genuine and actual SDK callers, TypeDescriptor inheritance, compiler negatives and current 2,030-case Linux composition | Native null/legacy-value comparison, extension-wide annotations, general XAML services and dependent RelativeSource integration |
| [Resource dictionary value hooks](resource-dictionary-value-hooks.md) | Canonical protected override dispatch, cache permission for implicit styles and local/template DynamicResource expressions, callback authority and shared dashboard theme example | Other ResourceDictionary declarations, implicit DataTemplate consumer caching, and native WPF behavior comparison |
| [Merged resource dictionaries](resource-dictionary-collections.md) | Canonical collection getter ABI with real mutation, lookup and DynamicResource integration; previous RPF binaries require rebuilding | Other dictionary interfaces/signatures, initialization, loader behavior and native verification |
| [Binding source transfers](binding-transfer-reentry.md) | Current-source authority during conversion, bounded iterative settling, disposal/replacement authority, source-writing feedback handling and canonical IValueConverter annotations | Other binding contracts, complete relative/collection-view behavior and native verification |
| [XAML name scopes](name-scopes.md) | Canonical inheritable NameScope and System.Xaml interfaces, attached scopes, framework name services, live ElementName registration changes and an isolated dashboard lab | Full loader/template scope creation, content-element services and native verification |
| [Nullable foundation contracts](nullable-wpf-contracts.md) | Canonical nullable metadata at 17 selected extension/service boundaries, including actual derived factory and visual slots; unchanged strict WPF callers | Broader annotations, missing declarations, hierarchy/attribute/default differences and native verification |
| [DispatcherObject contracts](dispatcher-object-contracts.md) | Canonical abstract/protected-constructor/nonvirtual base surface, Dispatcher nullable return and three editor attributes; unchanged genuine/SDK callers, private field and execution | Broader dispatcher/threading behavior, descendant declarations and native Windows/macOS comparison |
| [DependencyObject call contracts](dependency-object-call-contracts.md) | Canonical named arguments across the eight existing property/key overloads and their framework specialization chains; existing binary callers retained | Missing dependency-object APIs and broader property-system behavior; property-method slot restrictions are delivered below |
| [Dependency-property call annotations](dependency-object-nullable-calls.md) | Canonical nullable-oblivious value/read/write/clear/current/coercion boundaries, including existing specialization chains; unchanged strict caller through eight static target families | Unrelated annotations, missing APIs and property-system correctness work; property-method slot restrictions are delivered below |
| [Dependency-object property-call extensibility](dependency-object-call-extensibility.md) | Four nonvirtual canonical entry points, all six property/key overloads checked through eight static families, protected RPF Core hooks preserving actual base dispatch; unchanged genuine callers and existing behavior, 2,030 composed Linux cases, fields and measured allocations retained | Other dependency-object declarations, invalidation, binding/animation producer integration and native verification; earlier RPF-only public overrides require migration/rebuild; notification spelling is delivered separately below |
| [Dependency-object notification parameters](dependency-object-notification-parameter.md) | Canonical `e` name across existing base/framework overrides, templates and affected SDK sources; unchanged WPF source and original compiled callers, 52-file symbol-bound migration, 8,203 unchanged method bodies and 2,045 composed Linux cases | Missing dependency-object declarations, invalidation, producer integration and native verification; earlier RPF-specific named `args:` calls require the canonical spelling |
| [Dependency-object type descriptors](dependency-object-types.md) | Canonical nonsealed descriptor, runtime-type getter, hierarchy/identity queries and operational metadata overloads; concurrent identity and collectible-type lifetime checks | Other dependency-object/property APIs, registered-owner unload policy and native verification |
| [Dependency-property serialization](dependency-property-serialization.md) | Canonical overridable dependency-object hook and real local-value/local-expression origin queries, including pending bindings and missing local resources | Complete serializers, canonical expression objects in local-value enumeration and derived public serialization APIs |
| [Dependency-object sealed state](dependency-object-sealing.md) | Canonical nonvirtual read-only getter backed by actual Freezable publication, clone/failure/graph/thread checks and no additional instance storage | Other internal sealing producers as their hierarchies are migrated; broader property-system and native parity |
| [Custom Freezable call annotations](freezable-nullable-calls.md) | Thirteen declaration islands resolve seventeen nullable views; all twenty-five canonical callables present, open extension hooks retained, unchanged real two-node/four-clone/freeze graph; source/IL/fields/private contracts preserved | Expression binding/animation behavior and native WPF comparison; notification spelling and base nonvirtual property slots are delivered separately above |
| [Dependency-object identity](dependency-object-equality.md) | Canonical final equality/hash override slots with reference identity, open class/public constructor retained, legal derived controls and independent-thread identity checks | Other dependency-object declarations and complete property-system behavior; base nonvirtual property slots are delivered above |
| [Source-preserving current values](dependency-current-values.md) | Current modifiers retain raw sources and installed expressions; accepted replacement boundaries, reentrant authority, clone/freeze/thread/lifetime behavior, unchanged public declarations and owner fields; 1,911 original integration cases | Binding admission before expression installation, binding local-expression projection, allocation optimization and native WPF comparison; ordinary publication is delivered separately below |
| [Dependency-property publication](dependency-property-publication-authority.md) | Transient authority across existing raw/effective layers, strict higher-expression preservation, callback failures, balanced cleanup and idle-thread lifetime; original 1,997-case Linux composition, unchanged public contracts/owner fields | Child-subproperty producer bridge, binding preadmission, InvalidateProperty, frame allocation optimization and native comparison; animation integration is recorded separately below |
| [Animation publication](animation-publication-authority.md) | Accepted handoff/removal/held and clock timing changes invalidate obsolete property attempts; callback-driven clock-list mutation preserves current values and suppresses obsolete continuation errors; 2,099 composed Linux tests, actual retained-opacity pixels, unchanged genuine/SDK callers, canonical API/fields and measured allocations | Other animation declarations, UIElement/ContentElement animation engines, child-subproperty acceptance and native Windows/macOS behavior/performance verification |
| [Dependency-property identities](dependency-property-identities.md) | Canonical index/type-check and hash/string APIs, concurrent/reentrant identity publication, weak registration lifetime, and nullable-oblivious value-validation callbacks | Semantic attribute/converter gaps, full value-source behavior and native WPF comparisons |
| [Dependency-property/key annotations](dependency-property-nullable-calls.md) | Seventy-four unique nullable positions plus six property views; unchanged strict SDK caller and real writable/read-only registration, metadata, validation and authorized-key graph; bodies and field layout retained | Dependency-property converter/semantic attribute gaps, complete property-system behavior and native WPF comparison |
| [Dependency-property callbacks](property-callback-contracts.md) | Canonical CoerceValueCallback and PropertyChangedCallback names and nullable metadata; unchanged genuine/source-SDK callers and delegate runtime signatures | Other property/event annotations and stale effective-publication fixes |
| [Property metadata call annotations](property-metadata-nullable-calls.md) | Twenty-five unique nullable positions and three property views on PropertyMetadata/UIPropertyMetadata; unchanged strict SDK callers and real derived metadata graph; execution and field layout retained | Semantic attribute/converter gaps and broader metadata/property-system behavior |
| [Dependency-property change arguments](property-change-args-contracts.md) | Canonical nullable metadata at seven unique method positions and three property views, including ordinary old/new-value unboxing; unchanged runtime signatures and storage | Separate value/equality behavior review, native verification and broader property-system parity |
| [Dispatcher operations](dispatcher-operations.md) | Canonical nonsealed generic operation and InvokeAsync overloads, typed/base task identity, real owner/nested/foreign waits, cancellation cleanup and corrected enum values; existing shutdown-lifetime scopes retained | Mutable priority, remaining invocation/annotation/frame/hook contracts and native behavior comparison |
| [Dispatcher result snapshots](dispatcher-operation-result.md) | Canonical nongeneric Result getter, actual generic/legacy payloads, nonblocking owner/foreign reads, stable result ownership and unchanged bounded allocation costs | Native terminal-result policies, remaining operation/priority declarations and broader Dispatcher parity |
| [Dispatcher operation events](dispatcher-operation-events.md) | Two canonical events/four accessors, terminal delivery after task settlement, shutdown cleanup outside locks, timer restart/identity, bounded race and live-thread lifetime controls; no fields or default allocation increase | Native ordering/error/late-subscription comparison, mutable priority and complete dispatcher contracts |
| [Dispatcher priority validation](dispatcher-priority-validation.md) | Canonical static method, numeric range/InvalidEnumArgumentException/diagnostic name, unchanged WPF and actual SDK callers; existing Dispatcher execution/fields preserved and valid calls allocate zero warmed bytes; 2,004 composed Linux cases | Remaining dispatcher methods, native validation and operation-priority mutation; raw compiler nullable carrier difference remains explicit |
| [Dispatcher operation callbacks](dispatcher-operation-callback.md) | Canonical delegate and facade identity, exact raw public metadata, unchanged genuine/SDK callers, nine operation/thread/error regressions and four managed lifetime scenarios; zero warmed cached-call allocation and 2,024 composed Linux cases | Remaining dispatcher overloads and native Windows/macOS validation; generated delegate asynchronous methods follow the available CLR's policy |
| [Dispatcher allocation optimization](validation/dispatcher-optimization-root/README.md) | Lazy cancellation gate saves 40 B per default-token operation in the fixed queue/pump workload; retained public contracts, cancellation lifetimes and regression coverage | Representative application timing, native WPF performance comparison and further optimizations after operational coverage |
| [Visual ancestry queries](visual-ancestry.md) | Three canonical methods over physical parent identities, existing viewport/3D bridge, reparent/thread/lifetime cases and O(1) auxiliary storage; unchanged fields/existing execution, nine warmed zero-allocation cases and current 2,015 Linux regressions | Native self/exception/thread-order policies; abstract-constructor/VisualParent migration, transforms, hit testing, remaining Visual/3D APIs and host rendering |

### Why base-first matters

The actual declaration graph has 1,557 in-scope edges and no cycles. Its largest inheritance/interface fanouts include:

| Foundation | Transitive dependent types |
| --- | ---: |
| `DispatcherObject` | 862 |
| `DependencyObject` | 663 |
| `Freezable` | 374 |
| `IQueryAmbient` | 245 |
| `IAddChild` | 223 |
| `Visual` | 211 |
| `UIElement` | 206 |
| `FrameworkElement` | 205 |

Fanout measures this declared graph only. It excludes method-parameter dependencies and runtime usage, so a zero-fanout service such as `Dispatcher` or `ResourceDictionary` can still be an urgent operational prerequisite. A missing base cannot be papered over with sealed leaf classes or dummy override hooks.

## Scope and remaining inventory debt

The queue inventories the pinned Microsoft Windows Desktop reference pack **10.0.13** using public/protected PE declaration metadata only. No Microsoft method bodies are read and no Microsoft assemblies are execution-loaded.

| Assembly group | Accessible types |
| --- | ---: |
| `WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Xaml` | 1,928 |
| Six `PresentationFramework.*` theme assemblies | 47 |
| `PresentationUI` | 1 |
| `System.Windows.Controls.Ribbon` | 117 |
| `ReachFramework`, `System.Printing`, `System.IO.Packaging` | 155 |
| Four `UIAutomation*` assemblies | 154 |
| `System.Windows.Input.Manipulations`, `System.Windows.Presentation` | 17 |
| `WindowsFormsIntegration` | 9 |
| **Total** | **2,428** |

Repeated theme type names retain their assembly-qualified identities. Exported type forwards do not create duplicate definition rows. `System.IO.Packaging` and UI Automation are shared desktop/document dependencies, and Windows Forms integration is an interop contract surface; this expanded denominator is broader than the four core WPF assemblies. The entire Windows Forms framework, designer framework, BCL and unrelated Windows Desktop support assemblies are not counted as WPF implementation work. Their externally referenced contracts and native dependencies still require review. Resource/theme payloads, compiler/build targets, annotations and custom attributes are additional non-type parity work; this type inventory is not a complete denominator for all WPF behavior.

All selected files except `System.Printing.dll` carry `ReferenceAssemblyAttribute`. The printing file is an explicitly admitted, SHA-pinned file from the same reference-pack directory; only its public declaration metadata is inspected. This exception does not assert that it is a body-free forwarding facade.

`WebBrowser`, browser interoperability and Servo remain user-owned and excluded from implementation work. Their reference rows may remain in the inventory. Desktop compatibility precedes mobile work. Production and validation additions use C# or Rust; the existing Certum signing Python remains untouched.

## Completion and optimization rules

A feature closes only after canonical public/protected signatures, assembly identity, inheritance and override behavior are checked; its operations work; meaningful callers and integration tests pass; applicable ownership, thread, lifetime and visual scenarios pass; and README/user documentation accompanies a reviewed unsigned commit. Pull current main before starting the next section. Preserve local evidence while GitHub Actions credits are unavailable.

Native Linux results are distinguished from reference compilation and native Windows/macOS execution. Genuine WPF-reference compilation on Linux verifies source signatures and generated markup artifacts, not Windows runtime behavior. No feature becomes fully cross-platform certified from compilation alone.

After the base implementation is operational, optimize measured bottlenecks using fixed inputs and preserved before/after actors. Track throughput/latency, allocation volume, retained memory, startup and shutdown as appropriate. Compare declaration gates before and after optimization and rerun affected integration/visual tests. Do not trade required override slots, thread rules or memory safety for speed, and do not claim WPF performance equality without a representative native WPF comparison.

Optional RPF conveniences may offer faster or simpler paths, but ordinary WPF callers continue using the canonical API without source changes. Document any optional migration with equivalent behavior, tradeoffs and measurements. Existing RPF extension conflicts that require rebuilding are reported explicitly; an extension is not a substitute for a missing WPF API.

See [API extensibility rules](api-extensibility.md), the [desktop compatibility backlog](desktop-compatibility-backlog.md), and the [priority tool](../tools/WpfApiPriorityPlan/README.md) for regeneration and scope details.
