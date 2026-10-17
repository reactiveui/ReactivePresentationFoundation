# RibbonControlLength actual-assembly validation — 2026-10-17

The root-verified v327 Release build and actual-assembly run pass the scoped RibbonControlLength checks. One strict .NET 10 build completed in 5.60 seconds with zero warnings and zero errors. One unfiltered TUnit collection replayed exactly 8,682 unique, ordered observations from the preserved genuine capture: 7,271 returns and 1,411 expected throws. All nested values, errors and `InstanceDescriptor` invocation results matched; there were no differences. Identity, source, process-lineage and complete-pristine-restoration checks passed.

| Check | Result | Retained evidence |
| --- | --- | --- |
| Strict Release product build | PASS, zero warnings/errors, 5.60 seconds | `evidence/build/build.log` |
| Focused runner build | PASS, zero warnings/errors, 4.60 seconds | `evidence/actual/focused-build.log` |
| Actual metadata, 30 declared member rows | PASS in `--compare` and `--compare-source`; zero differences and no owner exemption | `evidence/actual/{actual-metadata,comparison,comparison-source}.json` |
| Frozen genuine-observation replay | PASS, exactly 8,682 ordered unique IDs: 7,271 returns and 1,411 expected throws | `evidence/runtime/coverage-audit.json.comparison.json`, full candidate rows compressed alongside |
| Whole-file coverage gate | PASS: both new executable files together 76/76 lines and 66/66 branches; each file also passes independently | `evidence/runtime/gate.json` |
| Actual enum PDB/PE proof | PASS, zero owned methods in both PE and PDB; N/A for executable coverage | `evidence/runtime/gate.json` |
| Identity, lineage and restoration | PASS, actual actor SHA/MVID, paired source checks, live runner process ancestry, full actor/fixture/source checks and restoration | `evidence/runtime/coverage-{audit,manifest,process-tree,restoration}.json` |
| Metadata helper reproduction | PASS, canonical output twice byte-identical; all 71 negative controls independently passed in both comparison modes | `evidence/metadata-helper/{reproduction-receipt,control-receipt}.json` |

The actual Ribbon actor is `System.Windows.Controls.Ribbon.dll`, SHA-256 `c2326f22626cdfdf6dce01f3188d0e19c774e144c4dc21e1e3cb2918a7e663bc`, MVID `27619d2d-a51c-49d1-a3ac-5d059748dca1`. Its paired PDB SHA-256 is `140b92975d79bc446a103b68fb8f6f00ee1ed80461a35c063a75c4d38ba50262`. The full unfiltered Cobertura report has SHA-256 `f004603f122f1411400753e1472ff8292ce5aed8ebff5005528c3da70b86dcb1`; the compressed retained copy decompresses byte-for-byte to that report. The original capture's complete frozen closure is retained at [validation/RibbonControlLengthActualV303/Frozen](../../../validation/RibbonControlLengthActualV303/Frozen), with manifest SHA-256 `3f96a5eff1f5b0e86657d8944c6aeff1d95fd0fdd746aa941e8f98d1d2168d57`.

The runtime used .NET 10.0.12; the original genuine caller was compiled against the official .NET 10.0.13 Ribbon reference and executed against the genuine .NET 10.0.12 runtime Ribbon assembly. Its original caller/host build emitted one MSB3277 assembly-conflict warning. That historical warning remains recorded in the preserved original fixture and does not describe the strict v327 build. A preceding v320 actor matched runtime observations and metadata but missed the converter branch threshold at 42/43; the v327 acceptance above is the final refactored actor and passed the gate.

The scope is the three contracts `RibbonControlLength`, `RibbonControlLengthConverter` and `RibbonControlLengthUnitType` in `System.Windows.Controls.Ribbon`. The strict metadata profile covers 20, 5 and 5 declared rows respectively. The runtime tests one actual, unfiltered TUnit collection and uses the frozen genuine oracle; expected API exceptions are observations, not failed tests. Full nested result and exception content remains in the raw frozen and candidate data. The portable comparison removes recursive `stack` fields only from cloned objects matching the caller's typed diagnostic schema.

The actual scope is limited to these value and conversion contracts. Package integration and loader checks remain separate cohorts. This result does not claim all target frameworks, Windows runtime, clean-main provenance, package acceptance, whole-assembly coverage, or complete Ribbon controls, resources, themes, layout or rendering. Collection-wide coverage totals are context only and do not form an assembly-wide gate.

`inputs/scoped-sources.tar.gz` contains exactly the three scoped final source files, with the exact live-source digests in `inputs/scoped-sources.sha256`. The source hashes also appear in the actual gate. `evidence/runtime/coverage.cobertura.xml.gz` and `coverage-audit.json.candidate.json.gz` preserve the full reports and candidate rows without their uncompressed bytes changing. The current toolchain and external scratch paths in raw receipts identify the recorded environment; they are not portable paths. Runtime actor, runner and scratch results remain under `/workspace/scratch/ribbon-length-v327`; build receipts remain under `artifacts/ribbon-length-v327`.

From this directory, verify retained bundle files with `sha256sum -c SHA256SUMS`. From the repository root, verify the final source snapshot with `sha256sum -c docs/validation/ribbon-control-length-2026-10-17/inputs/scoped-sources.sha256`. The original immutable capture and caller closure are preserved and hash-pinned in the linked Frozen directory. The v320 coverage miss and prior metadata runs are historical evidence only; final acceptance rests on v327.

This documentation bundle was assembled without builds or tests and did not modify product or validation implementation.

Root subsequently built the same Ribbon sources under net8.0, net9.0 and net11.0 with zero warnings and errors (13.27, 10.74 and 10.13 seconds respectively). The additional logs are retained under `evidence/build/`. These are build-only checks; runtime, metadata and coverage acceptance above remains the net10.0 actor.
