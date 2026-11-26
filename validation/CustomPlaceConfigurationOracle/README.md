# WPF 11 custom-place configuration

This Windows-only TUnit oracle makes genuine WPF configure a fake `IFileDialog` without opening desktop UI. It resolves two real temporary directories to Windows Shell items, records their filesystem names and `FDAP` insertion positions, and observes custom collection callbacks. The Desktop runtime is pinned to 11.0.0 with roll-forward disabled.

The six cases preserve the earlier temporary `rpf-places-probe` diagnostic as assertions:

| Case | Expected calls after title, name, options |
| --- | --- |
| Two directories | First, then second, both with insertion position zero |
| Replace collection in SetOptions | Second only |
| Nonempty collection containing an empty path | Enumerator acquired; no place added |
| Empty collection | No enumerator acquired |
| Replace collection in original Count getter | Original first directory, after Count |
| Null collection | No place added |

The count-replacement case establishes that WPF retains the original collection while reading its count and enumerating it. The options-replacement case establishes that the collection is read after native options configuration. Path names in assertions are fixture leaf names, so results do not depend on user profile or temporary directory location.

Run separately on Windows with the .NET 11 GA SDK and Desktop runtime:

```powershell
dotnet run --project validation/CustomPlaceConfigurationOracle -c Release -- --minimum-expected-tests 6 --zero-tests-policy strict
dotnet run --project validation/CustomPlaceConfigurationCandidate -c Release -- --minimum-expected-tests 6 --zero-tests-policy strict
```

`CustomPlaceConfigurationCandidate` links the exact assertion source against RPF and invokes its internal Windows backend configuration method. Genuine WPF instead exposes configuration through the nonpublic `CommonItemDialog.PrepareDialog` method. The fixture deliberately uses reflection and a fake COM vtable as diagnostic instrumentation; it does not establish Native AOT support for this instrumentation.

The fake `QueryInterface` accepts every interface ID and uses inert reference
counting. It is limited to the exercised configuration paths and is not a
general COM implementation or evidence of interface and lifetime correctness.

For coverage inspection through Mtpunittestmcp, append `--coverage --coverage-output-format cobertura --coverage-output custom-places.cobertura.xml` and inspect the generated report. An empty report is not coverage evidence.

Verification on 2026-11-26: genuine WPF 11.0.0 and the freshly built RPF Windows candidate each passed all six cases with no skips. Mtpunittestmcp inspected the candidate's Cobertura report: `WindowsFolderDialog.Configure` had 100% line coverage, while `ConfigureItemDialog` had 86.67% line and 64.29% branch coverage. The WPF run produced an empty coverage report because its framework assemblies were not instrumented; its six successful assertions are the oracle evidence.

Fedora 45 WSL with the GA .NET 11.0.0 host additionally passed all 29 `GtkFolderCustomPlacesProbeTests` and the two empty/nonempty Windows-backend collection tests, without skips. This reused the existing `/home/rpf/rpf-sequential-changed-20261126/bin/RPF.Presentation.Tests/debug_net11.0/RPF.Presentation.Tests.dll` artifact from an earlier source snapshot, rather than rebuilding the current working tree. It does not verify current native GTK changes or the new Windows-only paired fixture on Linux. macOS was not verified.

These assertions establish configuration order and collection behavior. They do not establish visible Shell sidebar ordering, place navigation, modal dialog behavior, or Linux/macOS native UI parity. RPF's `WindowsFolderDialogConfigureTests.CustomPlaces` separately covers empty/nonempty enumeration, and `GtkFolderCustomPlacesProbeTests.Count` covers count-before-enumeration, empty lists, and count failure propagation without GTK windows. Linux native sidebar ordering remains under investigation.
