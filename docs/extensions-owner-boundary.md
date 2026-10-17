# Portable System.Windows.Extensions ownership

The reviewed Portable loader accepts one physical `System.Windows.Extensions` owner with the official assembly identity and the pinned Windows runtime asset bytes for the application's target framework. It checks the application's `.deps.json` owner as well as the selected DLL. Lowercase and uppercase assembly requests take the same validation path.

The accepted source boundary is `WpfCompatibilityHost.Run` and the private build task's public `ValidateExtensionsOwner.Execute`. In the retained Linux .NET 10 test, 45 loader cases and 51 task cases passed their expected return or rejection checks. These cases use real complete official DLLs with authored dependency graphs; they establish bounded source behavior, not acceptance of every NuGet graph or a shipped package integration.

The allowed assembly identity is `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`. The pinned inputs come from System.Windows.Extensions 10.0.13:

| Consumer target | Official Windows runtime asset used |
| --- | --- |
| net8.0 | `runtimes/win/lib/net8.0/System.Windows.Extensions.dll` |
| net9.0 | `runtimes/win/lib/net9.0/System.Windows.Extensions.dll` |
| net10.0, net11.0 | `runtimes/win/lib/net10.0/System.Windows.Extensions.dll` |

For the loader, an approved package graph has exactly one `RPF.System.Xaml` runtime entry at `lib/<consumer-target>/System.Windows.Extensions.dll`. A bounded source/project reference graph can instead have one `System.Windows.Extensions/...` library of type `reference` with an app-local asset. Competing owners, runtime-target providers, unreviewed targets, mismatched identities and incorrect bytes are rejected. Preloading the generic official owner in the default load context does not replace the reviewed app-local owner.

The private build task validates restored compile/runtime entries, resolved references, generated deps and publish files through its `Assets`, `References`, `Deps` and `Publish` phases. It reports ownership failures as `RPF0011`. A native `WindowsWpf` backend or `UseWPF=true` is rejected. Resolve the competing package's compile and runtime assets at its reference or isolate the applications; the policy does not silently override another provider. The package targets currently require ordinary untrimmed publishing and reject single-file, AOT and ReadyToRun publishing. Those targets are retained integration inputs pending their own package-consumer gate.

`XamlAccessLevel` has one external owner through a forwarder; no Microsoft implementation is copied into an RPF declaration. The upstream DLL is retained whole. This ownership result does not establish native Windows features or security enforcement. The separate [ambient contracts guide](xaml-ambient-contracts.md) records the original raw metadata failure and the narrowly pinned getter-attribute policy.

See the [validation record](validation/extensions-boundary-2026-10-17/README.md) for the complete matrix, byte/MVID restoration, one unfiltered coverage report, exact hashes and limitations. Executable source coverage is 54/54 lines and 50/50 branches for the whole loader policy, 99/99 lines and 96/96 branches for the whole task, and 158/158 lines and 160/160 branches for both new files plus changed loader routing.
