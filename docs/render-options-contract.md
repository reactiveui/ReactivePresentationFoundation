# RenderOptions contract

`RenderOptions` now emits WPF-compatible nullable-oblivious metadata for its six dependency-property fields and twelve attached-accessor target parameters. Nullable implementation diagnostics remain enabled.

The declared public API, target/value parameter names and attached-property defaults, enum validators and browsability attributes already matched WPF 10.0.13. Existing tests cover property storage, null rejection, invalid enum values, cache-threshold values and TileBrush browse metadata. The new reflection test checks all eighteen corrected annotations and all twelve `target` parameter names.

The comparison uses genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies and [WPF RenderOptions.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/RenderOptions.cs). Validation evidence records the exact declaration/annotation scope and compiles a nullable-enabled caller with warnings as errors against both reference sets.

`ProcessRenderMode` still retains a managed rendering preference in RPF; WPF obtains the effective software-rendering state through its native renderer. This metadata correction does not close that renderer integration gap or certify hardware/software pixel equivalence. SDK/settings-only migration is unchanged.

The local net10.0 build passed with zero warnings/errors, and all ten selected contract, property, browsability and XAML cases passed. [Raw validation evidence](validation/render-options-nullability-2026-10-22/README.md) records the exact scope.
