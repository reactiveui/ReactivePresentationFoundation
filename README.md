# Reactive Presentation Foundation (RPF)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/rpf-header-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/rpf-header-light.svg">
  <img alt="Reactive Presentation Foundation — Build once. Run everywhere. Reactively." src="assets/branding/rpf-header-light.png" width="1200">
</picture>

**Build once. Run everywhere. Reactively.**

### The future of XAML is reactive.

RPF is a cross-platform reactive UI framework. Its compatibility goal is to run ordinary WPF applications and libraries on Windows, Linux and macOS by changing the project SDK, preserving WPF APIs and observable behavior. RPF-specific features extend that API. Android and iOS follow desktop compatibility.

**Development preview:** Windows builds retain Microsoft WPF. Portable builds use an independently authored C# runtime and XML XAML compiler, ReactiveUI.Primitives, SkiaSharp 4 and a Rust window bridge. Portable compatibility covers a defined subset; this is not full WPF parity. Preview packages are built locally and have not been published to NuGet.

The [2026-10-16 API inventory](docs/validation/api-parity-inventory-f71c/README.md) at `f71c0be1` finds 380 of 2,428 pinned WPF type identities present, with 2,048 absent. It records 5,227 SDK-signature and 4,928 stricter declaration matches among 37,100 reference rows. These declaration counts include accessors and do not measure functional completion. The [inheritance-ordered work list](docs/api-parity-worklist.md) links the dated queue, remaining base contracts and separate implementation evidence.

A separate [runtime attribute audit](docs/validation/public-runtime-attributes/README.md), with a C# metadata utility, checks compatibility metadata omitted by public reference assemblies. It identifies converter and serializer prerequisites for the base-first work list. Its metadata differences do not change the dated API counts or establish functional parity.

## Guide contents

- [Get started](#get-started)
- [Migrate an application or control library](#migrate-an-application-or-control-library)
- [Choose the backend and operating system](#choose-the-backend-and-operating-system)
- [Target frameworks and multiple TFMs](#target-frameworks-and-multiple-tfms)
- [Build, run and publish](#build-run-and-publish)
- [Implemented UI features](#implemented-ui-features)
- [Desktop compatibility roadmap](docs/desktop-compatibility-backlog.md)
- [Inheritance-ordered WPF API work list](docs/api-parity-worklist.md)
- [API inheritance and extensibility](docs/api-extensibility.md)
- [Value serializers and application contexts](docs/guides/value-serializers.md)
- [ValueSerializer base conversion contracts](docs/guides/value-serializer-base-contracts.md)
- [DateTime serialization](docs/guides/date-time-serialization.md)
- [Constructor argument metadata](docs/constructor-arguments.md)
- [Resource dictionary initialization](docs/resource-dictionary-initialization.md)
- [Generated XAML initialization on failure](docs/xaml-initialization-settlement.md)
- [Generated Resources population](docs/xaml-resources-initialization.md)
- [Dependency-property invalidation](docs/dependency-property-invalidation.md)
- [Dispatcher operation priority](docs/dispatcher-operation-priority.md)
- [XAML type and root-object services](docs/xaml-service-contracts.md)
- [Extending content-control layout](docs/content-control-layout.md)
- [Extending ItemsControl layout](docs/items-control-layout-dispatch.md)
- [Extending HeaderedItemsControl layout](docs/headered-items-control-layout-dispatch.md)
- [Current-changing event contracts](docs/current-changing-primitives.md)
- [Sort-description foundations](docs/sort-descriptions.md)
- [Group descriptions](docs/group-descriptions.md)
- [Nonvisual OneWay binding](docs/nonvisual-oneway-binding.md)
- [Compiled component connector contract](docs/component-connector-contracts.md)
- [Content-element name services](docs/framework-content-element-name-services.md)
- [XAML line information services](docs/xaml-line-info.md)
- [XAML destination, prefix and name services](docs/xaml-writer-services.md)
- [Indexed XAML reader service](docs/xaml-indexing-reader.md)
- [XAML namespace declarations and resolver services](docs/xaml-namespaces.md)
- [Desktop validation record](docs/desktop-validation.md)
- [Linux D-Bus transport](docs/linux-dbus.md)
- [Reactive properties, events and scheduling](#reactive-properties-events-and-scheduling)
- [SDK options and package replacements](#sdk-options-and-package-replacements)
- [Troubleshooting and compatibility limits](#troubleshooting-and-compatibility-limits)
- [Repository tooling, verification and releases](#repository-tooling-verification-and-releases)

## Get started

Use the .NET SDK selected by [global.json](global.json): **11.0.100-rc.2.26504.105**, rolling forward to compatible installed patches with prereleases enabled. The packaged XAML compiler runs on .NET 10, so install a .NET 10 runtime alongside the build SDK. Rust stable is required to build the repository's native assets; consumers of complete packages do not need Rust. Windows MSVC native builds need the Visual Studio C++ linker and Windows SDK. Linux native window builds need X11/Wayland development libraries.

From this repository, build host native assets and a local package set:

```text
dotnet run tools/Build.cs -- native
dotnet run tools/Build.cs -- pack --allow-partial-native
dotnet run --project samples/WpfSdkSwitch -c Release
```

Partial packages are for local development on the available architectures. Complete distribution packages require both Rust libraries for all six supported RIDs. Packing writes packages to `artifacts/packages`, generates `samples/global.json` with the actual SDK package version, and generates the sample package-version props. [samples/NuGet.Config](samples/NuGet.Config) resolves that feed and nuget.org using an isolated verification cache.

For an application outside this repository:

1. Obtain a complete RPF package set or build local packages above.
2. Add its directory to your application's `NuGet.Config`. Keep nuget.org available for dependencies.
3. Resolve `RPF.Sdk` at the **actual version in your package set**, either with `Project Sdk="RPF.Sdk/ACTUAL_PACKAGE_VERSION"` or a `global.json` `msbuild-sdks` entry.
4. Restore and build using a suitable SDK for the application's TFM, with the .NET 10 compiler runtime installed. Do not copy the literal version placeholder below.

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="RPFLocal" value="D:/packages/rpf" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

```json
{
  "sdk": { "version": "11.0.100-rc.2.26504.105", "rollForward": "latestPatch", "allowPrerelease": true },
  "msbuild-sdks": { "RPF.Sdk": "ACTUAL_PACKAGE_VERSION" }
}
```

MinVer derives the package version from full Git history and `v`-prefixed tags, with a `0.1` minimum and `preview.0` prerelease identifiers. The SDK embeds the same version in its RPF runtime references. Use matching SDK and runtime packages; a development checkout does not imply a fixed published version.

## Migrate an application or control library

With SDK resolution configured, replace `Microsoft.NET.Sdk` with `RPF.Sdk`. Preserve the existing XAML, code-behind, `UseWPF`, target framework and project references for the first migration check:

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

[WpfSdkSwitch](samples/WpfSdkSwitch), [ControlGallery](samples/ControlGallery) and [TaskBoard](samples/TaskBoard) include `.csproj.before` files recording this SDK-only change. Windows uses the original WPF implementation; the portable compiler generates `InitializeComponent`, named fields, resource factories and application startup from supported source XAML.

For a reusable library, change its SDK too, retain `UseWPF=true`, and use `OutputType=Library` or omit `OutputType`. [CompatibilityControls](samples/CompatibilityControls) demonstrates a separately compiled UserControl and theme dictionary referenced by [CompatibilityApp](samples/CompatibilityApp). The SDK adds the portable presentation and reactive packages to libraries; applications additionally receive rendering, window hosting and binary compatibility packages. A control library does not need its own native window assets.

Inventory Windows-specific packages, interop and unsupported controls before portable deployment. An SDK swap cannot translate arbitrary Windows dependencies. Prefer rebuilding available library source through RPF. For precompiled WPF assemblies, the portable launcher uses an isolated assembly load context, presentation identity replacements and a WindowsBase forwarding facade. The BAML loader handles supported existing compiled resources and component connections. Unchanged dependency-property controls and genuine BAML fixtures are checked in tests; arbitrary third-party assemblies and the complete BAML protocol are not covered. See [binary compatibility and assembly identity details](docs/architecture-and-compatibility.md#reusable-control-libraries-and-replacements).

Portable `Application.Current` is unavailable during construction and until the completed application is registered by `RPF.Presentation.PresentationRuntime.ActivateApplication(app)`. Generated entry points register after construction and before `InitializeComponent`; `Run` also activates. Activation uses compare-and-exchange, notifies resources once and preserves repeated activation of the same instance. The optional construction scope owns only its accepted completed factory result and cleans it if activation fails, preserving the original exception. Current remains published after shutdown; shutdown timing and full WPF Application parity remain gaps. See [application construction and startup ownership](docs/application-construction-lifetime.md). The separate [constructor compatibility validation](docs/validation/application-current-compatibility/README.md) preserves historical early-publication evidence and does not validate this selected startup contract.

Portable Application also inherits the existing DispatcherObject and its creating Dispatcher, CheckAccess and VerifyAccess, with one owner reference. MainWindow returns null before assignment or after explicit clearing; owner-bound properties and operations reject foreign access. The [dispatcher ownership guide](docs/application-dispatcher-ownership.md) describes the current ownership contract. The [separate ancestry validation](docs/validation/application-dispatcher-ancestry/README.md) preserves historical tests, construction probes and a Microsoft-WPF-compiled binary ancestry check; its early-publication executions do not validate this revision. Existing Run preflight errors and caller state are preserved. IQueryAmbient, complete resources semantics, first-instantiated-window registration and Application event/shutdown timing remain gaps.

Portable Application resources support ambient scope assignment, atomic null clearing and cross-thread FindResource/TryFindResource lookup over synchronized local entries and merged snapshots. Dynamic expressions preserve later scope replacements and expression changes made inside effective-value callbacks; the next owner read or layout settles interrupted work without allocating snapshots on warm reads. The [resource guide](docs/application-resources.md) and [separate validation](docs/validation/application-resources/README.md) record the actual behavior and remaining System-resource fallback and IQueryAmbient gaps.

The separate [merged-resource lookup optimization](docs/validation/resource-lookup-allocation/README.md) removes per-read managed allocation for up to eight active dictionary ancestors and reduces deeper-path allocation. Local lookup and construction allocations stay unchanged in the measured scenarios. The recorded depth-32 comparison is about 2.2% slower; the evidence preserves this tradeoff and does not claim a universal speed improvement.

[`ResourceDictionary` initialization](docs/resource-dictionary-initialization.md) provides the canonical `ISupportInitialize` and dictionary-specific `INameScope` methods and class metadata. Accepted edits remain readable while owner notifications are coalesced; callback reentry, partial source failures, foreign completion and retained collection lifetime are tested. All 2,260 composed Linux tests pass, with unchanged measured constructor and collection-change allocations and zero-allocation warmed Begin/End calls without subscribers. URI context, nested source authority and native Windows/macOS validation remain separate work; [generated Resources population](docs/xaml-resources-initialization.md) and failure cleanup are documented separately.

Binding construction rolls back partially registered source notifications, including an add accessor that stores its handler before throwing. Retirement attempts every path segment and preserves the first error; genuine lifetime and successful-path allocation checks are recorded in [binding construction and subscription ownership](docs/binding-constructor-ownership.md). This scoped repair does not change element-inventory totals. The [combined Header/resource/binding gate](docs/validation/resource-binding-combined-300c549/README.md) passes 1,045 presentation tests with zero failures/skips.

Portable `FrameworkElement.SetBinding` now exposes the WPF `BindingBase`/`BindingExpressionBase` overload and string shorthand, using real markup services, definition options, target lifetime and the existing single-source transfer engine. `Binding.DoNothing` is a readonly field. Generic typed/object markup round trips and unchanged Microsoft-reference binaries exercise the implementation; superseded construction, subscriptions and expression-owned property publications preserve the later owner. The [base contract guide](docs/validation/setbinding-base/README.md) and [current admission](docs/validation/setbinding-current/README.md) retain exact failures, migration and callback tests, coherent dependency audits, allocation costs and timing limits. MultiBinding/PriorityBinding, general property-transaction timing, broader conversion recovery and full WPF compatibility remain gaps.

[Nonvisual OneTime binding](docs/nonvisual-one-time-bindings.md) supports explicit nonnull sources on ordinary `DependencyObject` and `FrameworkContentElement`, including raw local `BindingExpression` identity, explicit refresh, current values and cleanup. Its delivery passed 2,427 composed Linux tests. Ordinary object construction and warmed reads were unchanged; the retained element-binding workload allocated 8 bytes more per operation.

[Nonvisual OneWay binding](docs/nonvisual-oneway-binding.md) extends those targets with automatic source updates, dispatcher delivery, weak queued callbacks and subscription cleanup. All 36 focused cases and 2,599 composed Linux tests pass. The retained allocation workloads are unchanged; general live-subscription costs remain unmeasured. Other nonvisual modes, contextual sources and Freezable/Animatable targets remain separate work.

Portable `FrameworkElement` supports real logical parents, derived logical membership, inherited DataContext/resources and existing text formatting across distinct logical and visual owners. The [logical ownership guide](docs/framework-logical-ownership.md) and [validation record](docs/validation/framework-logical-ownership/README.md) preserve unchanged WPF-reference binaries, callback/reentry and lifetime checks, 1,306 composed presentation tests and the remaining collection and event-ABI gaps. A matched private-snapshot comparison removes the measured 960-byte allocation from a warmed one-child DataContext write pair; broader performance costs and limits remain documented.

The three existing [FrameworkElement name-service APIs](docs/framework-element-name-contracts.md) preserve WPF's nullable-oblivious contracts, allowing unchanged nullable forwarding code to compile with warnings treated as errors. That declaration-only delivery passed 2,233 composed Linux tests with unchanged runtime behavior.

[`FrameworkContentElement` name services](docs/framework-content-element-name-services.md) add canonical `FindName`, `RegisterName` and `UnregisterName` over explicit scopes on the current content/visual parent route. Callback-driven traversal is bounded, and lookup adds no fields or registration table. Unchanged genuine-reference and SDK callers pass alongside 2,331 composed Linux tests; warmed lookup/mutation pairs allocate zero bytes. Broader nonvisual binding, loader registration and native Windows/macOS validation remain pending.

[`Decorator` and custom XAML content](docs/decorator-content.md) add the canonical single-child base and `Border` inheritance, virtual child assignments, logical/visual ownership and WPF layout overrides. The [shared example](samples/DecoratorContent) exercises custom controls and ordered `IAddChild` content; the dashboard catalog checks inherited bindings through nested decorators. See the guide for supported behavior and platform validation limits.

Custom controls can override the canonical [`OnVisualParentChanged(DependencyObject oldParent)` hook](docs/visual-parent-notifications.md) on Visual and FrameworkElement. It receives the captured previous physical parent and preserves existing RPF parameterless overrides through a shared dispatch path. Public metadata and unchanged WPF-compiled callers cover the API bridge; broader visual, input and platform parity remain separate work.

Classes derived directly from `Control` can override WPF's protected `MeasureOverride` and `ArrangeOverride` hooks, including base forwarding to the retained template. The [layout guide](docs/control-layout-dispatch.md), [C# raster lab](samples/LayoutControlLab/README.md) and dashboard **Layout lab** exercise sizing, alignment, resizing and pointer bounds. That delivery passed 2,233 Linux tests; native Windows/macOS validation and canonical framework Core signatures remain pending.

[`ContentControl` and `UserControl` layout](docs/content-control-layout.md) now dispatches those inherited canonical overrides, with replacement and base-calling examples. Real Skia images and dashboard interactions verify sizing, hit bounds and resizing; reentry, thread rejection and lifetime checks pass alongside 2,290 composed Linux tests. All fifteen paired allocation measurements remain equal. The subsequent [ItemsControl dispatch repair](docs/items-control-layout-dispatch.md) enables inherited replacement/base overrides, with retained container lifecycle, two new rendered scenes and six dashboard modes. All 2,348 composed Linux tests pass and all 35 paired allocation rows are unchanged. HeaderedItemsControl is extended below; concrete selector descendants and proper ItemsPresenter/template hosting remain separate work.

[HeaderedItemsControl layout](docs/headered-items-control-layout-dispatch.md) supports inherited replacement and base-calling overrides, including explicit templates. Two more dashboard scenes check header/item placement, hit bounds and resizing. All 2,386 composed Linux tests pass; cached layout allocates zero bytes and 35 of 36 allocation rows are unchanged. The remaining case drops from 72 to zero bytes when an override skips default template work. HeaderedContentControl is extended below; remaining descendants are separate work.

[HeaderedContentControl layout](docs/guides/headered-content-layout-dispatch.md) now dispatches inherited canonical callbacks for replacement and base forwarding, including live template changes. Ten dashboard modes and two new raster scenes check geometry, pixels, hit bounds and resize. All 2,452 composed Linux tests pass; cached layout allocates zero bytes, with 25 of 32 allocation rows unchanged and seven lower. Existing header reentry errors and GroupBox/Expander/TabItem routes remain documented work.

[`ContentControl` and `UserControl` markup](docs/content-control-markup.md) supports inherited `IAddChild`, the `Content` content property and protected virtual `AddChild`/`AddText` overrides. Custom views accept implicit objects, explicit `.Content` and text through the portable compiler. [Logical content and change notifications](docs/content-logical-ownership.md) describes the canonical `OnContentChanged` override, adopted-content enumeration and ownership across templates and presenters. `FrameworkContentElement` provides inherited `DataContext` and its typed change event. The shared example and dashboard exercise these contracts before layout; the scoped guide records verification and remaining compatibility limits.

Portable `UIElementCollection.Add(UIElement)` now returns the insertion index through the typed and nongeneric `IList` paths, including initialization callbacks that add or reparent children. The [collection contract](docs/uielementcollection-add.md) and [current validation](docs/validation/uielementcollection-add-current-cb8a/README.md) record unchanged Microsoft-reference binaries, 1,129 presentation tests, 153 Skia tests and targeted SDK checks. Warmed reused-child Add/Remove operations allocate zero measured bytes in both compared versions; constructor, logical-parent and remaining member-shape compatibility are still incomplete.

## Choose the backend and operating system

The **backend** chooses the UI implementation. The **TFM** chooses the managed API target. A **runtime identifier (RID)** chooses the OS and architecture for native assets and deployment. A Windows-looking source TFM can be normalized to `net10.0` by the portable SDK; it does not force a Windows deployment.

The current [SDK selection rules](src/RPF.Sdk/Sdk/Sdk.targets) are:

| Project/build situation | Automatic backend |
| --- | --- |
| Windows TFM, no RID, building on Windows | `WindowsWpf` |
| Windows TFM and `win-*` RID | `WindowsWpf` |
| Windows TFM and Linux/macOS RID | `Portable` |
| Windows TFM, no RID, building on Linux/macOS | `Portable` |
| Plain `net10.0` TFM | `Portable` |
| Windows host, Windows TFM, `UseWPF=true`, design-time build | `WindowsWpf`, including when Portable was requested |

Set `-p:RPFBackend=Portable` to use RPF on Windows or `-p:RPFBackend=WindowsWpf` to explicitly choose native WPF. Native WPF requires a Windows TFM and runs on Windows. Selecting it does not make it executable on Linux/macOS. Backend names are case-sensitive in the SDK validation.

| Deployment target | RID | Usual UI backend |
| --- | --- | --- |
| Windows x64 / Arm64 | `win-x64` / `win-arm64` | Microsoft WPF; Portable is optional |
| Linux x64 / Arm64 | `linux-x64` / `linux-arm64` | Portable |
| macOS Intel / Apple Silicon | `osx-x64` / `osx-arm64` | Portable |

These are the six packaged native asset targets. Runtime tests on hosted runners validate those runner architectures; asset packaging alone does not establish execution on every architecture. Publish for one RID per distribution and test that distribution on its target OS. Native compilation for another RID also requires its toolchain; passing a RID is not a universal cross-compiler.

Visual Studio on Windows retains the Microsoft WPF designer for Windows-targeted projects. Visual Studio 2026 was checked with the window and reusable UserControl fixtures. Open `samples/RPF.Samples.slnx` after packaging. Linux/macOS developers can build and run with VS Code, Rider or another editor. Build once to generate XAML members for subsequent code completion. A portable visual designer, hot reload and Rider designer integration are not supplied or verified.

## Target frameworks and multiple TFMs

Runtime packages include `net8.0`, `net9.0`, `net10.0` and `net11.0` assets. `RPF.Reactive` additionally includes the matching Windows TFMs for Microsoft WPF applications. The XAML compiler and SDK build-time tools remain `net10.0`: the compiler host requirement and application runtime TFM are separate choices. .NET 11 uses the pinned release-candidate SDK until a stable release is adopted. The reactive dependency graph does not provide a .NET Standard target; these packages require .NET 8 or newer.

Precompiled third-party assemblies retain their original minimum .NET runtime. RPF cannot make an unchanged .NET 10 binary run on .NET 8; rebuild available source for the lower target. Binary fixture tests preserve their original .NET 10 assemblies and run on .NET 10 and 11.

For portable WPF compatibility, `UseWPF=true` remains the opt-in in the source project. The SDK records it, disables the Microsoft WPF compiler, strips the `-windows` suffix (including its OS version), clears Windows platform properties and removes Windows Desktop framework references. Thus `net10.0-windows` becomes an effective `net10.0` build when Portable is selected.

MSBuild `TargetFrameworks` is available, but **do not treat `net10.0;net10.0-windows` as two distinct portable builds**. Both normalize to `net10.0`; the default generated-XAML directory also uses that effective TFM. Avoid normalized duplicates and shared output directories. To select the managed target for each backend, use mutually exclusive conditions:

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <UseWPF>true</UseWPF>
    <TargetFramework />
    <TargetFrameworks Condition="'$(RPFBackend)' != 'Portable'">net8.0-windows;net9.0-windows;net10.0-windows;net11.0-windows</TargetFrameworks>
    <TargetFrameworks Condition="'$(RPFBackend)' == 'Portable'">net8.0;net9.0;net10.0;net11.0</TargetFrameworks>
  </PropertyGroup>
</Project>
```

```text
dotnet build MyApp.csproj -c Release -p:RPFBackend=WindowsWpf
dotnet build MyApp.csproj -c Release -p:RPFBackend=Portable
```

For a Windows build and a portable build from a genuinely multi-targeted project, select one original TFM per command:

```xml
<PropertyGroup>
  <TargetFrameworks>net10.0;net10.0-windows</TargetFrameworks>
  <UseWPF>true</UseWPF>
</PropertyGroup>
```

```text
dotnet build MyApp.csproj -c Release -f net10.0-windows -p:RPFBackend=WindowsWpf
dotnet build MyApp.csproj -c Release -f net10.0 -p:RPFBackend=Portable
```

An unqualified all-TFM portable build can normalize both entries to the same target; use the explicit commands above. Do not run builds with the same effective TFM concurrently against shared `obj`/generated files. If your solution already sets `TargetFramework` in `Directory.Build.props`, remove or condition that single-TFM setting when introducing `TargetFrameworks`. Conditional source/items are evaluated during the SDK's normalization, so validate conditions that depend on the original Windows suffix. For six OS distributions of the same .NET 10 app, publish six RIDs rather than inventing six TFMs.

## Build, run and publish

After packages have been built, run the sample natively on Windows or portably on any supported host:

```text
dotnet run --project samples/ControlGallery -c Release
dotnet run --project samples/ControlGallery -c Release -p:RPFBackend=Portable
```

A Windows-source-TFM application can be published explicitly for each OS:

```text
dotnet publish samples/TaskBoard -c Release -r win-x64 --self-contained false -o artifacts/publish/taskboard-win-x64
dotnet publish samples/TaskBoard -c Release -r linux-x64 --self-contained false -o artifacts/publish/taskboard-linux-x64
dotnet publish samples/TaskBoard -c Release -r osx-arm64 --self-contained false -o artifacts/publish/taskboard-osx-arm64
```

Windows RID publishing defaults to native WPF for the sample's Windows TFM. Add `-p:RPFBackend=Portable` to a Windows publish to test the portable implementation. Replace the RID and output directory for the remaining architectures. Use `-f` as shown above when publishing a multi-targeted project.

Framework-dependent output (`--self-contained false`) needs a suitable .NET runtime on the target machine, including the Windows Desktop runtime for native WPF. `--self-contained true` adds the runtime and increases distribution size. Run the published executable on its target OS, or use `dotnet MyApp.dll` with the required runtime. NativeAOT, trimming and single-file compatibility are not established by these examples.

Portable Release publishing removes native `.pdb` files by default; managed application symbols remain. The separate Rust geometry package is opt-in. Use one RID to avoid distributing unrelated architectures. See [distribution options](docs/architecture-and-compatibility.md#distribution-size).

[Generated XAML initialization cleanup](docs/xaml-initialization-settlement.md) attempts outstanding `EndInit` calls after a construction or assignment failure, preserves the original exception, and keeps template invocations independent. Its 443-test SDK run includes 14 new execution cases. Representative construction allocations are unchanged; generated code size increases are recorded. Native Windows/macOS validation remains open.

[Generated Resources population](docs/xaml-resources-initialization.md) now captures and initializes one dictionary per nonempty property block, preserving live template lookup and original cleanup errors. All 467 SDK tests pass, including 24 new execution cases. Same-fixture construction allocations are unchanged; getter counts drop from two to one for a two-entry block. Effectful getters run before resource constructors, an explicit portable ordering policy.

[XAML destination, prefix and name services](docs/xaml-writer-services.md) add the canonical `IDestinationTypeProvider`, `INamespacePrefixLookup` and `IXamlNameProvider` interfaces. Unchanged genuine-reference and SDK examples consume all three through a real service provider. All 2,331 composed Linux tests pass, with existing System.Xaml bodies and fields unchanged. Framework-owned serialization and automatic service production remain open.

[Indexed XAML reader service](docs/xaml-indexing-reader.md) adds the canonical `IXamlIndexingReader` contract. The unchanged C# example combines it with line information to seek through actual XML nodes. Genuine-reference and SDK callers pass alongside 2,348 composed Linux tests; a complete framework XAML reader remains separate work.

[Namespace declarations and resolver services](docs/xaml-namespaces.md) provide the canonical open `NamespaceDeclaration` class and `IXamlNamespaceResolver` interface. Original WPF-reference and SDK callers pass, including real XML namespace scopes and derivation, with all 2,368 composed Linux tests passing. Constructor edge behavior was checked through public APIs of the signed official managed assembly; native Windows verification and automatic framework service production remain open.

[Sort-description foundations](docs/sort-descriptions.md) provide the canonical value and extensible collection with stored-copy sealing. The [collection correction](docs/validation/sort-description-collection-correction/README.md) matches observed WPF replacement notifications (`Remove` then `Add`) and `Empty` client capabilities, including reentry and exception ordering. All 2,434 composed Linux tests pass. Unsubscribed replacement allocates zero warmed bytes; subscribed replacement increases from 160 to 208 bytes for the paired notifications. Collection-view engines remain separate work.

## Implemented UI features

The table describes the portable preview. Native Windows builds retain Microsoft WPF's implementation.

| Area | Implemented behavior and examples | Limits/source |
| --- | --- | --- |
| Application and XAML | `App.xaml`, `x:Class`, `x:Name`, `InitializeComponent`, `StartupUri`, event hookups, CLR namespace types, generated resource factories | [Compiler](src/RPF.Xaml.Compiler/Compiler.cs); source XAML is scanned recursively outside build output, rather than implementing every Microsoft Page-item behavior |
| Controls and containers | `Window`, layout panels, `Decorator`, `Border`, text and button controls, content controls, `ItemsControl`, range controls, headered controls, `ComboBox`, `ScrollViewer`, `RichTextBox`, `Image` and `Separator` | Exact [compiler type subset](src/RPF.Xaml.Compiler/XamlTypes.cs); ItemsControl is a nonselecting base and does not virtualize; the guarded ProgressBar feature overlay on base commit `f56d8fde` provides partial indeterminate feedback for default horizontal and vertical tracks while preserving `Value`; see the [ProgressBar guide and scoped evidence](docs/progressbar.md) |
| Layout and drawing | Measure/arrange, margins, padding, alignment, nested offsets, ordered panel child insertion/replacement, solid colors/brushes, rectangles, text, opacity and reactive `ClipToBounds` | [PresentationFramework](src/RPF.PresentationFramework), [Skia renderer](src/RPF.Wpf.Skia); invalid child replacements preserve the existing visual; full WPF layout/rendering parity is incomplete |
| Resources | Element/ancestor/application lookup, merged dictionaries, relative/component dictionary URIs, StaticResource and DynamicResource replacement | [Resource compiler](src/RPF.Xaml.Compiler/ResourceEmitter.cs), [CompatibilityControls themes](samples/CompatibilityControls/Themes) |
| Styles | Explicit and implicit styles, WPF-shaped setter collections, automatic sealing, property/data triggers and multi-condition variants | [Setter guide](docs/style-setters.md); local values outrank template/style layers, not the full WPF precedence model |
| Templates | ControlTemplate, DataTemplate, TemplateBinding, ContentPresenter, named template trigger targets | [ControlGallery](samples/ControlGallery/MainWindow.xaml); no arbitrary markup-extension support |
| Binding | BindingBase/BindingExpressionBase hierarchy, markup services, DataContext, INPC updates, nested paths, source-object binding, TwoWay, OneWay, OneTime, OneWayToSource, Default; source updates, converters and bounded C# fallback/null/format policies | [Binding](src/RPF.PresentationFramework/Binding.cs), [current contract limits](docs/validation/setbinding-current/README.md), [markup parser](src/RPF.Xaml.Compiler/BindingMarkupParser.cs); supported markup options listed below |
| Collections | Observable item updates, item templates, nested ItemsControl and reusable UserControls | [TaskBoard](samples/TaskBoard); filtering is performed by application collections, not WPF CollectionView filtering |
| Lifetime and layout | Loaded/Unloaded events, multiwindow shutdown policies and ownership, Visibility, content Padding and read-only dependency properties | [OperationsDashboard](samples/OperationsDashboard); native ownership/activation and general tunneling routes remain incomplete |
| Framework initialization | [`ISupportInitialize`, `Initialized`, retained attachment/layout completion and scoped ambient resources](docs/framework-initialization.md) | Partial portable contract; [guarded managed validation](docs/validation/framework-initialization/README.md) records 4,902 passing cases, with separately scoped [allocation observations](docs/framework-initialization-final-allocation.md) and [native clock/CPU raster checks](docs/validation/framework-initialization/final-native-media/README.md). |
| Headers and selection | Header templates/selectors/formatting, directional expansion and named radio groups | [Control catalog](docs/control-compatibility.md); anonymous radio grouping currently uses the visual parent |
| Lists and tabs | `ListBox`/`ListBoxItem` single, multiple and extended selection; `TabControl`/`TabItem` selected-content presentation, four header placements and keyboard/pointer navigation | [Live dashboard catalog](samples/OperationsDashboard) with selection, live item updates, tab content and separator probes; eager containers, no list virtualization/automatic scrolling or tab multirow overflow; [scoped contracts](docs/control-compatibility.md) |
| Input | Routed click/checkbox events, pointer hit testing, key events, committed Unicode text, focus traversal, TextBox selection/insertion/deletion | [Input host](src/RPF.Platform.Rust/WindowInputDispatcher.cs); incomplete clipboard, undo, wrapping, IME and text-layout parity |
| Reactive integration | Effective-property streams, portable routed-event streams, core property storage, dispatcher sequencers | [RPF.Reactive](src/RPF.Reactive), [RPF.Core](src/RPF.Core); preserve UI thread ownership |
| Headless rendering | Render PNG frames from composable frame rectangles without a window | [ReactiveFrame](samples/ReactiveFrame), [rendering notes](docs/rendering-options.md) |
| Existing WPF binaries | Isolated loading, compatible identities/type forwarding, supported BAML hydration and connections | [Compatibility architecture](docs/architecture-and-compatibility.md); fixture coverage, not arbitrary assembly parity |

The XAML compiler also recognizes `Application`, `ResourceDictionary`, `Style`, `Setter` and `DataTemplate`, with specialized handling for trigger/property elements. The larger [WPF control inventory](docs/wpf-control-compatibility.json) records the upstream surface; listed names alone do not mean the portable engine implements them.

The ProgressBar indeterminate feature overlay is built and validated against base commit `f56d8fde0d0da3fabbb4abe34611aa9792bc39f8`. Default horizontal and vertical tracks provide Partial feedback while preserving the real range value. The overlay's managed matrix passes 4,304 selected Presentation and SDK test cases across .NET 8–11; a separately scoped Skia suite passes 149 cases. A locally built .NET 10 SDK package set exercises native input, clean shutdown and three controlled phases, with pixel checks against its renderer. These results establish this implementation's tested Linux scope, not full WPF, theme, automation, or cross-platform parity. See the [ProgressBar guide and validation record](docs/progressbar.md).

Retained item containers follow reference occurrences across Add, Remove, Replace and Move notifications. Source notifications without indexes and nested source changes rebuild a coherent snapshot. Weak source subscriptions allow otherwise unreachable control trees to be collected while their source remains live. Removed generated containers release their item context even when cleanup callbacks throw. A Reset cannot identify which identical occurrence survived; RPF matches those occurrences deterministically in source order.

Dependency-property `AddOwner` shares default metadata without multiplying inherited change callbacks. Explicit owner metadata invokes inherited and added callbacks in order. [Owner metadata regressions](tests/RPF.WindowsBase.Tests/DependencyPropertyMetadataTests.cs) pass on Linux across .NET 8–11.

`DependencyProperty.UnsetValue` has WPF's readonly-field declaration. Property metadata distinguishes unspecified defaults from explicit null, composes inherited callbacks and seals before owner publication. `UIPropertyMetadata` provides its six documented constructors and enforces animation prohibition. [Framework property metadata](docs/framework-property-metadata.md) adds the eleven WPF constructors, subclassable merge/apply hooks and inherited framework flags, preserving explicit false overrides where supported. Coercion-only metadata overrides retain inherited DataContext, and binding admission respects non-bindable and read-only properties. Full navigation, inheritance-barrier and native platform behavior remain partial; the current layout fallback policy is preserved. See also the [metadata prerequisite](docs/validation/metadata-prerequisite/README.md).

`FrameworkElement.Name` now has the public `NameProperty` identifier, validated identifier values, supported DP style/binding behavior and enforced animation prohibition. Explicit registered aliases and generated x:Name field references survive runtime Name changes. The [Name guide](docs/framework-element-name.md) and [scoped validation](docs/validation/framework-element-name/README.md) retain their historical three-signature diagnostics. Subsequent [UIElementCollection.Add](docs/uielementcollection-add.md), [Style setters](docs/style-setters.md) and [SetBinding](docs/validation/setbinding-current/README.md) slices address those signatures with scoped behavior; this is not a full SDK migration claim. A separate [combined admission record](docs/validation/metadata-name-current/README.md) verifies its earlier coherent dependencies, Header/resource/binding integration and unchanged genuine fixtures.

[Generated page names](docs/generated-page-names.md) now register literal `Name` and `x:Name` aliases on the actual page root during initialization. `FindName` resolves named logical content before layout and retains its original key after a Name-property change. The shared sample and dashboard test those lookups and a forward ElementName binding. Resource/template boundaries, remaining runtime namescope gaps and the distinct precompiled-BAML limitation are documented in the guide.

[API inheritance and extensibility](docs/api-extensibility.md) removes 20 classes' erroneous sealing restrictions, including ResourceDictionary, Image, templates, triggers and drawing types. A C# declaration audit checks the built assemblies against pinned WPF references and guards against renewed restrictions. The sample and dashboard use an ordinary classed resource dictionary with live brush updates. The conflicting RPF-only FontFamily equality interface and typed overload are removed; precompiled callers of that additional overload need rebuilding. The guide records the disposal extension and remaining constructor, hierarchy and protected-hook gaps; this does not establish full API parity.

[Resource dictionary value hooks](docs/resource-dictionary-value-hooks.md) support canonical `OnGettingValue` overrides and carry `canCache` through implicit styles and local/template DynamicResource consumers. Callback mutations retain authority over the refresh pass. The shared dashboard theme dictionary and C# example exercise dispatch, updates, threading and lifetime; the guide records the remaining ResourceDictionary and native-verification gaps.

[Merged resource dictionaries](docs/resource-dictionary-collections.md) expose WPF's canonical `Collection<ResourceDictionary>` return type, allowing unchanged WPF binaries to resolve the getter. Lookup and mutation behavior are retained. Rebuild binaries compiled against RPF's earlier `ObservableCollection<ResourceDictionary>` signature; optional concrete-collection casts are explained separately from ordinary WPF migration.

[Resource dictionary collection contracts](docs/resource-dictionary-entry-contracts.md) restore canonical nongeneric keys, values, enumeration, removal and copying, with explicit generic interfaces available for typed operations. Unchanged WPF-reference and actual SDK callers pass, alongside 2,215 composed Linux tests. Construction and warmed lookup allocations are unchanged; typed copying uses the existing storage without an intermediate snapshot. The guide documents snapshot/threading policies, older RPF-specific call migration and one pre-existing indexer reflection nullability gap; full ResourceDictionary parity remains open.

[Binding source transfers](docs/binding-transfer-reentry.md) preserve the newest source value when application conversion raises another notification. Replaced bindings retain authority, source-writing conversion avoids target echoes, and nonsettling conversion is bounded. The canonical nullable-oblivious `IValueConverter` contract also permits unchanged WPF converters to compile with nullable warnings treated as errors.

[XAML type and root-object services](docs/xaml-service-contracts.md) supply the canonical `IXamlTypeResolver` and `IRootObjectProvider` contracts. Unchanged WPF-reference and RPF SDK callers exchange resolver, root, target and URI services through a custom markup extension. That delivery passed 2,272 composed Linux tests with exact public metadata and unchanged existing System.Xaml bodies and fields. Framework-owned runtime XAML service production remains separate work.

[TypeExtension](docs/type-extension.md) now supports the open WPF class, resolver callbacks, successful-type caching, mutable state and runtime construction descriptors. All 2,539 composed Linux tests pass, including 87 focused cases and separate genuine-reference/SDK descriptor callers. Construction measures 32 bytes, warmed value paths allocate zero bytes, and construction descriptors allocate 136 bytes. Runtime converter metadata and custom assembly-load contexts are documented; native Windows/macOS and broader runtime XAML reader integration remain unverified.

[StaticExtension](docs/static-extension.md) adds the open WPF markup extension for static fields, properties and enums, including resolver reentry and runtime construction descriptors. All 69 public behavior comparisons, 25 focused tests and 2,564 composed Linux tests pass. Warm explicitly typed reference/property lookups allocate zero bytes; qualified lookup allocates 88 bytes and descriptors 136 bytes. Existing application source uses the same API; native Windows/macOS validation and broader runtime XAML service production remain separate work.

[NullExtension](docs/null-extension.md) adds the open, fieldless WPF markup extension that returns null without querying its service provider. Exact declarations, eleven managed public behavior comparisons, five focused tests and 2,646 combined Linux regression cases pass. Escaped construction measures 24 bytes and warmed value calls allocate zero bytes. Physical-thread and lifetime controls pass; automatic XAML reader integration and native Windows/macOS validation remain separate work.

[GroupDescription](docs/group-descriptions.md) adds the open abstract WindowsBase foundation for group names, sorting and change notifications, with facade forwarding. All 31 focused tests, 13 complete public behavior comparisons and 2,630 composed Linux tests pass. Warm reads and cached notifications allocate zero bytes in the measured workloads. Collection views and `PropertyGroupDescription` remain separate work.

[ICollectionView](docs/collection-view-interface.md) adds the canonical WindowsBase interface and facade forwarding, allowing application-owned views to implement every property, method, event and inherited enumeration/notification contract using unchanged WPF source. Four focused contract tests and genuine-reference/actual SDK callers pass. The shared Linux regression passes 2,646 cases, including five separately staged NullExtension cases; this is a combined candidate count. Concrete view engines, default views and binding currency integration remain separate work.

The [compiled component connector contract](docs/component-connector-contracts.md) preserves WPF's nullable-oblivious target parameter, allowing unchanged nullable forwarding code to compile with warnings treated as errors. Genuine-reference and SDK callers and the existing BAML loader pass alongside 2,303 composed Linux tests. Executable bodies, storage and existing loader behavior are retained.

[XAML line information services](docs/xaml-line-info.md) provide the canonical `IXamlLineInfo` and `IXamlLineInfoConsumer` interfaces. An unchanged C# example transfers actual XmlReader coordinates and tests unavailable/opt-out controls through genuine-reference and SDK callers. The composed Linux suite passes 2,331 tests; old System.Xaml bodies and fields remain unchanged. Framework reader/writer integration remains open.

[XAML name scopes](docs/name-scopes.md) provide the canonical inheritable `NameScope` and its dictionary interfaces. Explicit scopes drive framework name services and live `ElementName` bindings with weak ownership and owner-thread notification delivery. The dashboard includes an isolated registration-swap lab; automatic loader/template scope creation remains separate work.

[Markup-extension return metadata](docs/markup-extension-return-type.md) provides the canonical `MarkupExtensionReturnTypeAttribute`, including inherited reflection/TypeDescriptor lookup and the legacy warning contracts. Unchanged WPF-compiled and actual RPF SDK callers pass; the current Linux composition passes 2,030 tests. Parser integration and annotations on existing extensions remain separate work.

[Value serializers](docs/guides/value-serializers.md) provide the canonical extensible `ValueSerializer` base and `IValueSerializerContext`, with attribute/context discovery, declared converter adapters and string handling. Two C# examples, unchanged WPF-compiled callers and actual SDK callers pass alongside 2,067 local Linux regression tests. Named serializers, complete factory selection and automatic XAML integration remain separate work; native Windows/macOS behavior is unverified.

[ValueSerializer base conversion contracts](docs/guides/value-serializer-base-contracts.md) now match the observed protected-helper exception types, diagnostic type names and callback behavior. All 23 focused foundation tests and 2,637 composed Linux tests pass, with existing declarations, fields and unrelated method bodies preserved. Context-null overrides, factory selection, activation and caching remain separate compatibility work.

[DateTime serialization](docs/guides/date-time-serialization.md) adds the inheritable `DateTimeValueSerializer`, its four overridable methods and factory discovery. The C# sample preserves full timestamp precision and Kind. All 2,110 composed Linux tests pass, including bounded thread and lifetime checks; genuine WPF-reference and actual SDK callers also pass in UTC and New York. Warm discovery and capability checks allocate 0 B in measured cases. Parsing follows the documented public BCL policy, including offset normalization and daylight-saving limits; native WPF lexical behavior and other named serializers remain unverified or incomplete.

[Constructor argument metadata](docs/constructor-arguments.md) supplies WPF's sealed `ConstructorArgumentAttribute`, exact property-usage restrictions and nullable-oblivious constructor/getter. Reflection and TypeDescriptor consumers work with unchanged WPF-reference and actual SDK callers. All 2,116 composed Linux tests pass; warmed construction measures 24 B and the getter 0 B. Constructor-based XAML serialization remains separate work.

[Initialization usability metadata](docs/usable-during-initialization.md) adds the canonical sealed `UsableDuringInitializationAttribute`, inherited class usage and readonly boolean capability. Genuine/SDK callers, compiler usage negatives, bounded thread/lifetime tests and 2,223 composed Linux cases pass. The attribute is a prerequisite; ResourceDictionary attachment and initialization/schema integration remain separate work.

[Dependency-property invalidation](docs/dependency-property-invalidation.md) adds canonical nonvirtual `InvalidateProperty(dp)`, preserving accepted raw values, binding/resource ownership, current values, animation and guarded callback publication. Read-only properties can request effective refresh without gaining write authorization. All 2,146 current Linux tests pass, including thread, lifetime and reentry cases. The method reuses the existing refresh path and allocates 48 B per warmed call in measured cases; ordinary construction/read costs remain 120/0 B. Native Windows/macOS behavior comparison remains pending.

[Relative binding sources](docs/relative-source.md) provide the canonical extensible markup API, constructors and enum values, with live Self, TemplatedParent, FindAncestor and PreviousData bindings. Generated XAML and the dashboard exercise resizing, reparenting and item moves. The composed Linux regression suite passes 2,192 tests, including real Skia output, thread, reentry and lifetime checks; unchanged WPF-reference and actual SDK callers pass. The guide records allocation costs, the rebuild requirement for earlier RPF enum values and portable policies awaiting native Windows/macOS comparison.

[Layout entrypoints](docs/guides/layout-entrypoints.md) restore WPF's nonvirtual `Measure` and `Arrange` methods and verify dispatcher access before framework resource preparation. Rejected foreign-thread calls leave resource subscriptions untouched. Ordinary FrameworkElement protected overrides, resource caching, initialization and exception recovery retain their behavior. The composed Linux suite passes 2,205 tests; unchanged WPF-reference and actual SDK callers pass. Control-derived protected dispatch and remaining Core API differences are tracked separately in the guide.

[Template parent compatibility](docs/templated-parent.md) restores the canonical read-only `DependencyObject` return contract on FrameworkElement while retaining actual template ownership and live bindings. Unchanged WPF binaries and strict SDK callers pass with 2,217 composed Linux tests. Paired lifecycle, thread and lifetime checks retain one owner slot and unchanged measured construction/template allocations; warmed getter reads allocate zero bytes. FrameworkContentElement and the broader template hierarchy remain separate work.

[Nullable WPF extension contracts](docs/nullable-wpf-contracts.md) allow existing factories, markup extensions, metadata overrides, visual overrides and service implementations to retain their source with nullable warnings treated as errors. Selected canonical declarations preserve WPF's nullable-oblivious metadata while runtime checks and implementation analysis remain active.

[Ambient-service calls](docs/iquery-ambient-contract.md) preserve WPF's nullable-oblivious `IQueryAmbient` parameter, so existing nullable forwarding code compiles unchanged with warnings treated as errors. Method bodies, fields and resource-query behavior are unchanged; the composed Linux regression suite passes 2,099 tests. Broader ambient XAML services remain separate work.

[DispatcherObject contracts](docs/dispatcher-object-contracts.md) preserve its abstract base, protected constructor and nonvirtual access methods, and align the Dispatcher getter's nullable and editor metadata with WPF. Ordinary derived WPF source and reference-compiled callers remain unchanged; construction, threading and instance storage are preserved.

[Dependency-object call contracts](docs/dependency-object-call-contracts.md) preserve WPF's `dp:`, `key:` and `value:` named arguments through the existing framework specializations. Ordinary WPF source compiles unchanged; earlier RPF-specific `dependencyProperty:` calls should use the canonical `dp:` name when rebuilt.

[Dependency-property call annotations](docs/dependency-object-nullable-calls.md) also preserve WPF's nullable-oblivious declarations for value reads, local reads, writes, clears, current values and coercion. Ordinary `(int)GetValue(...)` wrappers and nullable identifier forwarding compile unchanged with warnings treated as errors across the selected base and derived types. Runtime checks and property behavior remain unchanged.

[Dependency-object property-call extensibility](docs/dependency-object-call-extensibility.md) matches WPF's nonvirtual `GetValue`, `SetValue`, `ClearValue` and `SetCurrentValue` entry points, while retaining framework behavior through protected RPF `*Core` hooks. Valid WPF source needs no changes; earlier RPF-only public overrides must migrate to these hooks and rebuild. All six public property/key overloads match across eight tested type families. The composed Linux gate passes 2,030 tests; measured construction, cached reads and write allocations remain unchanged.

[Dependency-property notification overrides](docs/dependency-object-notification-parameter.md) accept WPF's canonical `OnPropertyChanged(e: ...)` calls across the base classes and existing framework specializations. The correction preserves compiled method bodies, fields, nullable contracts and virtual slots. Unchanged WPF callers compile through the actual RPF SDK, and the composed Linux gate passes 2,045 cases; previous RPF-specific `args:` calls should use `e:` when rebuilt.

[Dependency-object type descriptors](docs/dependency-object-types.md) provide canonical runtime type identity, hierarchy queries and metadata overloads. Weak type caching avoids retaining unregistered collectible types, and ordinary dependency objects gain no instance fields.

[Dependency-property serialization queries](docs/dependency-property-serialization.md) expose WPF's protected overridable hook. It recognizes real local values and current local expressions, including unresolved bindings and dynamic resources, without evaluating them or allocating on warmed queries.

[Dependency-object sealed state](docs/dependency-object-sealing.md) exposes the canonical read-only status. Freezable instances report completed freeze publication; mutable clones remain unsealed, and status queries add no instance fields or warmed allocations.

[Custom Freezable call annotations](docs/freezable-nullable-calls.md) preserve WPF's clone, clone-core, child-context and Changed subscription declarations. Nullable-enabled derived Freezables can forward clone inputs to base hooks unchanged. The abstract class, protected constructor, virtual extension hooks, cloning/freezing behavior and storage remain intact; real parent/child clone and freeze graphs are checked through genuine WPF and RPF SDK callers.

[Dependency-object identity](docs/dependency-object-equality.md) matches WPF's sealed `Equals` and `GetHashCode` overrides while keeping `DependencyObject` itself unsealed with its public constructor. Identity and hash queries work without adding owner-thread access restrictions or instance storage. RPF-only subclasses that previously overrode these methods should move value comparison into a separate comparer or payload type; valid WPF subclasses need no changes.

[Source-preserving current values](docs/dependency-current-values.md) let `SetCurrentValue` change the effective value while retaining styles, installed bindings, inherited values and raw local assignments. Accepted source replacements, callback failures, cloning, freezing and reentrant requests have dedicated coverage. The [original integration record](docs/validation/dependency-current-values-root/README.md) reports 1,911 passing local Linux tests. Ordinary construction remains 120 B and warmed reads allocate 0 B; the 56 B modifier request plus the later 48 B publication guard totals 104 B for the measured current-value operation. Binding admission, further optimization and native comparisons remain pending.

[Dependency-property publication](docs/dependency-property-publication-authority.md) preserves newer accepted values across reentrant coercion, comparison and change callbacks while retaining valid higher-priority binding transfers. Its original composition passes 1,997 local Linux tests. Transient correctness tracking adds 48 B per refresh attempt; construction remains 120 B and warmed reads allocate 0 B. The [animation integration](docs/animation-publication-authority.md) extends that protection to accepted clock changes, handoffs and callback-driven clock-list mutations, with 2,099 current Linux tests and retained-opacity pixel checks. Public contracts, instance fields and measured allocation costs are preserved. Child-subproperty producers, binding admission and native comparisons remain pending.

[Dependency-property identity and type checks](docs/dependency-property-identities.md) provide canonical `GlobalIndex`, `IsValidType`, hash and string overrides. Concurrent registration preserves unique identities without retaining dead properties. WPF value-validation callbacks also compile unchanged with strict nullable checks.

[Dependency-property/key call annotations](docs/dependency-property-nullable-calls.md) let nullable-enabled WPF source forward registration, owner, metadata and authorization arguments unchanged and retrieve registered validators with strict warnings enabled. Runtime validation and key authorization retain their behavior. Both classes remain sealed, matching WPF; signatures, storage and execution bodies are preserved.

[Dependency-property callbacks](docs/property-callback-contracts.md) preserve WPF's canonical parameter names and nullable contracts for coercion and change notification. Existing method groups, ordinary unboxing and named `d:`/`e:` calls compile through the RPF SDK with nullable warnings treated as errors; runtime property-system behavior is unchanged.

[Property metadata call annotations](docs/property-metadata-nullable-calls.md) preserve WPF's nullable-oblivious constructors, default/callback properties and protected `Merge` boundary on `PropertyMetadata` and `UIPropertyMetadata`. Unchanged WPF callers and derived metadata compile with strict nullable checks. Execution, CLR signatures, override slots and field layout remain unchanged; broader metadata/property-system compatibility remains tracked separately.

[Dependency-property change arguments](docs/property-change-args-contracts.md) retain WPF's nullable declarations for the constructor, property identity, old/new values and object equality input. Ordinary `(int)change.OldValue` and `(int)change.NewValue` calls compile unchanged with strict nullable settings; storage and execution behavior remain unchanged.

Portable `DependencyObject.GetLocalValueEnumerator()` captures assigned local property/value identities without evaluating effective layers. Snapshots preserve explicit null and read-only assignments, remain independent of later owner mutations, and permit traversal after capture without accessing the owner. Captured payload references remain alive with the snapshot. The isolated Linux overlay passes WindowsBase 106/106 on .NET 8–11, plus Presentation 955/955 and Core 27/27 on .NET 10. See the [enumeration contract and scoped validation](docs/local-value-enumeration.md) for thread access, equality, API extensions, and binding limitations.

[Lazy dependency-property storage](docs/dependency-property-storage.md) defers unused owned containers while preserving precedence, reentry, observer and frozen-value contracts. The guarded historical Linux .NET 10 comparison measured DependencyObject construction at 856 → 120 managed bytes and retained ProgressBar construction at 2528.00128 → 1792.00128 bytes/control. Core and WindowsBase tests pass across .NET 8–11, with full Presentation regression on .NET 10; the [raw validation record](docs/validation/dependency-property-storage/README.md) scopes the allocation observations and remaining default-cache allocations.

[Style sealing allocation checks](docs/style-seal-allocations.md) measured first sealing of a one-setter style at 824 → 328 managed bytes and first Border application at 4912.408 → 4416.408 bytes on Linux .NET 10.0.12. Constructors and warm reads were unchanged; larger graphs still allocate. The guarded comparison retains both actual process pairs,1,157 passing Presentation tests and the unchanged genuine fixture, with no timing or WPF performance-parity claim.

[Style application graph guards](docs/style-application-identity.md) now use reference identity for explicit/implicit element styles and framework-content styles. Distinct derived styles that compare equal retain actual `BasedOn` values; their equality/hash overrides no longer create false cycles. Seven new cases and all 1,250 Presentation tests pass, with the identical five-case observer changing from five failures to five successes. Ordinary construction, first application, first seal and warm-read allocations match in both bounded comparison pairs; no CPU or native-WPF timing claim follows.

[Dispatcher operations](docs/dispatcher-operations.md) support canonical generic results, shared typed/base completion tasks, owner-thread and nested waits, and token-preserving cancellation cleanup. Status values match WPF; rebuild earlier RPF binaries that embedded the swapped Completed/Executing constants. A measured allocation optimization avoids the cancellation gate for tokens that cannot cancel: cached Action operations use 168 bytes and generic integer operations use 200 bytes, saving 40 bytes each while preserving the public API. The guide links the Linux regression evidence and remaining APIs; these measurements do not establish native WPF performance parity.

Completed dispatcher operations replace execution callbacks with their result; canceled operations clear callback storage. Returned results and exceptions may intentionally retain callback targets. Aborted inactive queue entries are drained without executing them; live inactive work remains pending. [Callback lifetime and cancellation-race regressions](tests/RPF.WindowsBase.Tests/DispatcherOperationLifetimeTests.cs) pass on Linux across .NET 8–11.

[Dispatcher result snapshots](docs/dispatcher-operation-result.md) expose the canonical nonvirtual `DispatcherOperation.Result` getter. Base reads return a completed payload without pumping or waiting; typed results retain their existing wait and error behavior. Legacy delegate invocation preserves its actual result. The implementation reuses the callback slot, keeping the measured 168 B Action and 200 B typed queue/pump costs; result ownership and RPF timer-clock admission differences are documented.

[Current-changing event contracts](docs/current-changing-primitives.md) provide the canonical open `CurrentChangingEventArgs` and typed delegate, including WindowsBase forwarding, cancellation, multicast exception identity and synchronized thread handoff. Unchanged WPF-reference and SDK callers pass with 2,303 composed Linux tests. Local construction measures 24 bytes and warmed state/delegate operations allocate zero. Collection views and native Windows/macOS verification remain pending; the noncancelable false-setter policy is documented explicitly.

[`DispatcherOperation.Priority`](docs/dispatcher-operation-priority.md) supports the canonical setter, including inherited generic operations and synchronized foreign-thread changes. Reprioritization preserves queue identity, FIFO sequence, delayed deadlines, tasks and cancellation. Its Linux composition passed 2,272 tests; separate .NET 8–11 WindowsBase suites pass 401/399/399/399 cases. Existing operation field counts are retained, warmed setter samples allocate zero bytes, and cold-call and cancellation timing tradeoffs are recorded. Native WPF edge comparisons and inherited custom-clock callout behavior remain separate work.

[Dispatcher operation events](docs/dispatcher-operation-events.md) provide canonical `Completed` and `Aborted` subscriptions on typed and untyped operations. Tasks settle before handler delivery, and shutdown attempts every queued cancellation outside internal locks. Subscriptions use a lazy 104 B carrier; unsubscribed operations retain the measured 168 B Action and 200 B typed costs. Race, threading, lifetime and timer-reentry checks pass locally; native event-edge policies remain pending comparison.

[Dispatcher priority validation](docs/dispatcher-priority-validation.md) adds WPF's static `ValidatePriority(priority, parameterName)` API, including its exception type and diagnostic parameter name. Valid calls allocate zero warmed bytes and create no dispatcher. The composed Linux gate passes 2,004 tests; existing posting and timer policies remain unchanged.

[Dispatcher operation callbacks](docs/dispatcher-operation-callback.md) provide the canonical `DispatcherOperationCallback` delegate and WindowsBase forwarding identity. Unchanged WPF-compiled and RPF SDK callers cover direct, multicast and queued calls, cancellation, exceptions and managed lifetime. Cached calls allocate zero warmed bytes; the current Linux composition passes 2,024 tests. Generated delegate asynchronous methods follow the tested CLR's policy; use `Dispatcher.BeginInvoke` for queued execution.

[Visual ancestry queries](docs/visual-ancestry.md) add `IsAncestorOf`, `IsDescendantOf` and `FindCommonVisualAncestor` over the actual physical tree, including the existing viewport bridge. Queries retain no nodes or cached state and allocate zero warmed bytes in nine measured cases. The current Linux composition passes 2,015 tests; self and error-order policies await native WPF comparison.

Portable `DispatcherTimer` provides its dispatcher/priority/interval constructors, `Dispatcher`, `Tag`, `IsEnabled`, `Start()` and `Stop()`. Its default priority is Background and its default interval is zero. Reused callbacks and one pending tick prevent a delayed dispatcher from accumulating a repeat backlog; interval changes cancel stale queued work. [Timer contract regressions](tests/RPF.WindowsBase.Tests/DispatcherTimerTests.cs) validate deadlines, cancellation, owner-thread mutations and collection on Linux across .NET 8–11.

Comparer-aware collections use the current C# language syntax required by the repository SDK. Ordinal string lookup, case-insensitive font lookup and reference-based tab identity keep their existing comparers. This is a build compatibility change, without a new control contract.

macOS rich-text clipboard transfer reads the original RTF pasteboard bytes, preserving document formatting, Unicode, links and images. The independent-process clipboard fixture checks exact rich-document transfer. Rich-text rendering tests size their scrolling viewport from measured line geometry so installed fonts cannot turn the scroll check into a no-op.

Keyboard focus follows nested focus requests from callbacks and clears ineligible focus after hiding, disabling or detaching a visual subtree. Cleanup preserves the first callback failure; callbacks that restore eligibility can keep their newer focus. [Focus regressions](tests/RPF.Presentation.Tests/KeyboardReentrancyTests.cs) pass on Linux across .NET 8–11. `UIElement` supplies pointer cancellation, entry and exit hooks and implements the keyboard/routed-event subset of [IInputElement](src/RPF.PresentationCore/IInputElement.cs); its full mouse, stylus and capture contracts remain pending.

Detaching a visual uses a value token backed by a reusable thread-owned scope stack. Warmed plain visual detach operations allocate no managed bytes on the current thread; initial capacity growth still allocates. [Scope regressions](tests/RPF.Presentation.Tests/DetachedFocusScopeAllocationTests.cs) check allocation, collection, copied tokens, nested disposal and cross-thread isolation on Linux across .NET 8–11.

Portable `Thumb` supplies typed routed drag events, read-only `IsDragging`, cancellation and background rendering when no template is supplied. Drag cleanup completes once and preserves the first callback failure, including failures while publishing drag state. [Drag regressions](tests/RPF.Presentation.Tests/ThumbTests.cs) and [ancestor lifetime checks](tests/RPF.Presentation.Tests/InteractionFocusLifetimeTests.cs) cover gesture recovery, focus, reentrancy and owner-thread access on Linux across .NET 8–11. Full mouse-capture and automation compatibility remain pending.

Portable `GridSplitter` resizes adjacent rows or columns with pixel, Auto and star sizing, respects both tracks' limits, and supports keyboard increments and deferred preview. Canceling a resize restores the original sizing. [Splitter regressions](tests/RPF.Presentation.Tests/GridSplitterTests.cs) cover constrained geometry, callback failures, definition changes and owner-thread access on Linux across .NET 8–11. Preview uses the splitter's rendering surface; adorner and right-to-left layout compatibility remain pending.

Portable `ButtonBase` supports release, press and hover activation with read-only pressed state. `RepeatButton` reuses one dispatcher timer and stops repeating after release, cancellation, unload or loss of eligibility. [Button and repeat regressions](tests/RPF.Presentation.Tests/RepeatButtonTests.cs) pass on Linux across .NET 8–11. Portable defaults are a 250 ms initial delay and a 33 ms interval; OS keyboard repeat settings and full capture compatibility remain pending.

Buttons implement `ICommandSource` for ordinary `ICommand` execution, parameters and `CanExecute` eligibility. Weak event ownership and coalesced dispatcher refreshes handle commands that notify from another thread. [Command regressions](tests/RPF.Presentation.Tests/ICommandButtonTests.cs) check reentrancy, replacement, binding preservation, collection and failure cleanup on Linux across .NET 8–11. Routed commands and command-target routing remain pending.

The native host delegates pointer activation to controls, so a button raises its click once. Pointer targeting also accepts nonfocusable buttons and thumbs; deactivation cancels the gesture. [Host dispatch regressions](tests/RPF.Platform.Rust.Tests/NativeHostButtonDispatchTests.cs) exercise the actual managed native-packet entry point with deterministic repeat timing.

Portable `PasswordBox` stores text in a wiped mutable buffer, draws masked glyphs and returns independent read-only `SecureString` snapshots. `Password` is a CLR property, with no dependency-property binding. [Password regressions](tests/RPF.Presentation.Tests/PasswordBoxTests.cs) cover grapheme editing, selection, limits, callbacks, secure snapshot ownership and thread access on Linux across .NET 8–11. Storage is bounded to 65,536 UTF-16 units; full IME, drag-and-drop, undo and automation compatibility remain pending.

Portable Media3D now provides double-precision `Point3D`, `Point4D`, `Vector3D`, `Size3D`, `Rect3D`, `Quaternion` and `Matrix3D`, with their type converters. The independent row-vector implementation covers centered transforms, quaternion interpolation and matrix inversion. The earlier math validation passed 755 presentation tests per runtime on Linux .NET 8–11, including eleven analytical math scenarios. See [Media3D mathematics](docs/media3d-mathematics.md) for conventions and limits; Windows behavior comparisons and value serializers remain separate work; the scoped [viewport controls](docs/viewport-controls.md) and [SDK integration](docs/desktop-media-viewport-sdk.md) record current rendering coverage.

Portable Media3D adds transforms/rotations, cameras, meshes, models, materials, lights and seven typed collections on real Freezable/Animatable foundations. Shared resources propagate changes and bounds invalidation; per-owner collection defaults promote on first edit. Graph copies preserve sharing, and frozen resources support immutable worker reads. Earlier Media3D foundation validation passed 794 presentation scenarios per runtime on Linux .NET 8–11, before viewport integration. See [Media3D scenes](docs/media3d-scenes.md) and the scoped [Viewport3D controls](docs/viewport-controls.md) for current ownership/picking and optional software-Vulkan rendering; complete routed 3D input, hardware/platform validation and Windows behavior comparisons remain separate work.

The [portable media foundation](docs/media-lifecycle.md) adds `Duration`, provider/session contracts and bounded, generation-checked frame delivery. Earlier foundation validation passed eighteen media tests per runtime on .NET 8–11, covering replay, cancellation, retained leases and asynchronous disposal. [Dispatcher shutdown events](docs/dispatcher-shutdown.md) allow owners to release resources after new work is rejected. Current [portable player controls](docs/media-controls.md) and [SDK provider integration](docs/desktop-media-viewport-sdk.md) have separate scoped validation.

Portable [Window/Application lifecycle](docs/window-application-lifecycle.md) preserves normal Close cancellation and completes accepted close and mandatory application/owner-dispatcher cleanup despite callback failures, preserving the first original exception. Both Run overloads reject foreign-thread use before touching caller state. Dispatcher retirement covers pre-activation hosts and pending unloads, including actual media-session retirement, without independently retaining a Window tree. The earlier lifecycle matrix passed 841 presentation, 41 media, 148 Skia and 20 adapter tests per runtime on Linux .NET 8–11, plus 226 SDK tests on .NET 10/11, with zero warnings/errors/skips. [The final validation record](docs/validation/window-shutdown/combined-final/README.md) keeps earlier phases separate; these results do not establish native-window, platform or WPF behavior parity.

Portable [parent-change lifetime](docs/framework-parent-change-lifetime.md) also reconciles a detached loaded subtree after an inherited-property, resource or DataContextChanged callback fails, preserving the original exception and deferred Unloaded delivery. Reentrant changes use the current parent, and foreign-thread hook calls reject before lifetime bookkeeping. [The scoped validation record](docs/validation/framework-parent-change-lifetime/README.md) distinguishes the reproduced failures, repaired results, final Presentation matrix and separately scoped native/allocation checks.

Portable [desktop media controls](docs/media-controls.md) are **Partial**: MediaElement/MediaPlayer support provider-backed independent transport, source lifetimes and retained DrawVideo; MediaTimeline/MediaClock supply real independent leaf timing. [Forward MediaClock binding](docs/media-clock-binding.md) now controls an explicitly registered provider through genuine logical clock timing; physical audio-slip synchronization and synchronized clock trees remain pending. The earlier lifecycle/media-session matrix passed 41 media tests on each of .NET 8–11; the earlier media-control review separately passed 137 Skia tests per runtime. The earlier combined SDK/compiler project passed 226 tests on each of its configured .NET 10/11 targets, all with zero skips. The earlier [validation record](docs/validation/media-controls.json) separates the media-specific error-path checks from the earlier 794-test presentation run per runtime during shared-foundation integration, before the two control-specific error-path fixes. Current [SDK integration](docs/desktop-media-viewport-sdk.md) validates automatic provider registration and selected Linux generated-application playback; native RID payload publication, physical device audio, Windows/macOS execution and WPF parity remain separate limits. The guide includes explicit movie-copy metadata, logical-page relative URI behavior and typed failure handling.

A scoped [media declaration audit](docs/validation/media-declarations/README.md) compares actual RPF .NET 10 output with Microsoft WindowsDesktop .NET 10.0.12 reference metadata, including parameter names, signatures, ancestry and interfaces. It exposed and verified two MediaTimeline protected parameter-name corrections through real named-argument compilation. That recorded snapshot identified a missing automation-peer override and four inherited interfaces. The subsequently published [framework initialization](docs/framework-initialization.md) supplies ISupportInitialize, IFrameworkInputElement and scoped IQueryAmbient through FrameworkElement. Automation-peer and shared IAnimatable work remain open; these partial contracts do not establish full WPF behavior. The [independent metadata tool](tools/MediaDeclarationAudit) preserves exact evidence without executing WPF or claiming behavior parity.

A separate [Viewport3D declaration audit](docs/validation/viewport-declarations/README.md) records actual initial and final reference comparisons. The final audit verifies genuine ChildrenProperty and IAddChild declarations. That snapshot still lacked OnCreateAutomationPeer and four inherited framework interfaces. Subsequent framework initialization supplies three of those interfaces; OnCreateAutomationPeer and shared IAnimatable work remain open. The [fixed-target tool](tools/ViewportDeclarationAudit) preserves signatures, parameter names, ancestry and interfaces. Only the actual Viewport3D inventory row changes, taking totals to 48 partial, 137 missing and none complete while preserving MediaElement evidence. Child integration passes 813 presentation tests on each of .NET 8–11 and 226 SDK tests on each of .NET 10/11, with zero warnings/errors/skips; the [receipt](docs/validation/viewport-declarations/validation.json) records the final child phase and final post-child Skia/adapter refresh, preserving older phases separately. No behavior parity follows from declaration matches.

Both declaration tools provide BCL-only C# `--capture` through `dotnet run`, with no Python runtime required. [Actual Linux .NET 10 validation](docs/validation/declaration-input-capture) passed both scoped captures and guarded audits, input-hash and baseline-review checks, three overwrite refusals and runtime-reference rejection per scope; both tools and the proof harness compiled with zero warnings/errors. Historical manifests and helper bytes remain intact; these checks do not establish WPF behavior parity.

Portable [Viewport3D controls](docs/viewport-controls.md) are **Partial**: actual 3D visual ownership, genuine read-only ChildrenProperty/IAddChild child attachment, managed ray/camera picking, scoped XAML scenes and an explicitly registered optional Rust provider are implemented. Final child integration passes 813 presentation tests on each of .NET 8–11 and 226 SDK tests on each of .NET 10/11, with zero warnings/errors/skips. Final post-child refresh passes 148 Skia and 20 adapter tests on each of .NET 8–11; strict platform host builds pass on all four runtimes. The [final runtime receipt](docs/validation/viewport-runtime/README.md) records strict Skia/adapter/platform results and the latest Linux .NET 10 native correctness probe, which checks depth/camera pixels, unchanged 216-byte mesh upload, retained image lifetime and actor retirement on software Vulkan; these are correctness counters, not a viewport performance result. Automatic SDK provider/RID packaging, hardware/Windows/macOS execution, full brushes/transparency, arbitrary material groups, routed 3D input and complete WPF compatibility remain pending.

The explicitly registered [desktop viewport probe](tools/ViewportDesktopProbe/README.md) now has a [stable final Linux .NET 10 execution](docs/validation/viewport-desktop/README.md) on Xvfb/software Vulkan, with two actual X11 window captures and two same-tree Skia PNGs. The unchanged probe checks depth/camera pixels, nearest-model CPU picking, real Window.Close, held-image survival after disposal and zero remaining native client threads. Its two-quad fixture preserves unchanged 304-byte mesh upload, separate from the earlier 216-byte triangle fixture. The frozen BCL C# capture fixture records immutable source/binary inputs and keeps both preliminary run1 and the rejected source-drift attempt separate. No FPS, hardware, physical-input or WPF parity result is claimed.

Portable [forward MediaClock binding](docs/media-clock-binding.md) connects MediaPlayer/MediaElement to provider-backed source, rate, transport and discontinuity/repeat seeks while retaining independently acknowledged Position. The [final Linux validation](docs/validation/media-clock-binding/README.md) records 841 presentation, 62 media, 148 Skia and 20 viewport tests per runtime across .NET 8–11, plus 226 SDK tests on .NET 10/11: 4,736 passes with zero warnings/errors/skips and unchanged source/runtime guards. The [native C# probe](tools/MediaClockNativeProbe/README.md) observes real video, repeat/seek and actor/decoder retirement; the [raster C# probe](tools/MediaClockRasterProbe/README.md) preserves six actual headless CPU Skia images. Logical clock time is separate from audible/device time; GetCanSlip remains false. Earlier native binary attribution, missing automation/interfaces, physical audio slip, Windows/macOS/hardware/mobile execution, native RID payload publication and full WPF/benchmark parity remain separate limits. Current automatic provider references and registration have scoped [SDK validation](docs/desktop-media-viewport-sdk.md).

The optional [Rust media adapter](docs/native-media.md#optional-manual-managed-provider) is available for explicit registration with `MediaServices.Provider`. One fair native owner bounds session and command work; lifecycle backpressure does not block transport or requested diagnostics. Six managed adapter tests and two actual FFmpeg video/replay fixtures pass per runtime on Linux across .NET 8–11. Native packet reads have compiled IL evidence. Current [SDK integration](docs/desktop-media-viewport-sdk.md) supplies automatic provider registration; native RID payload publication, physical device audio and Windows/macOS execution remain pending.

The independently authored [native media engine](docs/native-media.md) now has Linux correctness evidence for real FFmpeg local-file video, transport, seek/replay, color/alpha, bounded leases and teardown. Strict Clippy, six Rust unit tests and the production native harness passed after a deterministic replay-epoch regression repair. Device audio was unavailable locally; Windows/macOS execution, native RID payload publication and physical audio-slip synchronization remain pending. Automatic provider registration is covered separately by the current [SDK integration](docs/desktop-media-viewport-sdk.md). Earlier twelve-scenario decode measurements are historical and do not establish current rendering performance or WPF parity. FFmpeg and other native dependencies retain their own licenses.

The separate [current ffmpeg-sys-next 7.1.3 validation record](docs/validation/native-media-current/README.md) preserves a new Linux production library SHA9944b4d6, real native correctness, 32 MiB UHD rejection/default progress, acknowledged MediaClock/frame-lifetime checks and all six CPU Skia raster phases. Default and instrumentation Rust branches each pass six real unit tests; the repaired BCL executor records nine warm commands with actual argument/environment/UTC/exit receipts. Rust 1.99 was exercised, not the declared minimum 1.85. Earlier SHAef1d3f80/ffmpeg-sys-next 7.1.0 evidence remains historical; no device audio, Windows/macOS, hardware, MSRV or performance comparison follows.

The [native video-budget acceptance check](docs/native-media.md#custom-video-budget-progress-check) rejects custom limits that cannot hold the published RGBA frame and its decoded replacement. A real UHD probe reproduced accepted Playing without replacements under a 32 MiB custom budget after every client lease was released; the revised engine rejects it asynchronously before publishing pixels. Strict Clippy, six Rust unit tests with the required real-video fixture, the production native harness and the unchanged 100,000,000-byte default progress check passed on Linux. The minimum permits native progress without retained old client frames; additional distinct client-held allocations can still apply bounded backpressure.

The [native media traversal probe](benchmarks/NativeMedia.Traversal) preserves 18 fresh-process measurements across FFV1/H.264, 720p/1080p/4K and one/two/four configured decoder threads. These rows use the replay-epoch production source at `4d89a08416772560ccb0f3b5945d32236eb12c90`, before the minimum-budget correction. On this Linux host with a quota equivalent to four CPUs, 4K FFV1 acquired 41 distinct frames with 49 native drops at 116.1 MiB sampled peak RSS using one thread, compared with 90 frames and zero drops at 217.9 MiB using four. Each configuration has one repeat, so the current decoder policy remains unchanged. Sampled native frame acquisition and clock bounds do not establish display FPS, device audio performance or WPF parity. Raw results, source/fixture hashes and reproducible commands are included.

The [C# native-media CLI](tools/NativeMediaProbe/README.md) replaces the four executable Python probes and supplies pure-C# fixture generation plus standard `dotnet run --project` commands. Its [actual Linux .NET 10 receipt](docs/validation/native-media-csharp/README.md) records strict compilation, production correctness, old/new budget regression, native-visible startup-hook repair with 17 real late previews/CRCs, six perf scenarios and eighteen fresh-process traversal cases. These are functional coverage and one-repeat descriptive observations with CLR/sampler overhead; historical Python measurements retain their original attribution, and no FPS, ranking or WPF performance claim follows. Exact prior helpers survive only as non-executable historical text evidence.

The independently authored [native Viewport3D engine](docs/native-viewport.md) is **Partial** and has Linux correctness evidence for real offscreen Vulkan depth, lighting, opaque textures and bounded resource/frame lifetimes. Its wgpu 30.0.1/pollster 1.0.1 compatibility repair passed locked Cargo check, strict all-target Clippy, formatting, six CPU tests and eleven separately executed GPU-dependent tests on Mesa Lavapipe software rendering. The ordinary run's eleven ignored cases are not rendering evidence. The [compatibility receipt](docs/validation/native-viewport-dependencies/README.md) preserves exact source, lock and raw logs; Rust 1.90 is declared but only Rust 1.99.0 was exercised, and no new Release binary or performance result is claimed. Earlier native binaries, [provider benchmark records](benchmarks/ViewportPerformanceProbe) and the [manual managed-provider correctness check](docs/viewport-controls.md) keep their original source attribution. Hardware and Windows/macOS execution and native RID payload publication remain pending. Automatic provider registration is covered separately by the current [SDK integration](docs/desktop-media-viewport-sdk.md). The owned shader/engine are MIT-licensed; dependency and platform-driver licenses remain separate. These viewport checks do not validate the separate FFmpeg binding update or establish WPF pixel parity.

The [optional viewport provider benchmark](benchmarks/ViewportPerformanceProbe) provides bounded real-provider workloads with explicit binary inputs and CPU, allocation, memory and lifetime observations. Its seven Linux .NET 10 software-Vulkan smoke runs passed under concurrent build load; the frozen records establish correctness only, with no performance baseline or WPF parity claim.

The viewport benchmark now provides a C# `--compare` command with explicit binary inputs, bounded child-process capture and guarded raw/median output. Its [Linux .NET 10 validation receipt](benchmarks/ViewportPerformanceProbe/results/linux-net10-2026-10-14-csharp-comparison/README.md) records strict compilation, a 42-process identical-input control, a separate 42-process candidate comparison and all 16 negative checks. Earlier functional records and the archived comparison-helper source preserve their original attribution; these checks do not establish WPF speed, hardware performance or displayed-image FPS.

The [cached viewport-session allocation result](docs/validation/viewport-cached-session/README.md) measures 96 → 32 owner managed bytes per warmed frame acquisition, saving 64 bytes in each of three 4096-call repeats on Linux .NET 10. Only the adapter DLL differed between bundles; all 20 adapter tests passed per runtime across .NET 8–11. The independent lease wrapper still allocates 32 bytes, and these allocation results do not establish throughput or WPF performance parity.

The optional viewport adapter now completes a compatible submitted snapshot while coalescing newer camera/scene requests, preserving forward progress and original native failure identity. The [historical controlled pairs](docs/validation/viewport-forward-progress/README.md), [cleanup-annotation repair](docs/validation/viewport-cleanup-annotation/README.md) and [current-parent admission](docs/validation/viewport-current-cb8a52c/README.md) distinguish the unchanged-before/fixed-after evidence from the fresh 36-case managed adapter suite. Target/lifetime fences and independently held image leases remain covered. Native dashboard harness behavior, frame-slot capacity, GPU/OS timing, performance and packaged SDK execution require their own evidence; no full platform or WPF parity claim follows.

Portable `Popup` provides target-relative, mouse, work-area-constrained and custom placement through an owned independent window. [Popup regressions](tests/RPF.Presentation.Tests/PopupTests.cs) cover lifecycle, replacement, rollback, dismissal, focus restoration and placement on Linux across .NET 8–11. The host must implement `IPopupWindowHost`; native integration is a separate feature. Standalone ownerless popups, transformed placement, animation, transparency and automation parity remain pending.

Portable [desktop menus](docs/desktop-menus.md) are **Partial**: `MenuBase`, `Menu` and `MenuItem` provide retained command/checkable items, nested owned popup submenus, keyboard/pointer selection and exception-safe dismissal. The [shared-source fixture](samples/DesktopMenuSample/README.md) includes header templates, an implicit style and application-managed mutually exclusive choices. The [scoped validation](docs/validation/desktop-menus/README.md) separates managed/native-packet tests, generated-source execution and Microsoft WPF cross-compilation. `ContextMenu`, global Alt/F10/access keys, full API coverage, routed-command targets, complete logical popup event/resource inheritance and physical Windows/macOS/Linux input remain pending; no full parity or performance claim follows.

The default horizontal `Separator` has zero intrinsic length and stretches its line across the arranged row. It therefore preserves content-sized menu popups under finite work-area constraints; explicit widths and templates retain their layout behavior. The [separator sizing guide and controlled validation](docs/separator-sizing.md) record the preexisting width defect, identical-fixture failure/pass and Linux software-Skia scope.

The DesktopControlLab and OperationsDashboard interaction lab share an [ordinary WPF menu example](docs/desktop-menu-visuals.md). Actual independently owned popup rasters and scoped pixel, allocation, owner-thread, reentry and lifetime checks supplement its shared-source Microsoft/RPF compilation. These observations retain the existing Partial menu contract and do not establish Microsoft reference pixels or a performance improvement.

The [combined metadata, Name, alignment and menu validation](docs/validation/metadata-name-alignment-menu-current/README.md) records fresh coherent Linux .NET 10 builds: 1,118 presentation, 289 SDK, 153 Skia, 117 WindowsBase and 27 core tests, plus unchanged genuine-reference fixtures and closure audits. Optional native compilation was cancelled under temporary-memory pressure; that leg has no current runtime pass.

Portable `ToolTip` and `ToolTipService` provide styled help content, attached placement/timing settings, dispatcher-owned hover deadlines and between-show timing. [Tooltip regressions](tests/RPF.Presentation.Tests/ToolTipServiceTests.cs) check stale callbacks, disable/hide/detach cleanup and weak target ownership on Linux across .NET 8–11. Portable timing defaults are 400 ms initial, 5,000 ms display and 100 ms between shows; system timing settings, source opening/closing events and automation parity remain pending.

The Rust host now supplies owned native popup windows and routes capture, cancellation and keyboard delivery to eligible popup content. Managed host tests pass on Linux across .NET 8–11; X11 native tests and real lab scene captures also pass locally. Windows has Rust cross-target checks and macOS has Rust-only checks, with native execution on both platforms pending. See the [native popup validation and limits](docs/native-popups.md). GitHub Actions credits are exhausted; current commits use `[skip ci]` and rely on local validation.

The Linux window bridge now confines native window state to one persistent owner worker while retaining caller-thread affinity and bounded event delivery. The strict native suite passes 13 functional tests, with one explicit benchmark ignored. A three-pair 1080p comparison finds lower presentation time for buffer swapping than for the immediately previous copy candidate, while polling is slower than the original f56 baseline; this is a correctness/serialization tradeoff, not an overall speed claim. Only Linux runtime behavior is validated. See [Linux native-window dispatch](docs/linux-window-dispatch.md) and its [scoped validation record](docs/validation/linux-window-dispatch/README.md).

`HeaderedItemsControl` presents independently templated headers above retained item containers. Header changes preserve item identity; `HasHeader` is read-only. `FrameworkElement.ApplyTemplate()` is inherited by controls and UserControls. See [headered items and templates](docs/headered-items-and-templates.md) for supported lifecycle behavior, actual test scopes and remaining declaration gaps.

`Control.HorizontalContentAlignment` and `VerticalContentAlignment` compose default content slots with each child's own alignment. UserControl metadata defaults to Stretch, while templates retain control of their layout. The [content alignment guide](docs/content-alignment.md), [current Header-combined validation](docs/validation/content-alignment-current/README.md) and [shared sample](samples/ContentAlignmentCard/README.md) cover typed values, templates, raster output and remaining scope. Eight shared enum boxes remove repeated setter boxing in the measured paths; this establishes no general speed ranking.

The SDK-only [DesktopControlLab](samples/DesktopControlLab/README.md) shares its scene with the Operations dashboard and exercises masked input, splitter layout, repeated actions and transient content. The [interaction guide](docs/desktop-interaction-controls.md) includes six published Linux scene captures and the [validation record](docs/desktop-validation.md) distinguishes managed, raster, SDK and native checks. The shared dashboard source builds on all four supported .NET versions; Windows/macOS execution and physical input tests remain pending.

The dashboard's [Media and 3D lab](docs/desktop-media-viewport-dashboard.md) exercises shared frozen scenes, camera/animation/picking commands, two independent media surfaces and worker/ownership checks. Its strict managed and Microsoft/RPF SDK-flip builds are separate from [actual Linux native execution](docs/validation/dashboard-native-execution/README.md), which verifies software-Vulkan geometry and independent decoded video with historical preview.0.132 managed packages and current locked-source Rust engines. [Before/after native captures](docs/validation/dashboard-light-surface/README.md) verify readable local control styles while retaining identical geometry and media drawing regions. Timings are diagnostic; hardware output, physical audio, current native SDK payload publication, Windows/macOS runtime behavior and full WPF parity remain pending.

Portable XAML now recognizes the six desktop interaction controls and compiles their supported properties, bindings, resources and events against the real runtime contracts. The SDK uses evaluated `Page`/`ApplicationDefinition` items, preserving exclusions and external `Link` resource paths. The two focused compiler fixtures cover 37 scenarios on .NET 10 and 11. See [portable XAML inputs and interaction markup](docs/sdk-xaml-inputs.md) for examples and limits.

### Bindings, resources and templates in practice

Keep ordinary INPC view models and observable collections. A TextBox can update the source as text changes:

```xml
<TextBox Text="{Binding Draft, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
<TextBlock Text="{Binding Draft}" />
```

The portable Binding markup parser accepts `Path` (or a positional path), `Mode`, `UpdateSourceTrigger`, `RelativeSource`, `Converter` and `ConverterParameter`. `UpdateSourceTrigger` supports `Default`, `PropertyChanged`, `LostFocus` and `Explicit`. Relative sources support `Self`, `TemplatedParent`, `PreviousData` and `FindAncestor`, including `AncestorType={x:Type Border}` and `AncestorLevel`; see the [relative-source guide](docs/relative-source.md). Converters must use `{StaticResource Key}`, and converter parameters are string literals. The C# Binding object additionally exposes `Source`, `ConverterCulture` and the common base `FallbackValue`, `TargetNullValue` and `StringFormat` options; their presence does not imply matching markup options. Unsupported options produce diagnostics.

Use a merged dictionary for shared themes and a component URI for library resources:

```xml
<ResourceDictionary>
  <ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="/CompatibilityControls;component/Themes/Colors.xaml" />
  </ResourceDictionary.MergedDictionaries>
</ResourceDictionary>
```

The [gallery XAML](samples/ControlGallery/MainWindow.xaml) provides complete implicit/explicit styles, focus triggers, TemplateBinding and a named template target. The [task board](samples/TaskBoard) adds converter resources and nested item templates. Prefer these complete source examples when migrating a feature, then verify your application's behavior on each backend.

### Control and event options

StackPanel supports horizontal or vertical orientation. Border supports padding, thickness, solid brushes and uniform corner radii; nonuniform corner radii throw rather than silently matching WPF. TextBox exposes `Text`, `IsReadOnly`, `AcceptsReturn`, `AcceptsTab`, `MaxLength`, `CharacterCasing`, caret/selection offsets and selected text. [CharacterCasing](docs/textbox-character-casing.md) applies Normal, Lower or Upper to committed user input while preserving programmatic text. CheckBox supports checked, unchecked and indeterminate state. Common supported scalar attributes include width/height, margin, alignment, font size, opacity and enabled state; these are a subset of the WPF property surface.

The portable attribute compiler recognizes event hookups for `Click`, `KeyDown`, `KeyUp`, `TextInput`, `TextChanged`, `LostFocus`, `GotFocus`, `Checked`, `Unchecked` and `Indeterminate`. Event declarations preserve WPF names and delegate contracts where implemented; that does not mean every native WPF event has portable input behavior. See [attribute/event support](src/RPF.Xaml.Compiler/AttributeEmitter.cs) and the individual [control implementations](src/RPF.PresentationFramework).

### Text and fonts

Portable rendering uses CPU Skia frames with bounded, grapheme-aware font fallback shared by measurement and drawing. On Ubuntu, install `fonts-dejavu-core` and `fonts-dejavu-extra` for regular, bold, italic and bold-italic text, plus the Noto fallback fonts described below. Set the matching `RPF_FONT_*_PATH` variables when supplying font files directly. Characters absent from the installed fonts can still display missing-glyph boxes. Complete Unicode coverage and WPF text-metric parity remain further work.

## Reactive properties, events and scheduling

`RPF.Core` supplies `ReactiveProperty<T>` and `ReactivePropertyStore` as a composition primitive. Properties have a name, default value and optional validator. The store provides `GetValue`, `SetValue`, `ClearValue`, `HasLocalValue`, `ObserveValue` and `ObserveChanges`:

Declare shared imports in the project so future namespace changes stay in one place:

```xml
<ItemGroup>
  <Using Include="RPF.Core" />
  <Using Include="RPF.Reactive" />
  <Using Include="System.Windows.Controls" />
  <Using Include="System.Windows.Threading" />
</ItemGroup>
```

```csharp
var width = new ReactiveProperty<float>("Width", 80,
    static value => value >= 0 && float.IsFinite(value));
var properties = new ReactivePropertyStore();
properties.SetValue(width, 220);
float currentWidth = properties.GetValue(width);
IObservable<float> values = properties.ObserveValue(width);
```

`ObserveValue` emits the current value and subsequent changes; `ObserveChanges` emits future old/new changes without replay. Equal effective values do not notify. Access and subscription require the creating thread. Dispose subscriptions to detach them. This storage primitive does not itself implement WPF binding, metadata, inheritance or dependency-property precedence.

Portable `System.Windows.Freezable` supports deep copies, descendant change notifications and immutable resources that can be read across threads. Frozen instances release their creating dispatcher and reject writes; editable copies acquire the caller's dispatcher. Freeze retires reactive observer captures without completing observers or disposing caller-owned handles. All 755 presentation, 76 WindowsBase and 27 Core tests pass per runtime on Linux across .NET 8–11. See the [Freezable guide](docs/freezable.md) for copying, shared defaults and the current cycle/expression limits. Assigned collection values now copy and freeze without materializing an unused fallback; ten new graph cases and all 94 WindowsBase scenarios pass per runtime across .NET 8–11.

`RPF.Reactive` gives the two UI backends common adapters:

```csharp
using System.Windows.Controls;
using System.Windows.Threading;

IObservable<object?> textValues = editor.ObserveValue(TextBox.TextProperty);
var uiSequencer = editor.Dispatcher.ToRpfSequencer(DispatcherPriority.Normal);
```

Here `editor` is a TextBox created on the UI thread. Native WPF observation uses a dispatcher-owned binding observer; create, subscribe and dispose that observer on its owning dispatcher. Portable DependencyObject also exposes `ObserveChanges`, and portable UIElement exposes `ObserveEvent(RoutedEvent)`; these extra instance APIs are not native WPF APIs. Use `ObserveValue` and `ToRpfSequencer` for shared source across backends.

The sequencer returns ReactiveUI.Primitives `ISequencer` for immediate or deadline-based `IWorkItem` scheduling, dispatcher priority and cancellation-aware work. Deadlines use a monotonic timestamp rather than wall-clock delay arithmetic. Schedule UI updates through the owning dispatcher instead of accessing controls from worker threads. See [dispatcher adapters](src/RPF.Reactive/DispatcherExtensions.cs) and [native sequencer](src/RPF.Reactive/NativeDispatcherSequencer.cs). Optional [portable dispatcher lifetime scopes](docs/dispatcher-lifetime.md) keep synchronous callbacks alive by rejecting shutdown until their owner-thread scope is released.

### Dispatcher callback failures

Portable `BeginInvoke`, timer, sequencer and synchronization-context `Post` failures now reach dispatcher exception events on the owner thread. `InvokeAsync` keeps callback failures on its public operation task. A filter's `RequestCatch = false` cannot be reversed by later subscribers; handled failures permit queued work to continue. Strict Release builds and all 84 WindowsBase scenarios pass per runtime on Linux across .NET 8–11. See [dispatcher callback failures](docs/dispatcher-exceptions.md) for handling examples, timer behavior and the missing synchronous Invoke/Windows validation boundaries.

### Solid-color paint resources

Portable Brush/SolidColorBrush now use genuine Animatable/Freezable dependency properties, immutable named/default brushes and weak retained-paint invalidation. Independent copies preserve base/current animation values, and frozen resources support foreign-thread reads. Strict Release builds and all 778 presentation and 131 Skia tests pass per runtime on Linux across .NET 8–11. See [solid-color brushes](docs/solid-color-brushes.md) for usage and the remaining transform, gradient, image/video brush and conversion gaps.

### Leaf animations

Portable `Animatable`, immutable timeline snapshots and independently scheduled `DoubleAnimation` clocks preserve base assignments while updating effective dependency-property values. Timing/control, composition/removal, coercion, clone/freeze origins, weak lifetime and observable callback failures pass all 17 animation scenarios on Linux across .NET 8–11; the complete presentation suite passes 772 scenarios per runtime. See [leaf animations](docs/animation-foundation.md) for usage and limits: Storyboard, keyframes, easing, clock trees, UIElement/Visual3D shared animation storage remain pending. [Forward logical MediaClock transport](docs/media-clock-binding.md) is validated separately; audio-slip coupling and synchronized clock trees remain pending.

## SDK options and package replacements

These options are implemented in [Sdk.props](src/RPF.Sdk/Sdk/Sdk.props) and [Sdk.targets](src/RPF.Sdk/Sdk/Sdk.targets). Set properties in the project or pass `-p:Name=Value`.

| Option | Default / accepted values | Purpose |
| --- | --- | --- |
| `UseWPF` | Preserve the application's `true` setting | Enables WPF compatibility, XAML generation and automatic UI package references |
| `RPFBackend` | Automatic; `WindowsWpf` or `Portable` | Selects backend; Windows WPF design-time selection can override the effective backend |
| `RPFVersion` | Version embedded by the packed SDK | Runtime dependency version override; normally leave it aligned with the SDK package |
| `RPFIncludeNativeGeometry` | Not enabled; `true` opts in | Adds `RPF.Native` to portable executable projects; the window bridge remains part of the default graph |
| `RPFEnableLinuxDbus` | Off; `true` opts in | Adds the managed `RPF.Linux.DBus` package to portable applications or libraries, including headless projects; APIs open connections only on Linux |
| `RPFEnableMedia` | `true` for portable executables; `false` opts out | Adds the lazy default `RPF.Media.Rust` provider |
| `RPFEnableViewport3D` | `true` for portable executables; `false` opts out | Adds the lazy default `RPF.Viewport.Rust` provider |
| `RPFOptionalNativeAssetsRoot` | Unset | Explicit reviewed media/viewport engine root with direct RID subdirectories |
| `RPFOptionalNativeNoticesRoot` | Required with an optional engine root | Configuration-specific notices and provenance copied under `licenses/optional-native` |
| `RPFOptionalNativeDependency` item | None | Explicit additional native dependencies for the selected payload |
| `RPFIncludeNativeDebugSymbols` | Not enabled; `true` retains them | Keeps native PDBs during portable Release publish |
| `RPFCompilerPath` | SDK `tools/net10.0/RPF.Xaml.Compiler.dll` | Advanced replacement compiler path; missing compiler is `RPF0005` |
| `RPFGeneratedDirectory` | `$(BaseIntermediateOutputPath)rpf-xaml/$(Configuration)/$(TargetFramework)` | Advanced generated C# directory override; isolate concurrent builds |
| `TargetFramework` / `TargetFrameworks` | Application-defined .NET 8–11 target(s) | Managed targets; Windows suffix is stripped on portable WPF builds |
| `RuntimeIdentifier` | Unset for host builds | Selects deployment OS/architecture and contributes to automatic backend selection |
| `RuntimeIdentifiers` | Standard optional restore list | Lists possible RIDs for restore; plural does not select a backend or publish every RID |
| `ManagePackageVersionsCentrally` | Standard MSBuild/NuGet setting | Automatic RPF references use `VersionOverride` under central package management |
| `RPFWindowsPackageReference` item | None | Additional PackageReferences for the native backend |
| `RPFPortablePackageReference` item | None | Additional PackageReferences for the portable backend |
| `RPF_FONT_PATH` environment variable | Discovered installed font | Portable font file selection; not an MSBuild property |

`RPFEffectiveBackend`, `RPFPortableWpf`, `RPFOriginalTargetFramework`, `RPFWindowsTarget` and `RPFGeneratedFullPath` are computed implementation properties, not independent backend switches. `EnableWindowsTargeting=true` is set by SDK props so Windows-targeted project evaluation can occur on other hosts.

Backend-specific compatible packages can be selected while keeping application source unchanged:

```xml
<ItemGroup>
  <RPFWindowsPackageReference Include="Vendor.WindowsControls" Version="1.0.0" />
  <RPFPortablePackageReference Include="Vendor.PortableControls" Version="1.0.0" />
</ItemGroup>
```

The vendor names are illustrative, not packages provided by RPF. Supply real compatible replacements and ensure their APIs match your application. These items add selected references; they do not remove an unconditional `PackageReference`. Remove or condition the original Windows-only reference. Item metadata is preserved, including `VersionOverride` for central package management.

| Project/backend | Packages automatically added when `UseWPF=true` |
| --- | --- |
| Native Windows app/library | `RPF.Reactive` alongside Microsoft WPF |
| Portable app/library | `RPF.PresentationFramework`, `RPF.Reactive`, `RPF.System.Xaml`, `RPF.WindowsBase.Facade` |
| Portable `Exe` / `WinExe`, additionally | `RPF.Wpf.Skia`, `RPF.Platform.Rust`, `RPF.Wpf.Compatibility`, `RPF.Baml`; `RPF.Media.Rust` and `RPF.Viewport.Rust` unless opted out; `RPF.Native` only when opted in |

Portable executable defaults use atomic registration, preserve caller-owned providers, and retire only their own instances through the actual generated application lifecycle. Strict managed validation passed 4,350 tests across 18 project/framework pairs. Local inspection also passed all seventeen .NET 10 package contracts at the explicit expected MinVer version `0.1.0-preview.0.127`; optional media/viewport packages remain managed-only. This is separate from the full four-TFM/six-RID release gate. Selected Linux native generated-entry-point fixtures passed rendering, constructor-failure cleanup and close-callback-failure cleanup with real window/media/viewport providers. See [desktop SDK provider setup](docs/desktop-media-viewport-sdk.md) and its [validation record](docs/validation/media-viewport-sdk/README.md) for source identities, independent held-frame retirement and the Cancel-status limitation. These checks do not establish full WPF parity, a new native payload publication, Windows/macOS execution, physical audio, hardware performance or all decoder/audio worker retirement.


Rendering and platform services use composition; WPF-shaped public types retain the inheritance needed for API compatibility. [Architecture](docs/architecture-and-compatibility.md#composition) lists the responsibilities of each package. Without `UseWPF=true`, the SDK does not automatically supply the WPF compatibility graph; reference the desired core/headless packages explicitly, as [ReactiveFrame.csproj](samples/ReactiveFrame/ReactiveFrame.csproj) does.

[Linux D-Bus](docs/linux-dbus.md) provides optional C# session, system and explicit-address connections using Tmds.DBus.Protocol. Set `RPFEnableLinuxDbus=true` with the portable backend; this selection also works without `UseWPF`. The [console sample](samples/LinuxDbusProbe/README.md) runs with `dotnet run` or an isolated `dbus-run-session`. Real private-bus tests cover calls, signals, service export, cancellation, disposal and UI-context delivery. This transport is the foundation for a future AT-SPI2 bridge; RPF does not yet expose an AT-SPI2 accessibility tree.

## Troubleshooting and compatibility limits

| Symptom / diagnostic | Action |
| --- | --- |
| SDK cannot be resolved | Check the package feed, actual SDK version and nearest `global.json`; pack before opening samples |
| `RPF0003` | Use exactly `Portable` or `WindowsWpf` for `RPFBackend` |
| `RPF0005` | Restore a complete SDK containing the .NET 10 XAML compiler; check `RPFCompilerPath` overrides |
| `RPF0006` | Native WPF needs a Windows TFM such as `net10.0-windows` |
| `RPF0002` Windows Forms interop warning | Remove or isolate Windows Forms dependencies on the portable path |
| `RPF0004` compatibility notice | Informational preview notice; inspect actual unsupported-XAML errors and missing APIs |
| Unsupported XAML or binding option | Follow the file/line diagnostic, compare the implemented subset and adapt/isolate the feature |
| Generated members unavailable in an editor | Build once; subsequent design-time evaluation includes generated members |
| Native window/render library missing | Use a package set with the target RID's assets; local partial packages may lack other architectures |
| Text renders boxes or Linux font setup fails | Install suitable fonts or set `RPF_FONT_PATH`; fallback can only display glyphs covered by installed candidate fonts |
| Precompiled control fails to load | Check API/BAML requirements and Windows interop; rebuild its source where possible |

ScrollViewer supports physical scrolling, axis visibility policies, reactive offset/extent/viewport properties, wheel input, thumb dragging and track paging. Layout clips constrain both rendering and pointer targets. FrameworkElement supports minimum/maximum dimensions, including unbounded maxima. These features are exercised by the dashboard catalog and contract/raster tests; logical scrolling, virtualization, complete scrolling events and template parity remain further work.

Further work includes animations, complete dependency-property precedence, arbitrary markup extensions, complete BAML, documents/printing/media/3D/effects, accessibility, IME, modal windows and Windows interop. Text editing and font fallback remain incomplete. List and tab controls cover the scoped behavior above; DataGrid, tree controls, menus and other controls remain on the [desktop compatibility roadmap](docs/desktop-compatibility-backlog.md). See [portable limits](docs/architecture-and-compatibility.md#portable-limits), [rendering limits](docs/rendering-options.md), and [scoped performance measurements](docs/dashboard-profile.md). Those measurements do not establish overall WPF or all-platform performance parity.

Portable `WebBrowser` uses an independently written C# reactive provider and Rust adapter around the separately licensed Servo engine. `RPF.Sdk` registers the provider lazily for portable executable projects; set `RPFEnableWebBrowser` to `false` to omit it. Deploy the external engine and its dependencies separately, and set `RPF_SERVO_ENGINE_PATH` to its absolute library path. The current verified engine is Linux x64; adapter builds do not establish engine support on every platform. See the [browser compatibility assessment](docs/browser-compatibility.md) for verified features and remaining gaps.

Independent visible views, retained browser tabs, C# `InvokeScript`, navigation/history, keyboard/pointer input, usable RPF controls over browser content, software WebGL and WebAudio have local Linux evidence. Native popup creation and adoption preserve the real child document, opener and security context. Portable alert/confirm/prompt callbacks support owner-thread C# responses and reactive handler-policy observation; no default graphical dialog is supplied yet. These are partial compatibility features: portable `Document` and non-null `ObjectForScripting`, complete dialog support, security/failure edge cases and remaining engine platforms still require work. Windows projects using the Microsoft WPF backend retain its COM/ActiveX browser behavior. See the [completion assessment](docs/browser-compatibility.md), [provider deployment guide](src/RPF.Browser.Servo/README.md), [popup polling measurements](docs/browser-benchmarks.md) and [browser investigation guide](docs/browser-backend.md) for exact evidence and limits.

Skia text fallback preserves complete graphemes and uses the same selected glyphs for measurement, hit testing and drawing. Windows and macOS use native font matching. The Linux runtime excludes Fontconfig and lazily checks installed Noto Sans/Serif CJK Regular/Bold collections under `/usr/share/fonts/opentype/noto` and `/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf`. Install `fonts-noto-cjk` and `fonts-noto-color-emoji` before starting the application; restart after installing fonts because missing files are cached for the process lifetime. CJK fallback uses the available regular or bold face, including for italic requests. Installed glyph coverage and emoji composition determine the result; fallback does not guarantee support for every Unicode character or emoji sequence.

Skia font-cache lookups now use typed keys to avoid temporary strings while preserving case-insensitive face identity and bounded native-face retention. Six regression scenarios cover lookup allocation, fallback reuse, concurrency and capacity. Local A/B interaction measurements reduced masked drawing by 64 managed bytes per operation and a pair of splitter drags with layout by 512 bytes; these allocation results do not establish a speed improvement or WPF performance parity.

The [retained scene allocation runner](benchmarks/RPF.RetainedScene.Benchmarks) verifies real resource mutation, copying/freezing, worker reads and aligned-seek invalidation. Five fresh-process A/B repeats show reduced temporary graph allocation, including clone/freeze setup from 109,232 to 99,184 managed bytes per iteration, while immutable reads and cached bounds remain at zero. All 94 WindowsBase, 794 presentation and 131 Skia tests pass per runtime across .NET 8–11. Raw results and scope are preserved; no WPF throughput or native-memory comparison is claimed.

The [retained Media3D math sample](samples/Media3DMathBenchmarks) checks scalar/array transforms, centered composition, quaternion interpolation and a general projective inverse against independent analytical fixtures. Strict Release compilation and all 25 batches pass on Linux .NET 10, with zero current-thread managed bytes measured inside the operations. The sample preserves raw timings and runtime/module hashes; rendering and WPF performance comparisons remain pending.

The [desktop interaction microbenchmark runner](benchmarks/RPF.Interaction.Benchmarks) checks retained input, layout, masked drawing commands and real dispatcher scheduling with virtual time. The [measurement record](docs/interaction-benchmarks.md) preserves all 72 A/B workload rows, runtime/module identities, comparison scope and allocation ranges. Native allocation, other-thread work, native input and rasterization are outside these measurements.

## Repository tooling, verification and releases

[tools/Build.cs](tools/Build.cs) is the source of the command-line contract:

| Command | Options | Behavior |
| --- | --- | --- |
| `native` | `--rid RID`, `--toolchain TOOLCHAIN` | Builds Rust assets for the host RID by default; explicit toolchain/RID needs platform build prerequisites |
| `pack` | `--require-all-native` or `--allow-partial-native` | Packs the SDK/runtime set; all six native sets required by default; options are mutually exclusive |
| `verify` | `--skip-native`, `--skip-pack`, `--toolchain TOOLCHAIN`, `--allow-partial-native` | Builds the solution and verifies samples, binary contracts and TUnit fixtures; skipped packaging still needs existing packages |
| `smoke` | None | Publishes/runs application fixtures with existing packages; on Windows checks portable and native WPF paths |

```text
dotnet run tools/Build.cs -- native --rid win-x64
dotnet run tools/BuildServoAdapter.cs
dotnet run tools/Build.cs -- pack --require-all-native
dotnet run tools/Build.cs -- verify --skip-native --skip-pack
dotnet run tools/Build.cs -- smoke
```

The full-native pack example requires core/window libraries and first-party Servo adapters for `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64` and `osx-arm64`; a single host command does not create all of them. The release workflow builds each RID on a matching native runner, collects the six sets, packages them together and runs the sample/test gate on all six hosts before Certum signing. Packaging rejects missing assets, stale source fingerprints, modified binaries and wrong architectures. For local development with fewer targets, pass `--allow-partial-native` to both packing and inspection; this does not produce a complete release set. External Servo engines are deployed separately and are not included by these adapter builds.

The repository uses TUnit with Microsoft.Testing.Platform. GitHub Actions is configured to build native assets and packages, then run unchanged-source applications/control-library fixtures on Windows, Linux and macOS. Probes check layout, pixels, resources, styles, templates, item bindings, checkbox events, Unicode edits and dynamic updates. The advanced probes inject synthetic committed text through the input pipeline; they do not demonstrate OS keyboard injection. Fixture checks establish the fixture behavior, not universal WPF compatibility. The [desktop validation record](docs/desktop-validation.md) lists verified hosts, fixture outcomes and pending platform checks.

| Sample | Purpose |
| --- | --- |
| [WpfSdkSwitch](samples/WpfSdkSwitch) | Small SDK-only migration with App.xaml, binding, routed click and a button template |
| [CompatibilityApp](samples/CompatibilityApp) / [CompatibilityControls](samples/CompatibilityControls) | Reusable UserControl library, dictionary resources and compatibility integration |
| [ControlGallery](samples/ControlGallery) | Implemented controls, two-way editing, focus/styles, named template triggers and item updates |
| [TaskBoard](samples/TaskBoard) | Nested observable collections, converters, reusable views, merged themes and application-driven filtering |
| [OperationsDashboard](samples/OperationsDashboard) | Separate reactive data service and custom control library; four synchronized live windows plus a control catalog; .NET 8–11 |
| [DecoratorContent](samples/DecoratorContent) | Shared WPF/RPF custom decorators, UserControl content, virtual child properties and ordered object/text content |
| [ReactiveFrame](samples/ReactiveFrame) | Reactive property storage and headless PNG rendering |

The current [element inventory](docs/wpf-control-compatibility.json) records 185 public `FrameworkElement`-derived entries: 53 partial, 132 missing and none complete. Most entries compare names; the scoped media, Viewport3D and [HeaderedItemsControl](docs/validation/headered-items-and-templates/declaration-report.json) audits add declared signatures, ancestry and interfaces while leaving behavior unverified. The [control ledger](docs/control-compatibility.md) records scoped evidence and limits. Browser work is excluded from desktop priorities and has its own [verification track](docs/browser-compatibility.md); mobile follows Windows, Linux and macOS.

The [supporting API declaration inventory](docs/wpf-supporting-api-inventory/README.md) separately compares public/protected declarations in WindowsBase, PresentationCore, PresentationFramework and System.Xaml from Microsoft.WindowsDesktop.App.Ref 10.0.13 against its recorded runtime snapshot: 1,928 accessible reference types, 356 present and 1,572 missing. These historical declaration-presence counts include accessible nested types and do not establish behavioral completeness; assembly forwards are recorded separately. Later scoped additions, including Decorator and its metadata attributes, have their own validation records pending a full supporting-inventory refresh.

Scoped [assembly-owner compatibility checks](docs/validation/assembly-owner-compatibility-current/README.md) cover eleven original WPF type owners through canonical clipboard/data ownership and assembly forwards. An unchanged WPF-compiled fixture passes all eleven type-load probes and nine member probes; `PropertyPath(string, object[])` remains unsupported. A previously RPF-compiled control binary passes all 21 cases through the backward forwards. These checks do not establish complete type or behavioral compatibility.

The [mutable geometry slice](docs/validation/mutable-geometry-literals/README.md) supplies ordinary mutable `Thickness` and `CornerRadius` properties with WPF constructor parameter names. Nine unchanged WPF-reference probes, rebuilt consumer closures, both SDK example builds and a uniform-radius Skia pixel test pass. Existing RPF `Deconstruct` methods remain additive; old RPF binaries using init-only setters require recompilation. Exact geometry formatting/NaN/hash behavior and asymmetric Border rendering remain separate work.

The [geometry string converters](docs/validation/geometry-converters/README.md) implement documented `Thickness` and `CornerRadius` string forms, supported thickness units, culture-aware conversion and real `TypeDescriptor` discovery in canonical `PresentationFramework` converters. Unchanged WPF-reference callers and both SDK example binaries pass on RPF; the compatibility host restores contextual reflection after bounded synchronous success/error paths. Allocation checks isolate required result boxing from parsing. Exact native numeric, error, formatting and rendering parity remain unverified.

The [control compatibility inventory](docs/control-compatibility.md) records the implemented scenarios and missing WPF controls. Partial implementations remain partial until functional and platform checks establish their supported behavior. The [desktop roadmap](docs/desktop-compatibility-backlog.md) explains implementation priorities and SDK migration gates. Windows, Linux and macOS compatibility is the current priority; Android and iOS follow desktop validation. The [Windows dashboard benchmark guide](docs/dashboard-benchmarks.md) defines a shared-source Microsoft WPF comparison with binding, layout, software rendering and dispatch overhead measured separately. The [portable control microbenchmark guide](docs/control-benchmarks.md) describes ListBox and TabControl timing, allocation and correctness checks, including their measurement limits.

For a partial Visual Studio installation with an existing MSVC linker, `dotnet run tools/ConfigureMsvc.cs -- --rid win-x64` prepares compiler paths using pinned official Windows SDK NuGet packages in the ignored local artifact cache. `tools/Build.cs native` invokes this fallback automatically when `vcvarsall.bat` is absent. ARM64 builds require an installed ARM64 linker; GitHub CI builds all six native runtime variants.

MinVer, StyleSharp, PerformanceSharp, SecuritySharp and Roslynator are private repository development dependencies. Application samples are independent consumers and retain their original sources rather than inheriting the repository's coding-style rules. Imports and aliases are declared as MSBuild `<Using>` items.

Release builds use the [Certum signing workflow](docs/releasing.md). The manually dispatched pipeline waits for cross-platform checks, signs Windows binaries and NuGet packages, verifies the configured certificate, and uploads the verified package set as GitHub Actions artifacts. NuGet publication and tagged GitHub releases are independent opt-ins, disabled by default. See [licensing](docs/licensing.md) for first-party and upstream attribution.
