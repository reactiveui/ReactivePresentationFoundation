# WindowsWpf package-selection validation — 2026-10-15

Source checkout: `21500a37c38b2059f3a5d4c3f577f8995c4e50b9`. SDK: `11.0.100-rc.2.26504.105`. Target: .NET 10 Windows WPF reference compilation on Linux. No Windows runtime execution, signing, CI, browser edits or native engine operations.

The original scoped .132 package contains only portable net10.0 Reactive assets. Its Dashboard duplicate-Thickness failure is preserved. Production source already declares the correct dual target shape; native Windows evaluation has `UseWPF=true` and no portable ProjectReference. Existing `ManagedFrameworkInspector` requires Windows package assets for every supported TFM.

For the isolated corrected package, the original portable Reactive DLL/XML were reused byte-for-byte from their real .132 build output. The Windows Reactive DLL was compiled from production source with genuine Microsoft WPF references, strict repository analyzers and warnings as errors. The actual production project then packed both net10.0 and net10.0-windows with `--no-build`, `RPFRuntimeTargetFrameworks=net10.0`, `RPFWindowsTargetFrameworks=net10.0-windows` and `MinVerVersionOverride=0.1.0-preview.0.132`. This is a scoped local validation package, not a published replacement or a full .NET 8–11 package set. Its nuspec and original portable DLL identity are verified.

| Check | Result |
| --- | --- |
| Genuine Windows Reactive source build | Passed, zero warnings/errors |
| Full unchanged Dashboard + control library + staged media/3D source with corrected dual package | Passed WindowsWpf/net10.0-windows, zero warnings/errors |
| Ordinary Microsoft.NET.Sdk app + reusable WPF library baseline | Passed, zero warnings/errors |
| Same projects with only Project SDK attributes changed to RPF.Sdk | Passed WindowsWpf; C#/XAML and genuine Button ControlTemplate bytes unchanged |
| Actual RPF-SDK user library packed and consumed through NuGet by unchanged Microsoft.NET.Sdk WPF app | Passed; Windows Reactive selected transitively |
| C# package/PE/resolved graph assertions | Five consumer graphs pass; Windows DLL selected, no portable WPF runtime packages, original portable DLL preserved |

`receipt.json` records exact sources, package binaries, source clean state, generated assemblies, raw graphs and logs. Fixtures include the ordinary before/after projects and the actual C# metadata assertion program. Their NuGet.Config/global.json preserve the actual local paths used; supply compatible local feed/cache paths when reproducing elsewhere. Keep each experiment's cache isolated.

The full Dashboard source includes the existing browser files unchanged, but this validation does not exercise browser behavior. No RichTextRibbon, browser, SDK or runtime source was altered to suppress duplicate types. The separate original 53-path media/viewport stage remains byte-identical.

Earlier logs remain: an initial dual-feed retry still selected the original global cache because the activation script exported NUGET_PACKAGES; the corrected retry records the explicit isolated cache. A stable UserWidgets fixture package correctly failed NuGet's prerelease-dependency guard, and a premature transitive build reported its absent package. The successful transitive fixture uses a prerelease package version. These negatives are retained rather than treated as product defects.

For the final admission artifact, NuGet.Config is stored as NuGet.Config.txt and nuspec XML as .nuspec.txt, with exact bytes preserved. Restore the original NuGet.Config filename before reproducing these fixtures. The [artifact filename map](artifact-name-map.json) records all renamed paths; historical receipts retain their original source paths.
