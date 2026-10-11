# RPF architecture and compatibility

Status: development preview, 11 October 2026. RPF now integrates the real portable managed WPF transport and XAML compiler, a SkiaSharp 4 adapter and a first-party Rust window host. A small WPF application builds by changing its project SDK only and runs interactively on Windows x64. This does not establish compatibility with arbitrary WPF applications or verified Linux/macOS support.

## Source baseline

The transport build pins LibreWPF `e8856cb71d4e348a52dafa8a565e19324df85418`; its upstream WPF baseline is `1131ae499da9687fcd7c5b25cea7ac37f5885c61`. The initial investigation inspected the recursively initialized reference checkout and its submodules:

| Source | Pinned commit | Role |
| --- | --- | --- |
| ProGPU | `48a49afeb993214c0c40c6908e9896ef0b5dec97` | Portable managed seams and native MIL/text/compositor reference contracts |
| LibreWinForms | `05273a1c63a1e9f8c152e8e353ebe86775859133` | WinForms compatibility reference; not currently implemented by RPF |
| ProGPU / Avalonia | `fee9c561ce036e8a3e8cee2397c75ca599b4790d` | Separate UI integration evidence |
| Avalonia / Avalonia.DBus | `cada3ecfc153a9efbc8d64f530136d737c1a7eec` | D-Bus dependency |
| Avalonia / XamlX | `d7e37ca63dc9b13cdc95ca165938d4904fa0eddf` | Separate XAML infrastructure; not RPF's WPF BAML compiler |
| ProGPU / ACadSharp | `7ee9001b9fc895c1cc2dc2a79d63e1d71ca3c753` | CAD consumer reference |
| ACadSharp / CSUtilities | `fdf1403ede6e3376a0baa1deac166cbe4d21262e` | Utility dependency |
| ProGPU / microsoft-ui-xaml | `25d2cb1c6e4086dd14b387a4a149cce0649dbe17` | Separate WinUI integration reference |

The repeated ProGPU subtree in LibreWinForms uses the same pins. Investigation is not an exhaustive audit of every submodule or reproduction of their tests. RPF builds selected managed components rather than incorporating every integration or upstream native backend.

## Build and provenance

`scripts/build-transport.ps1` clones the pinned source and submodules on first use, or accepts an existing checkout through `-SourcePath`. It applies `managed/portable-transport.patch` and builds the real sources under `src/Microsoft.DotNet.Wpf`, explicitly selecting upstream's portable managed graph with `OS=Unix`. This is also used on the Windows development host. It avoids ProGPU compatibility shims with the same assembly names.

The collected runtime contains 22 managed assemblies: WindowsBase, PresentationCore, PresentationFramework, System.Xaml, UI Automation/contracts, document/ribbon components, seven theme assemblies and the managed interop dependencies. The actual source-built PresentationBuildTasks compiler is included with its dependencies. `System.Printing` requires native C++ work and is excluded; printing is unsupported. A compiler API-cycle stub is not shipped as a printing implementation.

Artifacts are under `artifacts/transport`, with runtime/reference assemblies, compiler tools, licenses and a source manifest containing the source revision and patch hash. SDK packages include the runtime assemblies, compiler, recorded patch and upstream notices. No upstream C++ MIL renderer or PresentationNative fallback is distributed.

The managed patch addresses portable dispatcher selection, early native initialization, accidental HWND resource listeners, Windows version detection through the system API, and source diagnostics. The internal `ReactiveWpf.UsePortableDispatcher` switch remains an implementation compatibility key for the pinned transport; public RPF packages and namespaces use the new name.

## SDK contract

The packaged SDK is `RPF.Sdk/0.1.0-preview.5`. It imports .NET build logic and WindowsDesktop **markup build targets** while disabling the normal WindowsDesktop runtime import. The application runtime configuration uses Microsoft.NETCore.App with portable managed WPF assemblies supplied by RPF.

The current fixture keeps `UseWPF`, `net10.0-windows`, `WinExe` and its ordinary C#/XAML. The SDK supplies runtime references, native assets, XAML/BAML compilation and a module initializer that registers the portable geometry, text and window providers. Standard `App.xaml` application startup and `StartupUri` remain in use. The fixture's `.csproj.before` records its original Microsoft.NET.Sdk declaration.

WPF's public `System.Windows` namespaces and canonical assembly names remain intact. They must not be renamed to RPF. RPF's optional reactive and backend APIs use `RPF.*` namespaces and MSBuild `<Using>` declarations. Source compatibility and one successful fixture do not prove binary/signing compatibility with all precompiled control libraries. The collected WPF assemblies currently have upstream assembly version 11.0.0 while the build targets net10.0; ecosystem compatibility requires explicit verification.

An installed SDK automatically enables its source transport for `UseWPF=true`. `RPF0001` diagnoses a missing or disabled transport, `RPF0002` rejects WinForms integration, and `RPF0003` rejects unknown rendering backends. There is no silent WindowsDesktop runtime fallback.

## Composition boundaries

| Layer | Current responsibility |
| --- | --- |
| Portable managed WPF | Existing dependency properties, binding, routed events, layout, templates, resource and markup machinery |
| RPF reactive core | Optional validated property storage and ReactiveUI.Primitives synchronous change hooks |
| Skia adapter | Visual/drawing traversal, supported geometry operations and bounded exact-font text formatting |
| Managed Rust host adapter | Presentation source, owner-thread dispatcher/layout pump, pointer routing and CPU frame submission |
| Rust native host | Opaque owner-thread window handles, lifecycle, resize/pointer polling, ordered Windows pointer packets and pixel presentation |

The existing WPF APIs require their established inheritance model. RPF services and backends use composition internally. The reactive property store does not replace WPF dependency-property precedence or the binding engine. Broad reactive hooks across WPF lifecycle, dispatcher and binding remain further work.

Native contracts use fixed-width C ABI values, borrowed buffers for a call and opaque handles. No Rust references or unwinding cross the boundary. Invalid handles and buffer/dimension errors have native integration tests. The geometry ABI is versioned; the new window ABI is preliminary and must be versioned before stabilization. Rust owns windows; C# owns managed presentation/layout and Skia frame objects.

## Compatibility matrix

| Feature | Current evidence / limit |
| --- | --- |
| Package-only SDK swap | WPF fixture compiles with only its SDK declaration changed |
| App.xaml, BAML, x:Class, StartupUri | Built and used by the fixture |
| Layout, templates, button event, INPC binding | Actual WPF fixture renders and button updates bound count on Windows |
| Headless Skia frames | Native pixel tests for fills, clips, paint order and alpha |
| WPF drawing and geometry | Focused pixel/geometry tests; subset of paths/brushes/transforms/clips |
| Text | ASCII/LTR, uniform font, default typography; wrapping/caret/selection and TextBlock pixel tests |
| Windows pointer input | Ordered move/down/up packets; interactive button click verified |
| Window lifecycle | One top-level window, CPU presentation, native resize, topmost and graceful close verified |
| Dispatcher | Portable owner-thread pump; modal/reentrancy/priority parity not established |
| Linux / macOS | Architecture intended for them; complete runtime assets and execution unverified |
| Keyboard, IME, clipboard, drag/drop, accessibility | Complete portable behavior not implemented |
| DPI, popups, ownership, modal and multiple windows | Production parity not established |
| Unicode/bidi/fallback, editing/documents | Not supported by the bounded text provider; managed API presence does not establish usable behavior |
| Effects, advanced brushes, 3D, media, printing/XPS | Unsupported or unverified; explicit renderer errors where handled |
| HwndHost, D3DImage, COM, WinForms | Windows-specific provider work required; WinForms rejected by SDK |
| Third-party controls / arbitrary applications | No broad compatibility claim |

The host currently renders full CPU frames with a bounded allocation. There is no GPU presentation or performance benchmark. Non-Windows pointer polling has not been exercised and does not yet have the ordered message guarantees verified on Windows.

## Verification and next gates

Use `scripts/verify.ps1` after building the transport. It builds Rust and the Release solution, runs six TUnit projects with Cobertura coverage, packs the SDK, runs the headless package consumer and builds the WPF package consumer with a separate NuGet cache. Use Mtpunittestmcp to inspect coverage. Real desktop checks supplement these tests; coverage of adapter code is not a measure of WPF compatibility.

The immediate release gates are native host packaging and real execution on Linux/macOS, keyboard/IME and DPI, window ownership/modal/multi-window behavior, multilingual text and editing, reactive lifecycle/binding adapters, and differential fixtures against Windows WPF. Further gates cover third-party controls, resource dictionaries/pack URIs, control-library BAML, advanced rendering, shutdown/resource lifetime and measured performance. A framework claiming SDK-only migration must validate representative existing applications with their source-change count recorded.
