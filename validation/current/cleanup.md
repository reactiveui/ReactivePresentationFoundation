# Repository cleanup, 24 October 2026

> Later change (3 December 2026): the harness folders of completed cohorts, `history.zip`, its manifest and `RestoreHistory.cs` were removed from the working tree. The [catalog](../COHORTS.md) records every cohort and how to recover it from the Git history. The figures below describe the October cleanup.

The initial repository audit measured approximately **194.7 GiB** of logical file lengths. After cleanup the checkout measures **17,879,683,657 bytes (16.65 GiB)** across 154,671 regular files, including Git history. One repository link was skipped. These are file-length totals, not physical free-space measurements; sparse files, compression and hard links affect physical allocation. The replacement Fedora WSL2 disk is outside the checkout and excluded from these totals.

The final applied pass removed **23,429 generated files / 41,523,368,036 bytes (38.67 GiB)**, protected 119 tracked candidates, skipped one link and reported **zero unremoved files**. Earlier applied passes also cleaned the nested Linux checkout's outputs and root outputs; the final pass includes regenerated test/build files, profiling traces, Cargo caches and accumulated Cobertura reports. Build/compiler servers were shut down first. Current detailed reports were backed up outside the repository before removal.

## Source protection and history

- Git HEAD and index paths remained protected, including staged-only paths and paths staged for deletion. The final Git deletion set is exactly the history manifest: **5,016 files**, all under `validation/`; zero tracked deletions elsewhere.
- Historical receipts totaling **339,754,964 bytes** are stored losslessly in the **19,300,075-byte** `validation/history.zip`. All 5,016 members were read back and matched to manifest lengths and SHA-256 values again after final cleanup. Archive SHA-256: `e62fe94bfefc1887ff49a098383a2d565f4e268b321304aff864f57cb761c054`.
- The catalog covers all 550 original cohorts. Sources, projects, scripts, fixtures, licenses and 231 directly referenced records remain loose. Historical results retain their original scope; they are not relabelled as current passes.
- Nested Git sources, restored NuGet packages, downloaded toolchains/reference assemblies and development inputs remain available. Old Ubuntu/RPFLocal distributions were retired only after the approved Fedora migration and preservation checks.

## Repeatable maintenance

```powershell
dotnet run tools/CleanUp.cs                   # preview
dotnet run tools/CleanUp.cs -- --apply        # apply while builds/apps are closed
dotnet run validation/RestoreHistory.cs -- <cohort>
```

The cleaner removes recognized individual outputs, rejects linked paths, preserves unknown files and fails closed on Git errors. See [cleanup behavior](../../docs/repository-cleanup.md). Restoration verifies paths and checksums and refuses to overwrite differing files.

Final safety verification: **24 passed on Windows**; **22 passed and two explicit Windows-only skips on Fedora**, both .NET 10/11 targets with matching utility builds. Positive/negative fixtures cover source/index protection, restored package inputs, Cargo markers, profiling/coverage outputs, links/nested repositories, locked-file reporting and archive restoration boundaries. See [Windows](windows.md), [Linux](linux.md) and [WSL2 setup](wsl2.md) for the freshly executed framework and native gates.
