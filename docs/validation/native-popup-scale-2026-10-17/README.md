# Linux native popup scale evidence — 2026-10-17

This evidence supports bounded acceptance of Linux popup scaling and geometry at the requested 98% native whole-method line and branch thresholds. It does not establish complete WPF, whole-engine, physical-input, macOS-runtime, or all-platform compatibility. Clipboard work is separate and remains open.

Download the [evidence archive](evidence.tar.gz) and verify its [SHA-256 checksum](SHA256SUMS), then verify the inner `SHA256SUMS` after extraction.

## Retained evidence layout

The sealed evidence bundle uses the following paths relative to its root. Temporary collection paths identify provenance, not durable publication locations.

| Bundle path | Contents and authority |
| --- | --- |
| `results/native-current` | `/tmp/recovery-v1519-native`: ordinary unit run, actual Weston owner and callback runs, actual X11 integrations, build/profile history, and earlier controlled scenario history |
| `results/controlled-final` | `/tmp/recovery-v1530-native`: authoritative nine clean controlled wire scenarios against the final repaired server, each `*-test-first.log` paired with server logs |
| `results/managed-final` | `/tmp/recovery-v1526-native`: current normal production native-library hashes, bounded managed launch receipt, focused results, Cobertura and selected-method gate; also earlier nine controlled runs retained for history |
| `results/managed-strict-final` | `/tmp/recovery-v1543-native`: final strict-build geometry/protocol launchers, verified input hashes, Cobertura and selected-method gate |
| `results/native-gate` | `popup-native-reports-v1530`: FULL27 scope/gate result and raw coverage reports, with large raw reports retained as gzip files |
| `proof/managed-pdb` | Managed PDB/source review from recovery V1417, covering eight modules and 1,100 documents |
| `sources/native` | Exact native crate sources, including the four production files in scope and the native test fixtures |
| `sources/managed` | Selected managed source extensions from the V1443 managed-source snapshot |
| `fixture` | Exact final Rust server and lockfile, managed harness/configuration, coverage gates, and replay/provenance tools |
| `fixture/managed-strict` | Exact Linux-x64-only strict project and configuration, plus the final three test-source copies; validated sources and hashes accompany the fixture |

The bundle's manifest and hashes bind these artifacts. Source snapshots and gate scope are authoritative for what was measured; paths embedded in raw reports refer to the original collection workspace. Verify the bundle hashes before replay or redistribution.

Earlier profile folders were retired losslessly to `/tmp/retired-profiles-v1558`. Full LLVM JSON/LCOV reports are retained as gzip files alongside merged profdata and profile hash manifests. The archive excludes raw `.profraw` payloads; those profiles and the executable binary tar remain local. Hash manifests identify those local inputs without placing every raw input payload or executable in the bundle.

## Results and interpretation

`results/native-gate/whole-method-coverage.json` reports **PASS**, with 804/808 executable lines (99.505%) and 108/110 branches (98.1818%) across the FULL27 whole-method scope. The two remaining branches are the absent callback-entry defense and invalid-wheel-input defense. Managed coverage is separate and does not contribute to the native totals. A platform dead-guard cleanup preserves the macOS predicate and uses the constant true predicate elsewhere; this Linux gate is not macOS runtime evidence.

`results/native-current/unit-first.log` reports 53 passed and three ignored. Opt-in integration entry points can return early in an ordinary unit run, so this result must not be counted as actual integration execution. `wayland-first.log` and `callback-first.log` each record one explicitly enabled actual Weston integration test. `x11-first.log` records three actual X11 tests, including fault-injection cleanup. The Weston run used version 14.0.2, X11 backend, Pixman rendering, scale 2, and a pointer-capable seat. Callback tests call production callbacks explicitly; they do not demonstrate physical pointer delivery.

The nine `results/controlled-final/*-test-first.log` files each report one actual passing test with a fresh server and test process. Scenarios cover shell-v2 subtree recreation, done-before-sync, delayed configure, four nonpositive dimensions, rollback disconnect, and attach-destroy-before-commit. The last also checks subsequent buffer release, replacement/null attachment, and surface destruction. Production sources remain unchanged since the gate; final server changes repair raw listener ownership. Intermediate failures and pre-provenance controlled results remain history. Final server validation also includes the independent V1533 source review; the root orchestrator performed its build and test runs.

`results/managed-final/managed-focused-launcher/stdout.log` reports the earlier 22 succeeded, zero failed, and zero skipped. Its receipt records exit code 0 without timeout against the current normal production native library.

The final strict fixture build is recorded in `results/controlled-final/managed-tests-strict-fourth-build.log`: zero warnings, zero errors, and 7.73 seconds. Three earlier failed attempts remain retained: duplicate editorconfig entries, nine SST1471 constant diagnostics subsequently fixed by constant-only style renaming, and an all-RID disk-copy failure. The successful fixture selects Linux-x64 only; its exact project, configuration, and final three test-source copies are retained under `fixture/managed-strict` with validated sources and hashes.

`results/managed-strict-final/geometry-focused-launcher/stdout.log` reports 10 succeeded and `protocol-focused-launcher/stdout.log` reports two succeeded, each with zero failures or skips against the same current normal production native library. These 12 tests cover the affected classes after the constant-only changes and overlap the earlier 22; they are not 34 distinct tests or a strict rerun of the full earlier selection. `results/managed-strict-final/managed-whole-method-coverage.json` reports 5/5 lines and 4/4 branches, 100% for the selected methods. PDB/source review covers eight modules and 1,100 documents and ties the managed harness to its source snapshot; it does not turn the selected-method coverage into whole-module coverage.

## Replay boundaries

Use the [controlled fixture README](../../../validation/WaylandControlledCompositorV1519/README.md) and retained tooling. The Rust server uses real libwayland-server FFI, cached dependencies, and a pinned Cargo.lock; `memoffset` was fetched transitively during dependency preparation. The server is a narrow protocol peer, not a desktop compositor. Controlled roots use actual SHM surfaces but are not winit owners; actual owner validation is the separate Weston run.

Preserve instrumentation settings, complete whole-method scope, full reports and merged profdata, source checksums, and binary/profile provenance when reproducing coverage. Raw profiles and executable payloads require the separately retained local inputs described above. Keep current acceptance results distinct from retained historical failures. The [geometry guide](../../wayland-popup-scaling.md) records ABI v2 local status 1, unsupported Wayland absolute placement, poll epochs, nested framebuffer lifetime, and failure preservation.
