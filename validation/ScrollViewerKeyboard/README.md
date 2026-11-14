# ScrollViewer endpoint keyboard regression

The same TUnit tests compare native WPF and RPF for Home/End, Ctrl+Home/End,
Shift+Ctrl+End, Alt combinations, prehandled input, and input bubbling from
scrolled content. They check that the other scroll axis retains its offset.
An unrelated key remains unhandled. This is an endpoint-key regression suite;
it does not establish complete keyboard-navigation parity.

Build and run on Windows:

```powershell
dotnet build validation/ScrollViewerKeyboard/NativeWpf/ScrollViewerKeyboard.Wpf.csproj -c Release
dotnet validation/ScrollViewerKeyboard/NativeWpf/bin/Release/net10.0-windows/ScrollViewerKeyboard.Wpf.dll
dotnet build validation/ScrollViewerKeyboard/ScrollViewerKeyboard.csproj -c Release
dotnet validation/ScrollViewerKeyboard/bin/Release/net10.0/ScrollViewerKeyboard.dll
```

Run the portable output on the Fedora development distro:

```powershell
wsl -d RPF-Fedora45-Dev --exec /opt/rpf/dotnet/dotnet /mnt/c/Projects/GitHub/ReactiveUI/RPF/validation/ScrollViewerKeyboard/bin/Release/net10.0/ScrollViewerKeyboard.dll
```

Verification on 2026-11-14: native WPF Windows 9/9, RPF Windows 9/9, and RPF
Fedora 45 WSL 9/9 passed. The portable tests and framework assemblies were
**built on Windows** targeting net10.0, then the identical output was executed
on Fedora using .NET 10.0.13. This verifies Linux execution of the portable
assemblies; it is not evidence of a Fedora source build or macOS verification.

The real Fedora WSLg OperationsDashboard Collection View window also reached
its bottom with Ctrl+End and returned to the top with Ctrl+Home after replacing
PresentationFramework.dll with that Windows-built portable assembly. The
window was focused through its scrollbar before keyboard injection. All
windows launched for this check were closed gracefully afterward.
