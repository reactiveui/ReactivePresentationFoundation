# Runtime report — 2026-10-18 00:12 UTC

Publication `d44973f60bc64513087c1cf36c6e0c9f9c7769ae` at `2026-10-18T01:12:08+01:00` (00:12:08 UTC) tests source `eaaa28d5f037798663a4f90a01b07ed118dde0cd`, tree `5f231756d7ce19e1e927db7d9b76b7393fa4e04a`. Report blob: `bef374d246cfe938bf145398c1f50285ad9564e2`; report SHA256: `f90d768d97d5ea70a6a2c4196a7e8f11cd39374e9359bc0d08775bbed057ed8b`. Runs: `upstream-20261018-eaaa28d5-win` and `upstream-20261018-eaaa28d5-linux`. Later main changes are outside this report's tested source.

The report marks the previous 56 distinct analyzer failures resolved. Linux passed the full multi-target Release solution with zero warnings/errors, packed 21 fresh `.674` packages, published the dashboard, passed the non-skipped TUnit probe (1/1), recorded 55 positive fields and exited normally. Coverage of 29.35% lines / 23.19% branches applies only to the dashboard smoke scenario.

Windows passed native and first-party Servo builds. The solution then failed on three missing pinned reference inputs: 8.0.32/net8.0 once and 10.0.13 for net10.0 and net11.0. Version 9.0.21 existed with the expected hash. Pack repeated these failures and added seven cascading MSB4181 failures; only the partial RPF.Core `.674` package was produced. Windows dashboard publish, test, runtime and coverage were blocked. Original reporting-host logs and raw restore graph/cache artifacts are absent.

## Restore correction and pending verification

The existing single multi-version `PackageDownload` item in the tested `build/PresentationCore.GenericForwarders.props` was restricted to empty `TargetFramework`. Installed NuGet targets collect package downloads in inner per-framework evaluations with populated `TargetFramework`. The correction removes that condition and updates the comment; versions, hashes, aliases, file checks and package-dependency behavior are preserved. This is build XML, with no executable C#/Rust production-line or branch change; executable change coverage is inapplicable.

Root applied the minimal correction. Its isolated four-framework fixture generated the original graph, whose validator rejected the absent downloads, and the corrected graph, whose validator passed with exactly three pinned downloads in net8.0, net9.0, net10.0 and net11.0. The actual RPF.PresentationCore production-project graph also passed validation with the same exact three pinned downloads in all four target frameworks. Acceptance still requires separate fresh-cache materialization and hash verification, and a subsequent Windows build/pack/dashboard runtime report. A generated graph alone proves neither package download nor Windows success. The preexisting local graph is local evidence, not the reporting host's graph; Linux's cached pass does not validate declaration correctness. No network, authentication, SDK-corruption or cache-producer cause is established by the report.

## Unresolved acceptance boundaries

Windows clipboard remains **OPEN / runtime acceptance HOLD**, cause **UNKNOWN**. This report did not reach clipboard runtime. The prior `RichTextBox.Copy()` Open / Win32 5 / native -6 failure remains unresolved; AnyDesk was a sampled content owner, not an identified opener or established cause. First-party Servo build success does not verify the external Servo engine or resolve its two popup-completion and three initial-hover failures. The full test suite, physical input/audio, hardware GPU behavior and desktop visual inspection remain unverified by this report.

The next approximate publication check is 2026-10-18 03:12 UTC. This is a cadence estimate; no background polling or automation is installed by this documentation.
