# LocalWindowsCaptureV810

A runner that captures bitmap size option behavior from real WPF on a Windows PC, without GitHub Actions.
It records the checkout, builds the capture project, runs it and packs the output into a ZIP file.

## Run it

Use a clean checkout. The output goes outside the repository.

```powershell
Push-Location .\validation\LocalWindowsCaptureV810; try { dotnet run -c Release } finally { Pop-Location }
```

The runner stops early on a system that is not Windows x64.

**It cannot complete today.** `Program.cs` needs `validation/BitmapWindowsCaptureV558` and
`validation/BitmapSizeOptionsParityV552`, and neither folder is in the repository.
The workflow `.github/workflows/bitmap-windows-capture.yml` uses `tools/BitmapWindowsCaptureV558/Capture.cs` instead.

A failure means a prerequisite is missing or the capture did not finish.

You need Git, the .NET 10 SDK x64 and the Windows Desktop runtime that `Program.cs` names.
