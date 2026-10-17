# Windows clipboard repair — 2026-10-17

Root's actual V520 and V527 read-only gates accept the bounded native clipboard source change: **143/145 changed logical lines (98.6207%) and 32/32 branches (100%)**. The canonical focused Rust run passed **21 tests**, with 14 existing tests filtered out. **Actual Windows runtime behavior remains HOLD.** This is Linux deterministic execution of the production policy, adapter and packet code, with injected syscall addresses; it is not a Windows clipboard replay, Windows link result, dashboard rerun or release acceptance.

## Cause and repair

The reviewed `clipboard-win` route opens the clipboard with `OpenClipboard(NULL)`. The documented Win32 empty/publication ownership contract makes that ownerless route unsuitable for subsequent publication. This establishes a source-level cause and repair; the historical native `-2` return did not identify which syscall failed and is not retrospectively assigned a syscall identity.

The repair uses a hidden `STATIC` window owned by the calling thread, held in thread-local storage. It prepares all packet representations and registers formats before destructive publication, then performs one owned open, one empty, all writes and one close. Open contention alone is retried: 11 attempts with at most ten 10 ms sleeps (100 ms requested delay). Destructive writes are not retried. A successful `SetClipboardData` transfers global-memory ownership; failed publication retains cleanup responsibility. Deterministic tests cover transfer and cleanup, failure ordering, CF_HTML UTF-8 byte offsets, and PNG/BMP packet preparation, including strided bitmap rows.

Stage diagnostics distinguish registration `-4`, owner creation `-5`, open `-6`, empty `-7`, write `-8` and close `-9`, preserving primary errors and secondary close errors. Registration and owner/open failures preserve the existing clipboard contents. Once empty succeeds, a later failed write can leave partial contents; this is an explicit Win32 publication limitation.

## Coverage scope

| Complete new production portion | Covered/total logical lines | Covered/total branches |
| --- | ---: | ---: |
| `windows_transaction.rs`, before first exact test marker | 34/34 | 8/8 |
| `windows_api.rs`, before first exact test marker | 77/77 | 20/20 |
| `windows_packet.rs`, before first exact test marker | 32/32 | 4/4 |
| Explicit unobserved `clipboard.rs` TLS/Windows forwarding lines 23 and 124 | 0/2 | 0/0 |
| Operational changed-source total | **143/145** | **32/32** |

The complete production portions are inventoried, rather than selecting only hit lines. Hash pins and exact test-tail checks protect their boundaries. `windows_sys.rs` contains ABI declarations and address/constants wiring, with no added executable Rust bodies. Its compile evidence does not turn Win32 calls into observed runtime coverage. The baseline `clipboard.rs` residual is unchanged against the frozen Git-main source (SHA256 `8bbff6f7aa43818f1e601a56ed52b3a3c2d6016db3a4cb03d11004fa142be006`). No whole-file coverage claim is made about that existing file.

Test code is separate: 423/423 lines and 46/56 branches. Full unfiltered export context is 3,302/209,116 lines and 302/17,309 branches. Those context totals are not an assembly-wide acceptance gate. All **1,160 raw lexical filename records** remain present. Lexical aliases are distinct exported records, not independent physical files; the gate preserves their names and does not normalize, merge or drop them.

## Collection and independent source proof

The stable-toolchain canonical Cargo focused run and the coverage run are separate evidence. Branch instrumentation used test-only `RUSTC_BOOTSTRAP=1` and `RUSTFLAGS='-C instrument-coverage -Z coverage-options=branch'`. The receipt binds one compiled test binary, one execution of that binary, one test profile, one merged run, 21 passing tests and zero collector exclusions. Build-process profiles were not merged. This instrumentation configuration is not a shipping build recommendation.

[The original collection receipt](evidence/actual/coverage-receipt.json) pins the actual binary, profile, LLVM tools, logs, eight product source files, raw JSON/LCOV bytes and ordinal raw filename inventory. Original absolute paths are retained as provenance; the retained compressed exports reproduce the exact decompressed bytes. The compiled test binary and tool binaries remain at their receipt paths, rather than being duplicated here.

The gate independently checks physical JSON segments against LCOV DA lines, filtered complete function-branch multisets against all exported file branches, LLVM 23 instance unification against exact BRDA outcomes, and LCOV function-group summaries against JSON summaries. Retained LLVM 23 exporter source supports those transformations. JSON branch field 8 is region kind, not a folded flag. The full context and separate declared summaries remain checked. This two-layer source proof is distinct from trusting summary percentages.

[V520 actual output](evidence/actual/clipboard-gate-v520.log) and [V527 actual output](evidence/actual/clipboard-gate-v527.log) both pass with the same source hashes and denominators. V520's exact gate snapshot is retained separately; the V527 source capsule reflects the later optimized array-index implementation.

## Negative controls

Root's V541 negative-control run compiled under strict analyzer settings and passed all **nine mutation groups** (exit 0). The [overall log](evidence/actual/controls-v541/clipboard-controls-v541.log) and [exit receipt](evidence/actual/controls-v541/clipboard-controls-v541.exit) are retained with each of the nine [control logs and receipts](evidence/actual/controls-v541/controls/). The [control source capsule](evidence/actual/controls-v541/source/validation/DashboardClipboardRepairV434/CoverageControlsV525/) snapshots the current `Controls.cs` and its README after the five async-style fixes. That README records the nine mutation descriptions.

To avoid nine unnecessary copies of the 50+ MB JSON reports and 18 MB LCOV reports, the complete per-control fixture outputs remain at `/tmp/clipboard-controls-v541/control-01` through `control-09` (`.json`, `.lcov`, `.log`, `.receipt.json`); source root and original receipt paths are recorded in the retained receipts. The root can reproduce the run from those fixture paths and the source capsule. Earlier strict-compilation attempts V530, V533 and V538 remain retained under `evidence/history/` as historical failures; V541 is the passing result.

## ABI and remaining external observations

[The ABI metadata-only wrapper](evidence/actual/clipboard-abi-v497.rs), [log](evidence/actual/clipboard-abi-v497.log) and exit receipt record a Linux Rust `--emit=metadata` compile with exit 0 and 36 dead-code warnings from the nonshipping wrapper. This checks declarations/types at the compiled boundary. It supplies no actual Windows link or runtime result.

The latest dashboard report is retained verbatim at [LiveTestingErrors.md](evidence/actual/dashboard-report-v434-LiveTestingErrors.md), SHA256 `763751d4b4b4655957f5187ce345e54e1b496e3c62a37255274d0d3fc20c5099`. It reports the 17 CodeAnalysis qualifications resolved; the same five external Servo engine failures remain open. Neither that report nor this native deterministic run establishes a successful Windows clipboard replay after this repair. The original source-validation/dashboard clipboard tests remain unchanged; this documentation pass did not run them.

## Retained evidence

`evidence/source-frozen/product/` contains the eight pinned source/build-manifest files. `evidence/source-frozen/validation/` contains the source-only harness/gates and LLVM mapping references. Embedded preparation READMEs retain their original pending/HOLD language as historical records; the actual root logs above establish only the acceptance described here. `evidence/actual/` retains original collection, stable focused tests, metadata ABI, source guards and actual gates, including bounded earlier attempts rather than silently substituting success. Original failure logs remain evidence of the failed attempts, not current failures.

`evidence/raw/` preserves the full unfiltered LCOV, JSON, single test profile and merged profile compressed without changing their decompressed bytes. The JSON gzip is approximately 5.1 MiB despite maximum gzip compression; preserving one complete original raw export takes precedence over a nominal 5 MB size preference. `SOURCE-SHA256SUMS` covers retained source capsules; `RAW-SHA256SUMS` pins decompressed raw bytes; `SHA256SUMS` covers all retained files other than itself.

From this directory, verification requires no build or test:

```sh
sha256sum --check SHA256SUMS
sha256sum --check SOURCE-SHA256SUMS
find evidence/raw -name '*.gz' -exec gzip --test {} +
while read -r expected archive; do
  actual=$(gzip -cd "$archive" | sha256sum | cut -d ' ' -f 1)
  test "$actual" = "$expected" || exit 1
done < RAW-SHA256SUMS
```

No actual Windows clipboard replay pass is recorded. The ABI wrapper still has 36 known dead-code warnings. No new Windows behavior or dashboard execution should be inferred from this documentation update.
