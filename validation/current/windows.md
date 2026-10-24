# Windows validation, 24 October 2026

**Final canonical verification passed.** Source includes remote main through `f029c1d7ea1d2ca4086720056279c0d4c64c59c4` plus this cleanup change-set. SDK: `11.0.100-rc.2.26504.105`; applications and solution libraries target .NET 10 and .NET 11. The durable handoff records the final implementation commit.

| Gate | Final result |
| --- | --- |
| Merged Release solution build | Zero warnings and errors; initial bounded rebuild 16m03s, subsequent canonical rebuild passed. |
| Complete configured solution suite | **15,993 passed, 0 failed, 30 platform/device prerequisite skips; 16,023 total**, 9m39.870s. All 43 compiled modules, including the signing-tool tests. [Module counts](windows-final-modules.tsv). |
| Presentation | **5,431 passed per target**; one native-dialog prerequisite skip per target. Fresh dispatcher ownership covers keyboard navigation and cross-thread CollectionView tests. |
| Skia WPF rendering | **408 passed per target**, zero failures/skips. |
| SDK | **855 passed per target**, zero failures/skips. |
| Signing tools | **16 passed**, zero failures/skips. |
| Packaged application matrix | **5 passed in each of four routes**: .NET 10 portable/native WPF and .NET 11 portable/native WPF; zero skips. The common smoke host targets net10.0 while the published applications use the selected target. |
| Cleanup/restoration/module-discovery safety | **12 passed per target, 24 total**, zero failures/skips. Both utilities are compiled for the matching test target. |
| Package feed | All **39** first-party packages produced at `0.1.0-preview.0.1215`, including `RPF.Gpu`. |

```powershell
dotnet build RPF.slnx -c Release --disable-build-servers -m:1
dotnet run tools/Build.cs -- pack
dotnet run tools/Build.cs -- verify --skip-pack
dotnet test --project "$PWD/validation/CleanupSafety/CleanupSafety.csproj" -c Release --max-parallel-test-modules 1
```

The final `verify --skip-pack` exited zero after preparing consumers, building the guide and binary-contract fixtures, executing the full suite with coverage, and exercising all four application routes. The final safety run also passed after Cargo and generated Cobertura recognition and the BCL-only cleanup utility's dependency-file setting were added.

## Corrections established by the retest

- Four genuine Linux D-Bus integration methods now use method-level `RunOn(OS.Linux)` guards; all 42 portable AT-SPI cases still execute on Windows.
- Two Wayland protocol lifetimes now retire safely: queued configure events cannot acknowledge a destroyed surface, and queued cancellation cannot destroy a replaced clipboard source twice. Six portable regressions pass per target; the complete Wayland suite has 43 passed and four Linux-only skips per target. Linux live gates exercise both repairs.
- Keyboard and CollectionView tests now own a fresh dispatcher and preserve it across asynchronous assertions. Existing priority, ordering and focus assertions remain intact.
- The decoration test classifier now respects exact invariant color channels when identifying antialiased foreground bands. Positive/negative regressions and inherited Arial40 assertions were added; geometry/area tolerances were retained. No production rendering correction was required.
- Native rich-text smoke checks compare hyperlinks with the actual Windows `SystemColors.HotTrackColor`; portable checks retain their own palette contract.
- Package READMEs, the GPU package inventory, a duplicate bootstrap import and omission of tooling tests from canonical module discovery were corrected.

The final application probes share one named TUnit `DesktopSession` constraint. A repeat had exposed a native .NET 11 clipboard/focus race while five GUI applications ran concurrently: two of three controlled concurrent runs failed, while the dashboard alone passed three times and all five serial probes passed three times. Serialization fixes the shared desktop setup without retries or changed assertions. The complete final canonical run above includes this setup and both Wayland lifetime repairs.

## Earlier attempts and infrastructure

The initial baseline run was **15,734 passed, 11 failed, 26 skipped**; [initial module counts](windows-initial-modules.tsv) remain separate. Its failures were eight Linux-only daemon cases, an unprepared packaged fixture, and two decoration-classifier cases. These are superseded by the successful current gates above, rather than relabelled as initial passes.

Cleanup initially damaged repository-local NuGet package contents. The utility now preserves directories marked by `.nupkg.metadata`; regression tests cover this. Retained archives were preserved/re-extracted, three affected ReactiveUI packages were reinstalled through NuGet, and stale derived restore files were backed up and replaced with authentic fresh NuGet output. Normal restore/build then passed on both targets. The package command encountered memory exhaustion after 28 packages; the remaining 11 were packed with `--no-build` from the already successful strict solution build, without suppressing diagnostics.

Host memory exhaustion interrupted earlier Windows/WSL attempts. The two explicitly approved Windows user services were restarted successfully with startup settings unchanged. Fedora was stopped between phases. Coverage analysis was temporarily paused during compilation and resumed afterwards; incomplete attempts are not accepted as passing evidence.

Mtpunittestmcp measured the **initial** coverage union at 72,578/109,645 lines (66.19%) and 37,213/62,637 branches (59.41%). That historical measurement includes test-launched helper assemblies and is not final patch coverage. Current regenerated reports remain under ignored `artifacts/test-results/`. These tests do not establish universal WPF or whole-framework Native AOT support.
