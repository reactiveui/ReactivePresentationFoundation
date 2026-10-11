# Local genuine Windows bitmap capture (V810)

Run on your Windows x64 machine from a **clean clone of main**. Your installed **Git and stable .NET 10 SDK x64** are sufficient to start this C# runner using built-in Windows PowerShell. No PowerShell 7 installation is needed. It checks for genuine Microsoft **.NET / Windows Desktop runtime 10.0.13 x64** before building the native harness. An SDK alone may not include that exact runtime. If missing, retain the HOLD diagnostic and manually install Microsoft's matching Windows Desktop Runtime x64 and its required .NET runtime before retrying. The runner never installs software or requests administrator access.

For a new checkout, run these setup commands in Windows PowerShell:

```powershell
git clone --branch main https://github.com/ChrisPulman/ReactivePresentationFoundation.git
Set-Location .\ReactivePresentationFoundation
```

If you already have a clean checkout of `main`, open its repository directory and run `git pull --ff-only` instead. Keep the checkout free of edited or untracked files; evidence is written outside it.

From the repository directory in Windows PowerShell, run this single capture command:

```powershell
Push-Location .\validation\LocalWindowsCaptureV810; try { dotnet run -c Release } finally { Pop-Location }
```

When it finishes, **attach both files printed as `Return archive:` and `Archive checksum:` to this chat**: the `.zip` and its adjacent `.zip.sha256.txt`. Return them even when the receipt says HOLD, so the failure can be reviewed. Keep the original evidence directory until review is complete. If startup fails before these paths appear, return the terminal diagnostic instead.

For a missing runtime, Microsoft's [.NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) list release-specific installers. Select **10.0.13**, **Windows Desktop Runtime**, **Windows x64** and ensure **Microsoft.NETCore.App 10.0.13 x64** is also installed. Do not substitute the latest patch or another architecture. The runner checks both exact runtime entries before capture.

The local `global.json` selects a stable .NET 10 SDK independently of the repository root's SDK requirements. The local empty Directory.Build files isolate the BCL-only runner from product build settings. To enforce a separately supplied full commit SHA, use `dotnet run -c Release -- --expected-commit <full-40-character-SHA>` inside the same command. An optional `--output C:\new\absolute\evidence-directory` chooses a new directory outside the checkout.

The runner binds the run to the actual clean checkout's full Git commit and hashes every tracked source file. It creates a unique absolute evidence directory under your temporary directory and prints the ZIP and SHA256 file to return. Failures during capture also produce a HOLD receipt, command records, logs, inventory and ZIP whenever the output directory is writable. Each child command has a 15-minute timeout, records its real exit status, and keeps separate raw stdout/stderr logs. No GitHub account, token, API, Actions credits, deployment or signing is involved. Normal .NET restore may download Microsoft's exact reference pack from configured NuGet feeds if absent; an offline machine needs the pack already cached. Credentials and environment variables are not collected.

This runs the same `BitmapWindowsCaptureV558` project and unchanged linked `BitmapSizeOptionsParityV552/GenuineCaller/Calls.cs` as `.github/workflows/bitmap-windows-capture.yml`. It retains the original generated runtime configuration, validates its framework names, then pins both generated frameworks to **10.0.13** with roll-forward disabled. It uses the same real WPF implementation and public calls, with the harness's physical **10.0.13 reference-pack check**, five Availability observations before the full four-culture corpus, original exception fields, PDB source checksums, assembly identities and raw results. No substitute native DLLs, oracle patches or replacement expected rows are used. The executed runtime configuration is retained by the harness. The workflow's broader installed-runtime selection is deliberately tightened here to require actual 10.0.13 execution, which is verified again against its receipt.

`CAPTURED_REVIEW_REQUIRED` means observations were collected, not accepted. The 13 bitmap rows remain **HOLD** until the native evidence is independently reviewed. Linux execution cannot supply this native oracle; the runner exits with a clear HOLD diagnostic before attempting capture on Linux. This runner does not run the separate dashboard/clipboard report workflow.

The archive manifest hashes every finalized evidence file except itself; the adjacent checksum hashes the completed ZIP. Build binlogs include local filesystem paths and should be shared with the intended reviewer. The runner compiles validation code into its existing ignored `bin`/`obj` directories and changes only the native harness's generated runtime configuration; tracked product code is untouched.

The [2026-10-17 validation record](VALIDATION-2026-10-17.md) retains the actual compile and Linux rejection results. Windows execution and native review remain pending; these checks make no Windows code-coverage claim.

