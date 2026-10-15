# Decorator and custom content validation

This slice adds the canonical `Decorator` base, `Border` layout overrides, content metadata and custom CLR `IAddChild` compilation. It is independently authored C# using public reference declarations and observable consumer contracts. Microsoft implementation source and method bodies are not used.

## Reproduce

Build the product and tests with the SDK pinned in `global.json`. The new framework cases are `DecoratorRecoveryTests`; the generated-source and executable compiler cases are `DecoratorContentCompilerTests` and `DecoratorContentExecutionTests`. Run the full presentation, SDK, compatibility and Skia suites after the focused cases.

The [shared application guide](../../../validation/DecoratorContent/README.md) describes Microsoft WPF compilation, portable SDK generation, CPU captures, inherited dashboard binding and the instrumented native-window run. The normal sample excludes native validation instrumentation. The [reference fixture guide](../../../validation/DecoratorRecovery/README.md) describes compiling ordinary WPF callers once and executing the unchanged binaries through the compatibility host. A separate caller compiled against the pre-Decorator RPF baseline checks old `Border.Child` member references and protected layout overrides.

The [allocation observer](../../../benchmarks/DecoratorContent.Measurements/README.md) runs the same frozen C# executable against separate baseline and candidate runtime directories. It measures current-thread managed allocation, checks final ownership/layout and includes a real allocation/GC positive control. Compile success, managed behavior, CPU rendering, native window lifetime and allocation are distinct checks.

## Scope

The available execution host is Linux x64. Windows-targeted shared application builds use Microsoft WPF reference 10.0.13 and genuine Page/BAML generation on Linux; they are build evidence. Native Windows and macOS runs remain pending. GitHub Actions credits are unavailable, so validation runs locally.

These checks do not establish complete WPF control, input, automation, rendering or native timing parity. The broader catalog image contains other partial controls. Decorator and Border remain Partial in the 185-type ledger; no control is promoted to Complete by this slice.

## Recorded results

Portable candidate execution uses the final framework DLL SHA-256 `8edd83a53940ef7fdd4160b2707998a3d04430b291297a04232e7c865fa3a75a`. Baseline and negative development controls are labelled separately; Microsoft WPF builds use its reference assemblies. SDK 11.0.100-rc.2.26504.105 builds the net10.0 products; execution uses .NET 10.0.12 on Linux x64.

| Check | Result |
| --- | --- |
| Strict product, compiler, test and shared-consumer builds | Zero warnings/errors |
| Presentation suite | 1,332 passed; 26 focused new cases; zero failures/skips |
| SDK suite | 321 passed; 32 focused new cases; zero failures/skips |
| Rendering and compatibility suites | 159 Skia and 10 compatibility cases passed; zero failures/skips |
| Genuine WPF-reference callers | Five unchanged methods passed |
| Older RPF caller | Two unchanged methods passed on pristine baseline and updated RPF |
| Genuine-reference lifetime caller | Two methods passed; retired child released with live owner, and throwing-notification graph released |
| Selected final public metadata | Decorator, Border constructor/layout and content/localization metadata match reference 10.0.13 |
| Shared WPF compilation | Sample and dashboard pass; dashboard produces 14 BAML pages |
| Portable CPU sample/dashboard | Real captures, ownership/order assertions and inherited binding edit pass |
| Instrumented generated Linux application | Real Rust host, visible/loaded capture, one close, final unload and completed dispatcher shutdown; owner thread throughout |
| Same-observer allocation comparison | All eight common counts unchanged; new Decorator construction 1,752 bytes; thread and GC controls pass |

The initialization regression is retained as a controlled failure followed by success with the same compiled test actor and exactly one changed runtime file, PresentationFramework.dll. The repair initializes callback-added descendants after the physical notification, subject to current logical and physical ownership. It preserves the first exception and avoids a second subtree traversal. This scoped ordering is not a native WPF timing claim.

Selected raw observations, build-summary excerpts, logs, captures and source/runtime hash inventories are in [records](records). Full local diagnostic build logs are represented by their hashes; files explicitly named `summary-excerpt` contain only their final lines. The caller source and reproducible C# projects remain under `validation`; implementation copies and Microsoft reference binaries are not included in this evidence directory.
