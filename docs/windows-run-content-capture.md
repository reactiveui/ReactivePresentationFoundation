# Capture Windows WPF Run content observations

The [standalone Run capture](../validation/WindowsRunContentCaptureV1878/README.md) needs one local Windows x64 run. No Windows observations have been collected. Both projects compiled with zero warnings and errors in private Linux copies using a preview SDK 11 override; the checked-in capture selects stable SDK 10. That compile is not a Windows run or verification of the public Windows command.

Use a clean checkout, Git and a stable x64 .NET 10 SDK on PATH. The same x64 installation must contain **Microsoft.NETCore.App 10.0.13** and **Microsoft.WindowsDesktop.App 10.0.13**. In built-in Windows PowerShell, from the repository root, run:

```powershell
& { Push-Location .\validation\WindowsRunContentCaptureV1878; try { dotnet run -c Release } finally { Pop-Location } }
```

If either exact runtime is missing, return any HOLD archive, then manually install **Windows Desktop Runtime 10.0.13, Windows x64**, from Microsoft's [.NET 10 download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Also install **.NET Runtime 10.0.13, Windows x64** if its exact entry is still missing from `dotnet --list-runtimes`, and rerun. The runner does not install software. A stable SDK 10 is needed to start the bootstrap; if startup fails before an archive is produced, return the terminal diagnostic. No GitHub Actions or credits are required.

Return both files printed at **Return archive** and **Archive checksum**: the ZIP and its `.zip.sha256.txt`, including for HOLD. Output defaults to a unique Windows temporary directory outside the checkout. Preserve the evidence directory until review is complete.

The 20 source-informed cases record readable `Run.Text`, actual `TextRange` content, logical children, old cursor outcomes and derived callbacks separately. Diagnostic reads and callback reentry are part of the protocol, so review their recorded order. The source guide is WPF v10.0.0; execution is pinned to 10.0.13. `CAPTURED_REVIEW_REQUIRED` means collection completed, not acceptance of expected behavior or RPF parity. The capture adds no product-code or production-coverage claim. The full README documents cases, read order, provenance and limitations.
