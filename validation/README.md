# Validation sources and history

For a repeatable Fedora 45 KDE test machine, start with the [Windows WSL2 setup guide](../docs/fedora-wsl2-setup.md). It covers fresh installation and checksum-verified reference-image replication across Windows hosts.

The [catalog](COHORTS.md) maps all 550 original cohorts to retained guides and archived records. Executable sources, projects, scripts, source extracts, licenses, compressed actors and binary fixtures remain loose.

Current disk and source-protection results are recorded in [cleanup](current/cleanup.md). Current retest evidence is recorded in [Windows](current/windows.md), [Linux](current/linux.md) and [Fedora KDE WSL2 setup](current/wsl2.md). These receipts distinguish completed tests, failures, skips and remaining work from historical results.

`history.zip` losslessly stores 5,016 historical receipt/log files (339,754,964 original bytes; 19,300,075 archive bytes). [history-manifest.tsv](history-manifest.tsv) records original relative paths, sizes and SHA-256 values. Every member was read back and verified before removing its loose copy. 231 records with direct external path references remain loose.

Restore all evidence before running historical scripts, or restore a selected cohort:

```powershell
dotnet run validation/RestoreHistory.cs
dotnet run validation/RestoreHistory.cs -- GeneratedPageNames
```

Restoration rejects unsafe member paths, linked directories/files, checksum mismatches and overwriting differing files. Matching files remain unchanged. Restored historical files appear as untracked files; keep new results under ignored `artifacts/`.

Historical scripts may require original frozen actors and `/workspace` toolchains. PASS/HOLD/failure observations refer to their original source commits and environments. They establish scoped evidence, not complete WPF, native AOT, rendering or platform support. Current acceptance requires freshly built tests and explicit platform probes. Reusable source-backed entry points include [GeneratedPageNames](GeneratedPageNames/README.md), [CollectionViewWorkspaceSample](CollectionViewWorkspaceSample/README.md), [Viewport3DParitySample](Viewport3DParitySample/README.md) and Windows-only [bitmap capture](BitmapWindowsCaptureV558/README.md).
