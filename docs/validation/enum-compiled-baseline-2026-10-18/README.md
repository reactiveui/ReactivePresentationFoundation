# Compiled enum definition inventory — 2026-10-18

Root executed the retained v3234 metadata inventory tool built in v3245 against pinned genuine WPF 10.0.13 reference metadata and the reviewed v3446 candidate manifest. The actual bounded run exited 0 without timeout on 2026-10-18; see [receipt](run/receipt.json). This documentation follow-up performed ordinary shell copies, hashing and lossless compression only; it did not execute managed programs, build or run tests.

| Raw summary field | Actual value |
| --- | ---: |
| InScopeGenuinePublicTopLevelEnums | 310 |
| MissingFromExpectedOwner | 0 |
| MissingEverywhere | 0 |
| WrongOwnerNames | 5 |
| DuplicateCandidateNames | 1 |
| OutsideScopeGenuineOwnerCount | 31 |
| OutsideScopeGenuinePublicTopLevelEnums | 442 |

The five wrong-owner-name observations and one duplicate-name group are the legitimate five assembly-owned ScrollGlyph types. Each is present in its correct owner; preserve the raw counts. The 310/310 result means public top-level enum definition presence by exact owner, namespace and name in these pinned inputs. The tool does not compare candidate constants or attributes for fidelity, resolve forwarders, execute Windows behavior, or measure overall WPF completion. Nested enums and outside-scope owners do not contribute to the denominator.

## Retained evidence

- [Candidate manifest](candidate-manifest.tsv): nineteen owners, seventeen supplied DLLs, two explicitly absent owners. SHA256: `16d6f4dff2a313bbc7c28473286426084083c819a94b0a17079a23e0c05bdced`.
- [Raw inventory, gzip](inventory.json.gz): lossless copy of v3446 JSON; its `Inputs` preserves individual genuine and candidate paths, lengths and SHA256 hashes, with full enum and diagnostic lists. Decompress with ordinary `gzip -dc inventory.json.gz`.
- [Authority hashes](authority-sha256.txt): uncompressed original JSON, manifest and actual tool DLL.
- [Run receipt](run/receipt.json), [stdout](run/stdout.log), [stderr](run/stderr.log).
- [Tool source](tool-source/Program.cs), [project](tool-source/Inventory.csproj), [semantics](tool-source/README.md), and [actual build receipt](tool-build/receipt.json).
- [Full upstream MIT license](DOTNET-WPF-LICENSE.txt).

Candidate provenance is intentionally mixed: refreshed root SDK graph outputs including an uncommitted DefaultConverter change irrelevant to enum shapes; historical Ribbon output; UIAutomationTypes interface-build output; ten reviewed package payloads for client/provider, Reach, Printing and six theme owners. Paths and exact hashes are authoritative in the manifest and inventory. This is not an all-current-head rebuild claim. Receipt paths refer to original execution locations; retained copies preserve those bytes and historical paths unchanged.

All fourteen known Printing runtime `BeforeFieldInit` mismatches and the documented reference/runtime COM-attribute differences remain unresolved or deliberately differentiated as described in the [baseline guide](../../wpf-enum-baseline.md). Theme SDK33/consumer acceptance remains separate. No runtime certification or new coverage claim follows from this inventory.
