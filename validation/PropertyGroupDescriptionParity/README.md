# PropertyGroupDescription parity record

This record documents `System.Windows.Data.PropertyGroupDescription` in `src/RPF.PresentationFramework/Data/PropertyGroupDescription.cs` (frozen SHA-256 `039db469facfbe27f805a0eb456fd39e86b41fa8ee96c17ca943be1f7de22d09`). The implementation uses a private, bounded path helper. Its supported and unsupported path grammar is listed in [`records/worker/path-scope.json`](records/worker/path-scope.json); this is not full WPF `PropertyPath` support.

## Evidence

The independent root rerun is the acceptance result. It built the focused fixtures, then ran the frozen actual product DLL against the canonical caller. The focused tests passed 3/3. The full constructor-aware canonical metadata comparison passed all 19 declared rows (4 constructors, 10 methods, 5 properties). Coverage was collected for the one unfiltered actual product DLL over the whole new source file: 99/99 lines and 70/70 branches, 100%, with no merged reports. Restoration checks covered 145 recursive files and confirmed the original manifest and file set were restored.

The genuine oracle retained 57 rows: 41 matched runtime comparisons and 16 rows blocked by native dependencies. The blocked rows remain recorded as blocked; the Linux `Dispatcher` type initializer calls `user32.dll` when a nonempty genuine `PropertyPath` is constructed. Separately, 26 product-only path observations were checked against public MIT WPF source guidance. They are explicitly source-guided observations, not native runtime equivalence.

The genuine oracle runtime is Desktop 10.0.12. Canonical caller compilation and metadata comparison use the WindowsDesktop 10.0.13 reference pack. The build SDK is 11.0.100-rc.2.26504.105. The source guidance is public MIT WPF v10.0.0, with its license, URLs, and raw-file hashes recorded in [`records/worker/source-guidance-provenance.json`](records/worker/source-guidance-provenance.json). This guidance supports the separately labelled 26-row supplement only. It does not turn the 16 native-blocked rows into runtime matches.

## Reproduction and receipts

From the repository root, rerun the independent review with:

```sh
bash validation/PropertyGroupDescriptionParity/run-focused.sh \
  artifacts/pf-foundations-composed-v42/actor \
  artifacts/property-group-description-root-v42 \
  validation/PropertyGroupDescriptionParity/records/root-v42
```

This writes the run artifacts to the two output locations shown. The committed `records/root-v42` directory contains the independent receipts: source freeze check, build logs, focused test result, canonical metadata, coverage gate and Cobertura report, actual manifest and restoration record, genuine oracle and runtime identity, observations, exception details, and source-guided supplement. Large raw run and coverage outputs are gzip-compressed there. The product build inputs and logs are in `records/product-build-v42` and are also gzip-compressed. The worker's separate `actual-v42b` results and provenance are preserved under `records/worker/`.

The earlier failed compile-only worker attempt remains in `records/worker/attempts/` and `records/worker/actual-v42/focused-build.txt.gz`; it contains fixture compile diagnostics that were repaired without product edits. It is retained as history, not presented as a passing result. The worker handoff, path-scope boundary, source-guidance provenance, and actual-v42b receipts are preserved alongside it.

The product DLL is bound by SHA-256 and MVID in the actual manifest and genuine runtime identity receipt. The independent rerun used the strict actual DLL produced from the frozen source; the product build receipt reports 55.06 seconds, zero warnings, and zero errors. No claim is made here about native Windows UI behavior.
