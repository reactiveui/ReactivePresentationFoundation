# TemplateBinding origin: frozen portable validation

This dossier records the root-run validation of `TemplateBindingOriginV720` on 2026-10-17. Product builds and tests ran in `/tmp/rpf-binding-v687`; the accepted collection is `/tmp/template-origin-v761`. Original ephemeral paths remain intact in receipts. Copies preserve evidence beyond the lifetime of that workspace; they are not new executions. `receipts/copy-origins.json` maps retained copies to originals. `SHA256SUMS` covers every retained file other than itself.

## Accepted results

| Check | Result | Evidence |
| --- | --- | --- |
| Actual generated-template and compiler tests, .NET 10 | 4 passed, 0 failed, 0 skipped | [collection log](logs/collection.log), [test report](results/tests.json) |
| Changed executable lines | 11/11, 100% | [coverage assessment](receipts/changed-code-coverage.json) |
| Branches on changed executable lines | 4/4, 100% | Same assessment |
| Producer, runner, source and portable PDB proof | Passed; 12 visible sequence points across 11 distinct lines | [PDB proof](receipts/pdb-proof.json), [successful proof log](logs/pdb-proof-attempt3.log) |
| PresentationFramework Release build, net8.0/net9.0/net10.0/net11.0 | Succeeded, 0 warnings, 0 errors | [four-target build](logs/template-origin-v765-four-tfm.log) |

The full, unfiltered collection is retained as [gzip-compressed Cobertura](results/coverage.cobertura.xml.gz). Decompression reproduces the original report bytes with SHA-256 `2c9ecc259d930eb82a3d87c7e5bb1f557b8551a2e34d7998ebe86c782d96a5e5`. The collection used `SkipAutoProperties=False` and no source exclusions. The 100% figures apply only to the declared changed executable lines and branches, not whole modules: the collection log reports 9.7% aggregate line coverage. Both `get_IsTemplateBinding` and `set_IsTemplateBinding` have visible sequence points on line 123; collapsing by source line must not silently omit either accessor.

The root compared all twelve original runner DLL/PDB artifacts with actual producer outputs, preserved stale artifacts separately, and restored runner files. [Before hashes](receipts/before.sha256), [producer comparisons](receipts/producer-comparisons.tsv), [restored hashes](receipts/restored.sha256) and the PDB proof retain this chain. Binary copies are deliberately omitted. The proof checks module identity, deterministic PDB checksum, source checksums and changed sequence points; its [source](proof/Program.cs) and [project](proof/Proof.csproj) are retained. Deterministic PDB checksum verification zeros the 20-byte metadata ID at `MetadataReader.DebugMetadataHeader.IdStartOffset` before hashing.

## Behavior and limits

Only expressions explicitly marked as lowered TemplateBinding are hidden by public binding queries. Ordinary authored bindings and explicit RelativeSource TemplatedParent bindings remain visible, including two-argument helper calls. Both named and dependency-property attachment routes preserve the marker before publishing or refreshing the candidate. Value propagation, local precedence and restoration are exercised by real generated templates. The three-argument `SetTemplateBinding` overloads are RPF compiler helpers, not Microsoft WPF API matches. Previously compiled XAML must be rebuilt to emit the boolean marker.

The fixture uses supported `Button` template targets. An earlier `Control` target fixture was corrected; this is not a claim that the compiler admits that unsupported target. Tests clear bindings only after replacing the template expression with an ordinary binding. Clearing an active synthetic expression remains unverified. Existing style Setter binding rejection is outside this repair; style DataTrigger observers retain their prior query behavior. No native Windows runtime behavior or complete WPF parity is claimed.

## Retained unsuccessful history

- [V755](history/v755-collection.log) rejected unknown `--settings`; it is not a successful collection.
- [V756](history/v756-collection.log) used a relative coverage settings path, failed in the child process and left instrumented DLLs. It is not accepted evidence.
- [V757](history/v757-collection.log) passed four tests but produced an empty coverage report (`N/A` summary). Passing tests alone did not establish coverage; that report is not accepted.
- The [first PDB proof](logs/pdb-proof.log) failed because a successful collector deletes `.orig` backups. The [second attempt](logs/pdb-proof-attempt2.log) used an incorrect raw-PDB checksum calculation. Only attempt 3 is accepted, using the recorded before/restored snapshots and corrected deterministic checksum calculation.

## Reproduction context

The [fixture README](../../../validation/TemplateBindingOriginV720/README.md) contains build/generation recipes, not independent proof that they ran. Retained V750 logs record the actual .NET 10 product/compiler build; V753 logs record generation and focused build after the target correction. The accepted collection used the test application's `--coverage-settings` option with the absolute path `/tmp/rpf-binding-v687/validation/TemplateBindingOriginV720/coverage.runsettings`, collecting to `/tmp/template-origin-v761/results/coverage.cobertura.xml`. Frozen source includes the four changed product files, test fixture, changed-line selection and coverage settings. The source paths and producer paths in receipts intentionally refer to the original run.
