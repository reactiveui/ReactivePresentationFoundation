# Clipboard logical-source coverage gate

`Gate.cs` is a .NET 10 file-based app. It reads source, full raw LLVM LCOV/JSON,
and a SHA256-pinned collection receipt. It never runs Rust or a collector. Exit 0
means only that the changed-logical-source operational coverage gate passed;
the printed Windows runtime HOLD remains in force.

The gate inventories the whole production portion of `windows_transaction.rs`,
`windows_api.rs`, and `windows_packet.rs`, before each first exact `#[cfg(test)]`
line. Reviewed full-file SHA256 pins and exact EOF test-tail checks prevent a
cutoff moving over product code. Inline test helpers and `windows_api/tests.rs`
are counted separately. No collector source/region exclusions are permitted.
The raw report retains all dependency and existing-product context, including
the old `clipboard.rs`; no whole-file coverage claim is made about that file.

The v494 strict build and source proof passed, then actual validation stopped
at `duplicate LCOV file`. The source-only v496 repair preserves LLVM's raw
absolute lexical filename as the record key in both LCOV and JSON, including
the ordinal-sorted filename hash. The retained exports contain 1,160 logical
records with distinct raw names; these are not 1,160 independent physical
files. In particular, wayland-backend-0.3.17's `src/client_api.rs` and
`src/rs/../client_api.rs` are distinct exported records for aliased source
paths. Normalizing them with `Path.GetFullPath` incorrectly merged their keys.
Exact duplicate raw keys still fail, and no record counts or coverage counts
are merged. Owned source lookups still require their exact canonical absolute
paths and retain their source hash, physical mapping and cutoff checks. Full
context, physical DA/BRDA detail checks, separate declared summaries and all
receipt pins remain required.

The retained `/tmp/dashboard-coverage-receipt-v464.cs` generator already hashes
ordinal-sorted raw JSON filenames without normalization. This repair therefore
does not require a new receipt or alter raw reports, receipt bytes or frozen
source pins. Read-only recomputation confirms 1,160 distinct raw JSON filenames
and the existing receipt's filename hash
`460806507e0f515a6bc34266070f46fc153bbd6cbd9f742f79feab9e2f2272bb`.
Strict rebuild and actual validation of v496 remain pending the
root executor; no passing gate result is claimed.

The v498 strict build passed, and actual validation advanced through source
proof and physical line mapping before stopping at
`JSON/LCOV true branch mismatch: windows_transaction.rs:67`
(`/tmp/clipboard-gate-v498.log`). The source-only v500 repair retains the
line/column/original-position ordering and also replays LLVM 23 LCOV
`combineInstanceCounts`: with unified function instantiations, all branches
with the same expansion path are summed before pair and outcome indices are
assigned. Expansions remain rejected, so that path is exactly the start
line/column. At line 67, zero-based JSON branch records 4 and 8 are
`[67,20,67,43,1,21,0,0,4]` and `[67,20,67,43,1,20,0,0,4]`.
They correspond exactly to `BRDA:67,0,0,2` and `BRDA:67,0,1,41`, not two
separate LCOV pairs. The repair preserves every complete nine-field record
(including region kind), sums both outcomes, checks both exact hits and the
resulting complete pair inventory, and reports pair index, outcome index,
expected/actual hits and original JSON record on a mismatch.

The official JSON exporter `renderBranch` fields are start line/column, end
line/column, true/false counts, file ID, expanded file ID and region kind.
Field 8 is **not** a folded flag. Folded flags are absent from this JSON schema;
`renderFileBranches` does not filter them. However, `renderFunctions` renders
all covered functions and passes their branch records through
`renderBranchRegions`, which retains exactly `!TrueFolded || !FalseFolded`.
The LCOV exporter applies that same predicate before unification.

The v509 strict build and owned helper branch maps passed, then full context
validation stopped at ahash `fallback_hash.rs:177:12`, whose file JSON branch
`[177,12,177,26,0,0,0,0,4]` has no LCOV pair. The source-only v511 repair
constructs an independent multiset from the complete function-level branch
inventory, resolving each record through that function's `filenames[file ID]`.
Matching LLVM 23 `CoverageMapping::getCoverageForFile` appends exactly the
function branch records whose file IDs name that raw filename. The gate
reconciles complete nine-field records, including occurrence multiplicity,
against every unfiltered file branch. An unmatched file record is excluded
only because the complete function export's fold predicate omitted it; both
counts must additionally be zero. A genuine uncovered 0/0 branch remains in
the function export and therefore remains in the physical map and denominator.
Every function branch must match a file record, every function filename must
belong to the complete file inventory, and the resulting exact LCOV pairs and
both counts must match after line/column unification. Expansions remain HOLD.

This derivation preserves all 1,160 raw lexical records, physical line checks,
declared summaries, receipt pins, whole-helper thresholds and two uncovered
boundary lines. The source references are
[llvmorg-23-init CoverageExporterJson.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/tools/llvm-cov/CoverageExporterJson.cpp),
[CoverageMapping.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/lib/ProfileData/Coverage/CoverageMapping.cpp),
and the LCOV exporter linked below. No new export or test collection is needed.
Strict build and actual gate validation of v511 remain pending the root
executor. No v511 build, gate execution, tests or passing result is claimed;
Rust sources, raw reports and receipt bytes remain unchanged, and the Windows
runtime HOLD remains in force.

The operational product line denominator is every LCOV `DA` in those three
production portions, plus **two explicitly uncovered logical boundary lines**:
`clipboard.rs:23` (TLS owner binding/constant initializer) and `:124` (TLS `.with`
forwarding call). These two have zero explicit user-written branch outcomes.
The gate finds their exact statements and removes only the exact known module,
TLS and forwarding additions before comparing the remaining source byte for
byte against the supplied baseline with its old `set_windows` function removed.
Unknown residual changes fail HOLD. The baseline itself is receipt-pinned and
requires the root reviewer's independent comparison with the true baseline.

The v481 strict build passed, but its actual report validation stopped at the
residual-source comparison (`/tmp/clipboard-gate-v481.log`). Direct byte-source
comparison shows only the reviewed module/TLS insertion and replacement of the
old `set_windows` body; there are no other changed executable operations or
rustfmt changes. The insertion ends with `}\n\n` before `fn rich_text`, whereas
the C# multiline raw literal supplied only `}\n`: its closing delimiter removes
the final newline. The source-only v483 repair appends one explicit LF to that
exact insertion literal. The forwarding literal already has the correct single
LF before `#[unsafe(no_mangle)]` and is unchanged. No whitespace normalization,
regex allowance, additional operation exclusion, Rust edit, receipt change or
frozen-source hash change is involved. Exact single-occurrence decomposition
and byte-for-byte residual equality still apply, as do the whole-helper counts
and the two uncovered boundary lines. Rebuild and actual validation of this
repair remain pending the root executor; no successful validation is claimed.

Both aggregate lines and aggregate branch outcomes must reach 98%, including
the two unobserved lines. Each complete helper production portion is also
reported. There is no separate coverage threshold for the two Windows entry
lines; their uncovered status is intrinsic to this non-Windows collection.

The v488 source-only repair separates two LLVM representations. Physical `DA`
entries are checked exactly against JSON segments by replaying LLVM's
`LineCoverageIterator` mapping and maximum execution-count rules. Physical
`BRDA` identities and both hit counts are checked against ordered JSON branch
regions. Unknown expansions or any unmatched detail fail HOLD. The complete
raw inventory remains required. Separately, each LCOV `LF/LH/BRF/BRH` must
exactly equal the JSON file summary; their complete sums must equal JSON totals
and receipt totals. These declared summaries are function-group sums, whereas
physical DA entries merge shared source lines. For example, the retained
`windows_api.rs` has 77 covered DA entries but LF=LH=78. Neither representation
is silently substituted for the other. Operational thresholds still use every
physical helper production DA/BRDA and the two uncovered boundary lines.

The v492 strict invocation failed on analyzer diagnostics recorded in
`/tmp/clipboard-gate-v492.log`. The v493 source-only repair names JSON shape
constants, uses `nameof` for the branch property, separates branch index
increments, formats validation arguments, and extracts physical-line mapping
and entry accumulation into documented helpers. The segment replay, branch
ordering and hit checks, summary comparisons, source proof and hash pins retain
their existing semantics. Strict rebuild and actual validation remain pending
the root executor; no passing result is claimed.

The matching LLVM 23 source reference is
[llvmorg-23-init CoverageExporterLcov.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/tools/llvm-cov/CoverageExporterLcov.cpp):
`renderLineExecutionCounts` uses file coverage, while `renderLineSummary`
uses the prepared function-group report. Its branch renderer emits both
outcomes when either is unfolded; the summary excludes folded outcomes
individually. See also
[CoverageReport.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/tools/llvm-cov/CoverageReport.cpp),
[CoverageSummaryInfo.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/tools/llvm-cov/CoverageSummaryInfo.cpp), and
[CoverageMapping.cpp](https://github.com/llvm/llvm-project/blob/llvmorg-23-init/llvm/lib/ProfileData/Coverage/CoverageMapping.cpp).
This is source-level semantic evidence; strict build and actual validation of
the repair remain pending the root executor. Reports, receipt and Rust source
hashes are unchanged.

`windows_sys.rs` is frozen by an independently reviewed full-source hash. The
reviewed file contains only imports, extern ABI declarations and a const
function-pointer address table. It adds no Rust function body or executable
declaration to this logical-operation denominator. This is a source proof,
not a fabricated executable map or a zero-observed Win32 behavior claim.

## Reproduce and run

Use the root's matching Rust 1.99 compiler and official LLVM 23 tools. Instrument
only the coverage build with `RUSTC_BOOTSTRAP=1` and exact
`RUSTFLAGS='-C instrument-coverage -Z coverage-options=branch'`; this enables the
stable compiler's experimental branch counters. Production remains stable Rust.
Record all compiler/tool versions and hashes. First compile without running tests:
`cargo test --locked --manifest-path native/rpf-window/Cargo.toml --lib --no-run --message-format=json`.
Read the actual compiled test binary from Cargo's JSON output, then execute that
binary once with `clipboard::windows_ --test-threads=1`, one fresh process profile
and no collection exclusions; preserve its complete 21-test result log and binary.
Do not combine profiles from previous test runs. `llvm-profdata merge` of that
single raw profile is a format conversion, not multiple-run evidence.

For the current retained collection, the raw files are
`/tmp/rpf-window-v449-coverage.lcov` and `/tmp/rpf-window-v449-coverage.json`.
The actual Cargo test binary path is recorded in
`artifacts/dashboard-clipboard-v434/coverage-test-binary.txt`.
The retained receipt records the actual process command as
`/tmp/rpf-window-v449-coverage/debug/deps/rpf_window-9ae19f43f2527e3f clipboard::windows_ --test-threads=1`.

The first strict file-based gate invocation failed during compilation on the
repository's enabled analyzers; the complete captured output is
`/tmp/clipboard-gate-v470.log`. The source-only analyzer repair documents the
validator members, preserves all checks and fixed boundary indices, uses an
explicit discard for the inventory-set insertion result, and retains the same
98% line and branch threshold. The repair has not been rebuilt or executed.
Strict rebuild and report validation remain **PENDING** the root executor's next
actual invocation. No passing gate record is claimed here.

```sh
# Variables below must point to the retained matching tools/profile/binary.
"$LLVM_PROFDATA" merge -sparse "$RAW_PROFILE" -o "$MERGED_PROFILE"
"$LLVM_COV" export "$TEST_BINARY" -instr-profile="$MERGED_PROFILE" -format=lcov > "$RAW_LCOV"
"$LLVM_COV" export "$TEST_BINARY" -instr-profile="$MERGED_PROFILE" > "$RAW_JSON"

dotnet run --file /workspace/ReactivePresentationFoundation/validation/DashboardClipboardRepairV434/Coverage/Gate.cs -- \
  /workspace/ReactivePresentationFoundation \
  /tmp/rpf-window-v449-coverage.lcov \
  /tmp/rpf-window-v449-coverage.json \
  /workspace/ReactivePresentationFoundation/artifacts/dashboard-clipboard-v434/coverage-receipt.json
```

Keep all exports unfiltered. Receipt properties below are required; angle-bracket
values are documentation placeholders, never an executable or passing fixture.
Use lowercase SHA256 hex. Paths are absolute except `sourceSha256` keys, which
are repository-relative. Unknown extra receipt properties are allowed for
additional provenance. Duplicate JSON properties are rejected recursively.

```json
{
  "schema": "rpf-clipboard-coverage-v1",
  "sourceRoot": "/workspace/ReactivePresentationFoundation",
  "lcovPath": "/tmp/rpf-window-v449-coverage.lcov",
  "lcovSha256": "<actual SHA256>",
  "jsonPath": "/tmp/rpf-window-v449-coverage.json",
  "jsonSha256": "<actual SHA256>",
  "testProcessCount": 1, "testPassed": 21, "testFailed": 0,
  "mergedRuns": 1, "collectorExclusions": [],
  "rustcBootstrap": "1",
  "rustflags": "-C instrument-coverage -Z coverage-options=branch",
  "cargoBuildCommand": "cargo test --locked --manifest-path native/rpf-window/Cargo.toml --lib --no-run --message-format=json",
  "testCommand": "<actual absolute Cargo binary path> clipboard::windows_ --test-threads=1",
  "rustcVersion": "rustc 1.99.<actual version and revision>",
  "llvmMajor": 23,
  "binaryPath": "<actual absolute Cargo binary path>",
  "binarySha256": "<actual SHA256>",
  "llvmCovPath": "<actual absolute llvm-cov path>",
  "llvmCovSha256": "<actual SHA256>",
  "llvmProfdataPath": "<actual absolute llvm-profdata path>",
  "llvmProfdataSha256": "<actual SHA256>",
  "testLogPath": "<actual absolute 21-test process result log>",
  "testLogSha256": "<actual SHA256>",
  "profiles": ["<actual absolute single raw profile>"],
  "profileSha256": "<actual SHA256>",
  "sourceBeforePath": "<absolute coverage-source-before.sha256 path>",
  "sourceBeforeSha256": "<actual SHA256>",
  "sourceAfterCheckPath": "<absolute coverage-source-after-check.log path>",
  "sourceAfterCheckSha256": "<actual SHA256>",
  "baselineSha256": "<actual clipboard-baseline.rs SHA256>",
  "sourceSha256": {
    "native/rpf-window/src/clipboard.rs": "<actual SHA256>",
    "native/rpf-window/src/clipboard/windows_transaction.rs": "<actual SHA256>",
    "native/rpf-window/src/clipboard/windows_api.rs": "<actual SHA256>",
    "native/rpf-window/src/clipboard/windows_packet.rs": "<actual SHA256>",
    "native/rpf-window/src/clipboard/windows_sys.rs": "<actual SHA256>",
    "native/rpf-window/src/clipboard/windows_api/tests.rs": "<actual SHA256>",
    "native/rpf-window/Cargo.toml": "<actual SHA256>",
    "native/rpf-window/Cargo.lock": "<actual SHA256>"
  },
  "reportFileCount": "<integer, not string, from unfiltered export>",
  "reportFileNamesSha256": "<SHA256 of ordinal-sorted raw absolute LLVM filenames, LF after each>",
  "reportTotals": {
    "lines": {"count": "<integer>", "covered": "<integer>"},
    "branches": {"count": "<integer>", "covered": "<integer>"}
  }
}
```

The eight-line before manifest uses the standard `SHA256  relative/path` form;
the after log must contain exactly those eight `relative/path: OK` entries.
LCOV rejects duplicate exact raw filenames, duplicate `DA`/`BRDA`, noninteger/negative hits,
invalid locations, missing or inconsistent totals and truncated records. Every
LCOV file must have a matching JSON file with matching line/branch totals.
The complete file inventory and sum of all file totals must match both the
single JSON data object's totals and the retained receipt. Partial helper-only
or combined exports fail. Raw inputs remain untouched.

## Negative controls for the root executor

Start each control from a separate copy of the genuine full reports/receipt;
preserve original hashes and label the fixture as deliberately corrupted.
For semantic controls, update only that fixture's report hash/path pins as
necessary to reach the intended check. Never describe fixture coverage as
measurement. Record nonzero exit and the actual HOLD reason for each.

1. Change one LCOV byte without changing receipt: SHA256 rejection.
2. Duplicate a genuine `DA` or `BRDA` in one helper: duplicate rejection even
   if receipt report hashes are updated.
3. Remove the context/dependency files, or supply only the three helper JSON
   entries: missing/full-inventory rejection, including an adjusted hash.
4. Alter a JSON helper's summary count without touching LCOV: cross-check HOLD.
5. Supply two JSON data objects or two profile entries: combined-run HOLD.
6. Zero all product `DA` hits in a fixture, adjust LCOV `LH` and JSON/receipt
   covered totals consistently, preserve full file inventory: threshold HOLD.
7. Zero all product `BRDA` hits similarly and adjust `BRH`/covered branch
   summaries: independent branch threshold HOLD.
8. In a temporary source copy, add a logical operation outside `set_windows`,
   or alter either boundary statement. Update fixture source manifest pins and
   after checks: source residual/boundary HOLD. A modified helper, moved test
   boundary, executable addition to `windows_sys.rs`, or product after tests
   must fail frozen-source review even with updated fixture receipt hashes.
9. Remove either source manifest entry, replace a source-after OK with failure,
   introduce a negative hit, duplicate JSON property, missing total or EOF
   truncation: strict input HOLD.

## Known limits

This operational denominator combines compiler-mapped physical source lines in
three complete production portions with two conservatively enumerated logical
boundary lines. It is not a count of every physical line, every implicit Rust
error path, generated TLS machinery, dependency-code operation, or Win32 runtime
instruction. LLVM branch outcomes are only those the compiler explicitly maps.
The frozen source proof is deliberately narrow: source changes need renewed
independent review and reviewed hashes rather than silently reusing a cutoff.

Hash checks bind retained files to a provenance receipt; they cannot prove the
truth of a deliberately forged collection narrative. The root must inspect the
actual collection commands/logs, baseline diff, matching toolchain and single
process provenance. No PDB/map entry is synthesized for an unmapped source line.
Actual Windows clipboard ownership, real syscall behavior and persistence remain
an explicit runtime HOLD requiring Windows integration evidence.
