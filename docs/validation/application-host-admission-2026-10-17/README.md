# Application host admission integration — 2026-10-17

The accepted final host-admission foundation passed on Linux with actual .NET 10.0.13. Blocking Run and external sessions admit a host once on the creating dispatcher, install the dispatcher context before activation, and defer startup resolution/Show to dispatcher work. Headless startup, overload/window ownership, failure cleanup and browser-dialog disposal vetoes are covered by the [focused fixture](../../../validation/ApplicationHostAdmissionParityV1662/README.md). The [usage guide](../../application-host-admission.md) explains the contract.

| Gate | Accepted final receipt |
| --- | --- |
| Strict framework closure build | 0 warnings, 0 errors; 50.76 seconds (`results/final/framework-first.log`) |
| Focused/regression execution | 79 passed, 0 failed, 0 skipped; child exit 0, no timeout (`results/final/host-focused-second-launcher`) |
| Complete changed-method coverage | 108/108 executable lines and 52/52 branches, both 100%; 98% gates pass (`results/final/host-whole-method-coverage-second.json`) |
| PDB/source identity | Six producer module/PDB pairs and 1,113 source documents verified (`results/final/pdb-review/identity-receipt.json`) |
| Physical closure | Eight physical assemblies verified; missing files/fallback loads rejected |

Coverage selects 12 complete methods and four generated lambdas in Application.cs, ApplicationSession.cs and PresentationRuntime.cs, including shutdown-before-window-pumping guards. Non-executable source lines do not enter the denominator. Whole-assembly percentages are not this gate. The bounded launcher pins dotnet SHA-256 `3502c571a71e45a540a21c62f0a7963c60f5ce34bb039fd9c3ba144d0fcf99e9`.

These are managed host seam tests plus actual production dispatcher/browser-registry cases. They establish no native host execution, operating-system integration, public Startup event, general pack-URI loading or full WPF parity. StartupUri retains the existing exact OriginalString registry policy. The change is an internal foundation around the existing Run contract, with unchanged public metadata; no new raw API projection was needed and no whole-Application metadata comparison is claimed.

## Correction history

The initial v1667 focused run passed 77 of 79 cases and failed the owner-error-message cases. Its 100% measured coverage did not make that run acceptable. Restoring Dispatcher.VerifyAccess in Run preserved the original foreign-owner failure contract; acceptance uses the corrected v1678 actor and its second launcher result. The initial strict build required three failed analyzer attempts before its fourth build passed with 0 warnings and 0 errors in 44.51 seconds. Those logs and the failed test/coverage receipts remain historical evidence, separate from final acceptance.

## Evidence retention and seal status

Final original evidence is /tmp/recovery-v1678-results, frozen sources /tmp/recovery-v1678-sources, and physical actor /tmp/recovery-v1678-actor. Initial results remain under results/initial in the archive. Absolute paths in receipts identify original provenance. The initial actor/source cohort was independently retired under /tmp/retired-initial-host-v1683; its archive hash and source snapshot are retained as historical provenance.

The prepared procedure is /workspace/scratch/seal-host-v1685.sh. It writes a source-only evidence archive, outer and inner SHA-256 manifests, independently extracts/verifies the archive, checks final actor/tool binary pins and retired runner pins, and compares all three final accepted source files. Executable binaries, PDBs, signing keys and raw profiling files are excluded. Physical binary paths are proof pins, not bundled replay binaries. The procedure completed successfully: every inner hash, final actor/tool binary pin, retired runner byte stream and all three accepted production sources were independently verified. Portable verification starts with `sha256sum -c SHA256SUMS` beside the archive, then extraction and verification of its inner SHA256SUMS.
