# Provenance and current structure

Prepared privately from the live source and tests on 2026-10-18, following source preparation `binding-parse-precedence-v3181` and pending documentation preparation `binding-parse-docs-v3189`. Fresh packet `default-parse-docs-v3490` supersedes only those earlier pending append proposals, preserving the existing public documentation and all earlier receipts.

| Path | Role |
|---|---|
| `README.md` | Behavior before/after, six cases and verification limitations |
| `evidence/upstream/DefaultValueConverter.wpf.cs` | Genuine pinned dotnet/wpf 10.0.13 source |
| `evidence/upstream/LICENSE.TXT` | Upstream MIT license retained beside source |
| `evidence/proposal/source.patch` | Original prep3181 unified correction diff |
| `evidence/proposal/DefaultValueConverter.cs` | Inspected live corrected product snapshot |
| `evidence/proposal/BindingDefaultParsePrecedenceTests.cs` | Five methods / six expected TUnit cases |
| `evidence/SHA256SUMS.txt` | SHA-256 inventory of retained inputs |

Root-only execution preparation: `/workspace/scratch/default-parse-verification-v3482/run-root-only.sh`; intended receipts: `/workspace/scratch/default-parse-run-v3482`. Focused project `validation/BindingDefaultParsePrecedenceV3482/FocusedTests/FocusedTests.csproj` references actual PresentationFramework and links the live fixture. It runs on pinned .NET 10.0.13, instruments the actual actor, restores actor DLL/PDB and checks source hashes. The coverage manifest selects only the entire changed expression lines 96–98. These describe the prepared procedure; actual receipts must establish execution results.

No DLL/PDB copies are published. No build, test, managed program, Git command or live file write was performed by this documentation agent. Root must inspect and retain its own actual receipts before replacing pending verification statements. No verification seal is authored here.

The first attempt's `evidence/root-v3482/` retains the actual pre-build hashes and bounded build receipt/stdout/stderr. It failed on six fixture analyzer diagnostics before test execution; no PASS or coverage inference is made. The fixture snapshot represents this first attempt; if root repairs its layout/constants for a retry, retain that retry's fixture/hash separately rather than rewriting the first-attempt evidence.

Retry `root-v3498` uses the [style-corrected fixture](evidence/root-v3498/BindingDefaultParsePrecedenceTests.cs), SHA-256 `24aaef026e239d38c793fca803a16890baae10fd6a0ff878159b0c172e182b86`, and unchanged product source SHA-256 `f24033b91021d939e4fa0991347482036ce88c4abc270b7830ecdc19e2043836`. Its [pre-build hashes](evidence/root-v3498/source-pre.sha256) identify both live inputs. Four argument-layout corrections and two named constants address the earlier analyzer diagnostics without changing the six behavioral expectations. Its bounded build timed out at 180.31 seconds (exit 137), before test execution or coverage. Public API metadata gate is N/A for the internal helper correction; no new genuine Windows comparison is asserted.

`evidence/harness/` retains the actual focused project, exact changed-expression scope, coverage module settings and root's v3498 retry command script as procedure evidence. The copied project is preserved for inspection in its original relative-path form; it is not runnable from the evidence directory without restoring its repository-relative location. The copied script retains root's absolute workspace paths and is not a portable standalone validation command.

`evidence/root-v3501/` retains the next fixture build failure (three SST1521 long-line diagnostics) and input hashes; the fixture hash equals v3498. `evidence/root-v3503/` retains accepted focused build/test/gate receipts and logs, raw Cobertura XML, per-case TUnit JSON report, final fixture, pre-build input hashes, source-continuity and actor-restoration checks. Final fixture SHA-256 is `732c7a393bfbe07fcf3dc7e052366c1652543bcf3f70e7899951873396df30ce`; product remains `f24033b91021d939e4fa0991347482036ce88c4abc270b7830ecdc19e2043836`. All six cases passed without skips on Debian 13, .NET 10.0.13. Complete changed-expression coverage is 3/3 lines and 2/2 branches (100% each), not module-wide coverage. No new four-target/full-suite build or genuine Windows comparison is claimed. The actual v3503 root script is retained in `evidence/harness/`.
