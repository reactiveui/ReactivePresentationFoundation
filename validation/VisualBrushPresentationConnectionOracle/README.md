# Brush presentation connection oracle

Runs TUnit against genuine Windows WPF 10.0.13, with runtime roll-forward disabled.

The tests compare manual layout of collapsed and explicitly visible, unshown Window subclasses, collapsed Window layout through VisualBrush, and layout validity after the IsVisible property notification. The visible fixture overrides the default metadata so no native window is shown. The property notification probe deliberately invokes the protected FrameworkElement callback: setting the read-only property key does not update WPF's separate effective-visibility cache.

Verified on Windows 2026-11-05: 3 passed. The initial external run is recorded in `C:\Temp\RpfBrushLayoutOracle20261105\results\Oracle_net10.0-windows7.0_x64.trx`.

```powershell
dotnet build validation/VisualBrushPresentationConnectionOracle/Oracle.csproj -m:1 --disable-build-servers
dotnet validation/VisualBrushPresentationConnectionOracle/bin/Debug/net10.0-windows/Oracle.dll --progress off --report-trx
```
