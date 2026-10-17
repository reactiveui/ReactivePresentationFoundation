# IList converters: retained validation

Six public contracts in `System.Windows.Media.Converters` are verified against official Desktop 10.0.13 reference metadata: abstract `BaseIListConverter` and sealed `Char`, `Bool`, `Double`, `UShort`, and `PointIListConverter`. All six comparisons are raw-exact and semantic-exact. Full public/protected metadata comparison retains effective nullability and rejects leaf mutations; the original reference/product JSON and comparison receipts are retained.

One focused TUnit test passes on .NET 10.0.13 against actual PresentationCore, with **100/100 executable lines and 62/62 branches** across all seven complete new C# files. No ranges or owner exemptions apply. The raw unfiltered Cobertura and TUnit reports remain in `evidence/focused/`; whole-assembly coverage is separate and much lower. The reference-compiled caller executes successfully on the candidate and records 958 observations. This is linkage and candidate behavior evidence, not an independent Windows runtime oracle.

| Complete file | Lines | Branches |
| --- | ---: | ---: |
| BaseIListConverter.cs | 9/9 | 6/6 |
| CharIListConverter.cs | 6/6 | 2/2 |
| BoolIListConverter.cs | 14/14 | 8/8 |
| DoubleIListConverter.cs | 14/14 | 8/8 |
| UShortIListConverter.cs | 14/14 | 8/8 |
| PointIListConverter.cs | 15/15 | 8/8 |
| IListConverterTokens.cs | 28/28 | 22/22 |

The public abstract base's internal abstract methods prevent external concrete subclasses. UTF-16 character conversion invokes typed-list `CopyTo`. Numeric/point tokenization retains ASCII-space empty-token rules; point parsing is invariant and formatting uses the requested culture. `ConvertTo` accepts compatible lists for any non-null destination type despite string-only capability reporting. The two diagnostic keys have neutral plus 13 localized resources, with official RESX/XLF provenance in retained guidance. Resource coverage is N/A. This dossier makes no GlyphRun, MultiBinding, or native Windows oracle claim.

## Identity and source scope

Root's final actor is `/tmp/parity-v1044-actor`; PresentationCore is byte-identical to the V1026 metadata/coverage actor. Its PE SHA256 is `b5adc722b63f32f7a01500825a65ce69f849cce20e76bff20806ae077f30ffe9`, PDB SHA256 `4c6e26155a82c33ed8746e484460af577d8dbd7de3105c817360eb6206908e85`, MVID `0d5f3289-6d52-4016-bc85-5ffd30560608`. The full identity receipt verifies seven modules and 1,027 source documents against original `/tmp/rpf-parity-v1008` and retained `/tmp/parity-v1044-sources` mappings. This compact capsule retains exactly the seven relevant PDB source documents, their original paths and hashes, product sources/resources, validation sources, metadata tool, guidance, raw reports and receipts. It does not duplicate unrelated PDB sources or binaries. The current working tree includes subsequent changes outside this scope; this is not an exact-current-HEAD acceptance claim.

`evidence/source-hash-mapping.tsv` preserves coverage source hashes and original paths. `evidence/identity/selected-documents.json` maps the seven selected documents to retained PDB source bytes. The full identity receipt preserves all module identities and document mappings without copying all 1,027 documents.

## Strict builds

Strict builds passed on .NET 8, 9, 10 and 11 with zero warnings and zero errors. The retained .NET 8/9/11 PresentationFramework, WindowsBase facade and Ribbon matrix logs include PresentationCore dependencies; .NET 10 is the original strict PresentationCore build. Root confirmed the complete matrix exited successfully. These are scoped build results, not exact-current-HEAD acceptance.

## Recheck without execution

From this directory, verify the outer inventory, extract the archive into a fresh directory, and verify its inner inventory:

```sh
sha256sum -c SHA256SUMS
mkdir /tmp/ilist-capsule-check
tar -xzf evidence.tar.gz -C /tmp/ilist-capsule-check
(cd /tmp/ilist-capsule-check && sha256sum -c SHA256SUMS)
jq -e '.passed and .rawEqual and .semanticEqual' /tmp/ilist-capsule-check/evidence/metadata/*/comparison.json
jq -e '.passed and .lines.covered == 100 and .lines.total == 100 and .branches.covered == 62 and .branches.total == 62 and (.files | length == 7)' /tmp/ilist-capsule-check/evidence/focused/coverage-receipt.json
jq -e '.passed and .identityAndAllSourcesVerified and .sourceCount == 1027 and (.modules | length == 7)' /tmp/ilist-capsule-check/evidence/identity/identity-receipt.json
jq -e '.ExitCode == 0 and (.timedOut | not)' /tmp/ilist-capsule-check/evidence/caller/launcher-result.json
```

The validation README contains fresh-run commands; use new external result directories and actual candidate references. This documentation pass performed no builds, tests, Git operations or metadata extraction.
