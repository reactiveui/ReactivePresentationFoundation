# Automated logical-focus evidence

This transcript records the final local gates run on 18 October 2026 after fast-forwarding to upstream commit `3ad92cc105270a4277b00b71c940a34bb7487ddb`. Commands ran serially, with WSL2 limited to two processors. No GitHub Actions capacity was used.

## Focused TUnit gates

```text
FocusManagerTests: total 4, passed 4, failed 0, skipped 0
KeyboardTests: total 19, passed 19, failed 0, skipped 0
KeyboardReentrancyTests: total 21, passed 21, failed 0, skipped 0
InteractionFocusLifetimeTests: total 8, passed 8, failed 0, skipped 0
TwoWayBindingTests: total 7, passed 7, failed 0, skipped 0
FocusVisualRenderingTests: total 1, passed 1, failed 0, skipped 0
FocusManagerCompilerTests: total 2, passed 2, failed 0, skipped 0
```

## Complete TUnit gates

```text
RPF.Presentation.Tests: total 2339, passed 2339, failed 0, skipped 0
RPF.Wpf.Skia.Tests: total 191, passed 191, failed 0, skipped 0
RPF.Sdk.Tests: total 610, passed 609, failed 0, skipped 1
  Expected skip: the symbolic-link fixture runs on Unix without Windows privilege requirements.
RPF.WindowsBase.Tests: total 759, passed 759, failed 0, skipped 0
```

Presentation and Skia ran with Cobertura coverage. Mtpunittestmcp read the generated reports and returned:

| Class or method | Line coverage | Branch coverage |
| --- | ---: | ---: |
| `System.Windows.Input.FocusManager` | 83.21% (114/137) | 79.73% (59/74) |
| `SkiaVisualRenderer.RenderFocusVisual` | 100% (12/12) | 100% |

The raw ignored coverage reports were captured immediately before the final upstream sync, when the focus implementation was unchanged at `f73ebf9d7058865277c1eb00fb955af8ef132d1a`. The full suites above were rerun after the sync. These hashes identify the exact coverage reports used for the figures:

```text
548ec4af3a32cf56ab4717fdde9ec6c12049103c02f3a27ba1098cd07a4006be  presentation-final.cobertura.xml
1c3ae4fdd6ab85bdd06964d91189477d26d2f3e92642eb35a6ece7d3b13bd277  skia-final.cobertura.xml
```

## Shared-source build matrix

The current repository compiler built the linked sample with zero warnings and zero errors:

| Target | Backend | Managed assembly SHA-256 |
| --- | --- | --- |
| Windows `net10.0-windows` | Microsoft WPF | `da44f8c6f9ae2db0db2e3ae0622194898df951747164510e72bf2441346eab5a` |
| Windows `net10.0/win-x64` | Portable RPF | `6d9d21ef9839600fed502de3d9ef1668abb833efa08aea8c35d927c7aa684a41` |
| WSL2 Linux `net10.0/linux-x64` | Portable RPF | `429a3c71d75be728dc5d315325f2c1081f24c8bd382f8cf13408834867b888a8` |

Runtime execution passed the deterministic `--full` receipt on native Windows WPF, Windows Portable RPF, WSL2 X11/XWayland and WSL2 native Wayland after that final upstream sync.

Representative final build commands:

```text
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -m:1
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -m:1

DOTNET_PROCESSOR_COUNT=2 dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 -p:DirectoryBuildPropsPath=validation/KeyboardFocusSample/Wsl.Isolated.props -p:RPFCompilerPath=/tmp/rpf-keyboard-navigation/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll -m:1 --no-restore
```

Screenshot hashes are in [SHA256SUMS](SHA256SUMS).

