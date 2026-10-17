# V134 frozen metadata baseline handoff

Root runner and independent graph verification passed; existing current pointer files remain untouched.

- Snapshot: 2026-10-17 00:09 UTC, HEAD 5fe4e064990035c974dcf204b4308ff37853d5e0.
- Scope: same 22 Desktop 10.0.13 references, six own-project Release/net10.0 products.
- Counts: 582/2,428 present names; 7,514 SDK-key and 7,264 strict shape matches/37,100 rows; present-type denominator 11,465; present-type SDK/strict debt 3,951/4,201.
- Queue: 2,428 nodes; 1,557 independently rederived exact prerequisite edges; topological order passes; zero certified complete.
- Full source/build-input capture: 1,290 hashes; before/after HEAD/source equality and 12 producer SHA postchecks passed before FROZEN release.
- Correspondence: 120 SX v130 sources and 274 PC v127 sources match fullsource freeze; v130 six build inputs match; all 12 v130 actor closure DLL/PDB hashes match frozen six outputs. PC v127's historical System.Xaml dependency is explicitly retained as historical, not asserted latest.
- All 34 frozen metadata/evidence inputs, 38 runner/tool guards and 167 core resolver DLL guards pass; copied isolated tool sources/output have separate SHA receipt.

Root CLI from repository root:

```sh
/workspace/toolchains/dotnet/dotnet validation/ApiBaselineV134/runner/bin/Release/net11.0/ApiBaselineV134.dll --verify
/workspace/toolchains/dotnet/dotnet validation/ApiBaselineV134/independent/bin/Release/net11.0/Independent.dll
```

Root mode writes fresh root-audit, root-worklist.json and root-reproduction-result.json. It compares six raw audit reports byte-for-byte and reproduces original-audit-path worklist byte-for-byte. Independently compare public summary JSON with validation/ApiBaselineV134/summary.json and inspect all expected raw report names; root result is recorded in the dated evidence README. The first capture's invocation receipt is preserved as initial-capture-commands.json because root mode writes capture-commands.json with root invocations.

New published candidate files:

- docs/api-parity-baseline-2026-10-17-0009.json and .md
- docs/api-parity-worklist-2026-10-17-0009.json and .md
- docs/validation/api-parity-baseline-2026-10-17-0009/

Proposed current copies are under validation/ApiBaselineV134/proposed-current/. They retain pointer-promotion-pending language; root owns promotion after final review. Existing dated/current/history files were not overwritten.

Strict is shape with RPF.WindowsBase→WindowsBase alias and assembly-independent type names. Raw WindowsBase 79 identity mismatch and physical-forwarding gate remain separate and unresolved. No functional/full WPF parity claim; no product builds, functional tests, Git mutations, network, Python or Microsoft body execution occurred in this worker task.
