# Application SessionEnding integration — 2026-10-17

Actor1642 accepts the bounded `System.Windows.Application.SessionEnding` event, explicit add/remove accessors and protected virtual `OnSessionEnding(SessionEndingCancelEventArgs)` on Linux with actual .NET 10.0.13. Raw selected-member metadata matches official WPF 10.0.13, six focused tests pass, and the genuine-reference-compiled caller passes against the physical candidate closure.

[Usage and scope](../../application-session-ending.md) and the [public fixture](../../../validation/ApplicationSessionEndingParityV1631/README.md) describe notification behavior. Accessors and the base raiser enforce dispatcher ownership. Delivery preserves sender/argument identity, multicast order, cancellation changes, captured invocation lists and exception identity. Overrides can invoke base or suppress delivery. Raising alone neither checks cancellation nor initiates shutdown. No native operating-system notification hook, official Windows-runtime replay, or whole-Application parity is accepted.

## Final receipts

| Gate | Retained result |
| --- | --- |
| Strict third framework closure build | 0 warnings, 0 errors; 46.58 seconds (`results/final/framework-third.log`) |
| Raw metadata | `passed`, `rawEqual`, `semanticEqual` true; 145 leaf mutations rejected (`results/final/Application-session-comparison.json`) |
| Focused execution | 6 passed, 0 failed, 0 skipped; child exit 0, no timeout (`results/final/session-focused-launcher`) |
| Complete new partial coverage | 10/10 executable lines, 2/2 branches, both 100%; 98% gates pass (`results/final/session-whole-source-coverage.json`) |
| Genuine-reference caller | Official 10.0.13 reference compilation; physical candidate execution PASS, child exit 0, no timeout (`results/final/session-caller-launcher`) |
| PDB/source identity | Six producer module/PDB pairs and 1,112 source documents verified (`results/final/pdb-review/identity-receipt.json`) |

The metadata projection covers SessionEnding, add_SessionEnding, remove_SessionEnding and OnSessionEnding. The tool's generic “All declared public/protected metadata” label applies to that selected projection. Coverage selects all 44 lines of Application.SessionEnding.cs; executable lines and branches form the denominators. Application.cs changes only its partial declaration and contributes no executable change. Whole-assembly runner percentages do not measure this gate.

The final partial SHA-256 is `ad5869e3cfa3f80dc273c0818da5b65a1bdf54b776dc7ce3e8033254361cfb43`; final PresentationFramework SHA-256 is `1cb724f0e639e4b49b9bec54c94ec17bf2ffb5f176d39769e16eb5c99a1606f2`. The caller closure contains PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives and AngleSharp. Closure guards print hashes and reject missing files and fallback loads. Both successful launchers pin dotnet SHA-256 `3502c571a71e45a540a21c62f0a7963c60f5ce34bb039fd9c3ba144d0fcf99e9`.

## Correction history

The first strict build failed CS0260 because Application.cs lacked the partial modifier. Correcting that declaration yielded successful second and third builds, each with 0 warnings and 0 errors. All three framework logs remain retained. The first GenuineCaller build and subsequent build logs also remain historical receipts; final acceptance uses the successful caller execution, not the existence of fixture definitions.

## Evidence retention and seal status

Original evidence is `/tmp/recovery-v1642-results`, frozen sources are `/tmp/recovery-v1642-sources`, the physical actor is `/tmp/recovery-v1642-actor`, and private replay configuration is `/tmp/recovery-v1642-harness`. Absolute paths in receipts record provenance.

The prepared seal procedure is `/workspace/scratch/seal-session-v1651.sh`. It retains results under `results/final`, frozen sources under `sources/final`, public and private fixture sources/configuration, shared metadata source, runner/tool sources and physical binary hash manifests. It excludes executable binaries, PDBs, signing keys and raw profiling files. It writes an archive plus outer and inner SHA-256 manifests, independently extracts and verifies them, checks physical binary pins and compares both accepted Application sources. The procedure completed successfully: the outer archive and every inner hash, live actor/runner/tool binary pins, and both accepted Application source files were independently verified. The extracted archive contains no executable binaries, PDBs, signing keys or raw profiling files. Once produced, portable verification starts with `sha256sum -c SHA256SUMS` beside the archive, followed by extraction and verification of its inner manifest. Physical binary paths are local proof pins, not bundled replay binaries.
