# Authority provenance

- Source authority: `dotnet/wpf` tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
- Selected source path: `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/GestureRecognitionResult.cs`.
- Genuine public caller path: `src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/GestureRecognizer.cs`; `Recognize` and `CriticalRecognize` return collections of the selected carrier.
- Genuine internal producer path: `src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs`; lines containing `new GestureRecognitionResult(confidenceLevel, gesture)` exercise the exact internal constructor.
- Reference authority: `Microsoft.WindowsDesktop.App.Ref` version `10.0.13`, `ref/net10.0/PresentationCore.dll`.
- Runtime authority: `Microsoft.WindowsDesktop.App.Runtime.win-x64` version `10.0.13`, `runtimes/win-x64/lib/net10.0/PresentationCore.dll`.
- Reference source authority: WPF `v10.0.13` `PresentationCore.ref.cs`.
- License: official .NET Foundation MIT license copied as `LICENSE.TXT`.

SHA-256 values for all authority files appear in `MANIFEST.sha256`; the REF, runtime, and selected source hashes are also embedded in `records/metadata-validation.json`.
