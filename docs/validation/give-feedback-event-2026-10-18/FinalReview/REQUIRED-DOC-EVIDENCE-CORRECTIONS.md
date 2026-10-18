# Required GiveFeedback documentation and evidence corrections

This list records the admission corrections found while reviewing the live v3826 analyzer repair. It is intentionally separate from the source verdict so the final documentation can be checked against exact evidence.

**Resolution:** Root completed every live source/document/evidence correction below before the final v3831 verdict. The ignored selector was replaced by tracked `changed-lines.json`; coverage was rerun; final source, fixture, actor, package, and result pins now appear in `PINS.md` and `ROOT-RESULTS.md`; and the guide/dossier/navigation claims use the bounded accepted result. Root also copied the independent review into the evidence tree, force-added every retained evidence format, and generated the 85-row `MANIFEST.sha256` with SHA-256 `7d1eac068108e3a11a204477fed47d90c608480428bfe60afb1e060dc2b1210a`. Every checksum passes, and those 85 payload paths plus the manifest exactly equal the 86 cached evidence paths.

## Repository fixture scope

1. Replace `validation/GiveFeedbackEventArgsParityV3826/coverage-scope.json` with a tracked manifest such as `changed-lines.json`. The current name matches `.gitignore` line 179 (`coverage*.json`) and is absent from `git status --untracked-files=all`.
2. Use the schema implemented by `validation/ChangedCodeCoverage/Program.cs`: `{"files":[{"path":"src/RPF.PresentationCore/GiveFeedbackEventArgs.cs","ranges":null}]}`. The current `minimumLineCoverage` and `minimumBranchCoverage` properties are unknown to `SelectedFile` and are silently ignored. The executed gate still enforced its compiled 98% constant, but the retained input must describe what the tool actually consumes.
3. Rerun the coverage gate against the tracked final manifest and retain its receipt/log hashes. The existing raw Cobertura result remains usable only if the final product/test binaries and source hash stay unchanged.

## Current source and fixture pins that supersede v3772

The final dossier and `PINS.md` must stop presenting the v3772 overlay hashes as the integrated source/test identity. At the review boundary before the fixture-manifest rename, the live identities were:

| Repository path | Lines | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `src/RPF.PresentationCore/GiveFeedbackEventArgs.cs` | 73 | 3,743 | `d77f7b17e86b5b75eab69636893a3a6f46f77c3cc7a776f3563ad6f00d7d6592` |
| `src/RPF.PresentationCore/GiveFeedbackEventHandler.cs` | 18 | 1,073 | `84103768f1bd979c793aa0e153628191c95a412511d1b5626be6fd603f0349a1` |
| `tests/RPF.Presentation.Tests/GiveFeedbackEventArgsTests.cs` | 298 | 20,073 | `f0eb4c00330d1e91b9ff96947f7160e94090eaf9b887bc970d09cbc6038beb07` |
| `validation/GiveFeedbackEventArgsParityV3826/GiveFeedbackEventArgsParityV3826.csproj` | 19 | 771 | `a0826159e1922ca16482e8d6e08bdac0e70f5a5a5ce51fab5237da2c5f5806bb` |

The superseded pins are `34ed4a3a...` / 3,278 bytes / 65 lines for the payload and `7541f3a6...` / 17,908 bytes / 285 lines for the tests. Preserve those only as historical v3772 inputs. Record the final tracked coverage-manifest identity after the rename.

## Publication and gate status

Update these claims after the final evidence manifest is sealed:

- `docs/give-feedback-event.md` lines 3, 75, and 85 currently call the gate pending and the dossier unfilled.
- `docs/validation/give-feedback-event-2026-10-18/README.md` lines 7, 53-63, 88, and 90-104 still describe a proposed v3772 integration and mark every root gate pending.
- `docs/validation/give-feedback-event-2026-10-18/PINS.md` lines 3, 5-25, and 97-101 retain preparation-only language, superseded source/test/fixture pins, and say no final evidence exists.
- `docs/validation/give-feedback-event-2026-10-18/ROOT-RESULTS-PENDING.md` must be filled from retained root evidence or replaced with an equivalently linked final result ledger. Every placeholder was still pending at the first review boundary.

The two navigation additions in `README.md` and `docs/consumer/README.md` are bounded and accurate. Rehash both after the documentation update even if their text does not change.

## Root evidence to record

- Four Release owner builds under repository analyzers and warnings-as-errors: net8.0 from `give-feedback-root-v3826-net8-v3`, and net9.0/net10.0/net11.0 from the three `final-build-*` directories. Each final receipt exits 0 and each log reports zero warnings and errors.
- The focused net10.0 build from `final-focused-build-v2` exits 0 with zero warnings/errors. `final-focused-test` exits 0, and its TUnit JSON records 5 total, 5 passed, 0 failed, 0 skipped on Debian GNU/Linux 13 with .NET 10.0.13.
- `coverage-receipt.json` records the final payload source hash `d77f7b17...`, 16/16 executable lines, 0/0 branches, and PASS. State the branch result as zero-denominator N/A rather than 100%.
- `reference-metadata.txt`, `runtime-metadata.txt`, and `candidate-metadata.txt` are each 1,405 bytes with SHA-256 `c2f2d9db3cd4cd9b8fd1369bbb8e4b5dd269081def6764e49a731a39022d2352`; both retained comparison files are empty with SHA-256 `e3b0c442...b855`. `metadata-controls.tsv` records all six expected rejected mutations.
- `assembly-identities.json` binds the REF actor, provisioned runtime actor, all four candidate owners, and the focused runner by path, size, SHA-256, assembly identity, and MVID. Record the genuine runtime package identity `af044758...ff2` and its 39,195,063-byte retained path as well.
- Seal one final evidence manifest that includes source/test/fixture/docs, build/test/coverage/metadata receipts and logs, DLL/PDB identities, raw result files, and this independent review. Then put that manifest hash into the final ledger.

