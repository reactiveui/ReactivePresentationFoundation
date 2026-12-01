# Repository builds, verification and releases

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Repository tooling, verification and releases

[tools/Build.cs](../../tools/Build.cs) is the source of the command-line contract:

| Command | Options | Behavior |
| --- | --- | --- |
| `pack` | None | Publishes the .NET 10 compiler and packs the ordered first-party managed package set |
| `verify` | `--skip-pack` | Builds the solution and verifies samples, binary contracts and TUnit fixtures; skipped packaging still needs existing packages |
| `smoke` | None | Publishes/runs application fixtures with existing packages; on Windows checks portable and native WPF paths |

```text
dotnet run tools/Build.cs -- pack

dotnet run tools/Build.cs -- verify --skip-pack

dotnet run tools/Build.cs -- smoke
```

`native`, `--toolchain`, `--skip-native`, `--require-all-native` and `--allow-partial-native` are no longer accepted by this tool. Managed package creation requires no first-party native payload collection. External Servo engines and FFmpeg dependencies must be deployed and validated separately. The [portable SDK workflow](../../.github/workflows/portable-sdk.yml) packs once and defines fixture verification jobs for all six desktop RIDs; workflow configuration is not evidence that every current-source job has passed.

The repository uses TUnit with Microsoft.Testing.Platform. GitHub Actions is configured to build packages, then run unchanged-source applications/control-library fixtures on Windows, Linux and macOS. Probes check layout, pixels, resources, styles, templates, item bindings, checkbox events, Unicode edits and dynamic updates. The advanced probes inject synthetic committed text through the input pipeline; they do not demonstrate OS keyboard injection. Fixture checks establish the fixture behavior, not universal WPF compatibility. The [desktop validation record](../desktop-validation.md) lists verified hosts, fixture outcomes and pending platform checks.

| Showcase or fixture | Purpose |
| --- | --- |
| [WpfSdkSwitch](../../validation/WpfSdkSwitch) | Small SDK-only migration with App.xaml, binding, routed click and a button template |
| [CompatibilityApp](../../validation/CompatibilityApp) / [CompatibilityControls](../../samples/CompatibilityControls) | Reusable UserControl library, dictionary resources and compatibility integration |
| [Dashboard binding and style gallery](../../samples/OperationsDashboard/README.md) | Implemented controls, two-way editing, focus/styles, named template triggers and item updates |
| [Dashboard task board](../../samples/OperationsDashboard/README.md) | Nested observable collections, converters, reusable views, merged themes and application-driven filtering |
| [OperationsDashboard](../../samples/OperationsDashboard) | Separate reactive data service and custom control library; four synchronized live windows plus a control catalog; .NET 10 and 11 |
| [DecoratorContent fixture](../../validation/DecoratorContent/Fixture) | Shared WPF/RPF validation of custom decorators, UserControl content, virtual child properties and ordered object/text content |
| [Reactive frame workspace](../../samples/OperationsDashboard/README.md) / [headless fixture](../../validation/ReactiveFrame) | Reactive property storage and PNG rendering |

The current [element inventory](../wpf-control-compatibility.json) records 185 public `FrameworkElement`-derived entries: 75 partial, 110 missing and none complete. Most entries compare names; the scoped media, Viewport3D and [HeaderedItemsControl](../validation/headered-items-and-templates/declaration-report.json) audits add declared signatures, ancestry and interfaces while leaving behavior unverified. The [control ledger](../control-compatibility.md) records scoped evidence and limits. Browser work is excluded from desktop priorities and has its own [verification track](../browser-compatibility.md); mobile follows Windows, Linux and macOS.

The [supporting API declaration inventory](../wpf-supporting-api-inventory/README.md) separately compares public/protected declarations in WindowsBase, PresentationCore, PresentationFramework and System.Xaml from Microsoft.WindowsDesktop.App.Ref 10.0.13 against its recorded runtime snapshot: 1,928 accessible reference types, 356 present and 1,572 missing. These historical declaration-presence counts include accessible nested types and do not establish behavioral completeness; assembly forwards are recorded separately. Later scoped additions, including Decorator and its metadata attributes, have their own validation records pending a full supporting-inventory refresh.

Scoped [assembly-owner compatibility checks](../validation/assembly-owner-compatibility-current/README.md) cover eleven original WPF type owners through canonical clipboard/data ownership and assembly forwards. An unchanged WPF-compiled fixture passes all eleven type-load probes and nine member probes; `PropertyPath(string, object[])` remains unsupported. A previously RPF-compiled control binary passes all 21 cases through the backward forwards. These checks do not establish complete type or behavioral compatibility.

The [mutable geometry slice](../validation/mutable-geometry-literals/README.md) supplies ordinary mutable `Thickness` and `CornerRadius` properties with WPF constructor parameter names. Nine unchanged WPF-reference probes, rebuilt consumer closures, both SDK example builds and a uniform-radius Skia pixel test pass. Existing RPF `Deconstruct` methods remain additive; old RPF binaries using init-only setters require recompilation. Exact geometry formatting/NaN/hash behavior and asymmetric Border rendering remain separate work.

The [geometry string converters](../validation/geometry-converters/README.md) implement documented `Thickness` and `CornerRadius` string forms, supported thickness units, culture-aware conversion and real `TypeDescriptor` discovery in canonical `PresentationFramework` converters. Unchanged WPF-reference callers and both SDK example binaries pass on RPF; the compatibility host restores contextual reflection after bounded synchronous success/error paths. Allocation checks isolate required result boxing from parsing. Exact native numeric, error, formatting and rendering parity remain unverified.

The [control compatibility inventory](../control-compatibility.md) records the implemented scenarios and missing WPF controls. Partial implementations remain partial until functional and platform checks establish their supported behavior. The [desktop roadmap](../desktop-compatibility-backlog.md) explains implementation priorities and SDK migration gates. Windows, Linux and macOS compatibility is the current priority; Android and iOS follow desktop validation. The [Windows dashboard benchmark guide](../dashboard-benchmarks.md) defines a shared-source Microsoft WPF comparison with binding, layout, software rendering and dispatch overhead measured separately. The [portable control microbenchmark guide](../control-benchmarks.md) describes ListBox and TabControl timing, allocation and correctness checks, including their measurement limits.

MinVer, StyleSharp, PerformanceSharp, SecuritySharp and PublicApiSharp are private repository development dependencies. Application samples are independent consumers and retain their original sources rather than inheriting the repository's coding-style rules. Imports and aliases are declared as MSBuild `<Using>` items.

PublicApiSharp checks library assemblies under `src/` against their `PublicAPI/<target-framework>/PublicAPI.txt` files during builds. If an API change is intentional, update the affected baselines in the same commit and review the diff:

```console
dotnet format analyzers src/RPF.Core/RPF.Core.csproj -f net11.0 --include-generated --diagnostics PAS0001 PAS0002 PAS0003 PAS0004 --severity info
```

Repeat for each affected target framework and build the project to verify the result. A clean formatter run alone does not verify generated APIs. These files track changes to RPF's own public API. They do not replace the [WPF parity inventory](../missing-api-by-assembly.md).

Release builds use the [Certum signing workflow](../releasing.md). The manually dispatched pipeline waits for cross-platform checks, signs Windows binaries and NuGet packages, verifies the configured certificate, and uploads the verified package set as GitHub Actions artifacts. NuGet publication and tagged GitHub releases are independent opt-ins, disabled by default. See [licensing](../licensing.md) for first-party and upstream attribution.

## Editor plugin artifacts and package acquisition

The release workflow separately prepares `signed-plugins`: a Rider native signed ZIP and a VS Code VSIX with author provenance manifest plus detached `.p7s` signature. The configured Certum author-signing process does not confer VS Code Marketplace verification; that trust is service-issued. See [plugin installation and signature boundaries](designers-and-mobile.md#signed-plugin-artifacts) and [release instructions](../releasing.md).

Use the verified GitHub Actions package artifacts (or optional tagged-release attachments when enabled), extract the matching package set to a local folder and add it as a NuGet source as shown in [getting started](getting-started.md). Match the SDK and runtime versions. No NuGet or Marketplace publication follows merely from creating artifacts; both publication choices remain disabled by default.
