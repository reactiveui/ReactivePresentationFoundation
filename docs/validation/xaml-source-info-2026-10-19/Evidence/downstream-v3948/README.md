# XamlSourceInfo downstream closure v3948

Decision: **ACCEPT**.

This packet closes the base-sensitive downstream gates at commit `63f06619edad5abc203ed51082151bf80dc444f0` for canonical `XamlSourceInfo.cs` SHA-256 `2488aaf4d1f5ebc00d38dc51711920d1b02b3bdb922ae04333960d413f5704d8`.

The four downstream/package-source actors exactly match the pinned 10.0.13 runtime's selected `XamlSourceInfo` metadata and symbolic IL in original emitted order. The comparisons use the unsorted block beginning at `TYPE`; no table, member, or instruction row was reordered. All 13 negative mutations were accepted by the compiler and rejected by the exact comparison. `reject-null`, `clamp-integers`, and `swapped-integers` are classified only as symbolic-IL controls because their declaration blocks remain exact.

The resource replay compares current source with exact base in the same four build contexts. Each framework retains 14 byte-identical embedded resources and 13 byte-identical satellite assemblies. The unchanged genuine-reference caller exits zero against all four retained current-matrix actors, with a local actor selected by the host in every run.

The final package uses the independently reviewed `src/RPF.PresentationCore/README.md` bytes. A fresh project-local restore and all-framework build populated the complete satellite set, the sealed primary actors were restaged, and the final normal `--no-build` pack exited zero. The package contains 67 entries: 8 primary DLL/XML assets, 52 satellite assemblies, and 7 NuGet metadata/root files. It has no PDB or extra `lib` file. Every primary package asset matches its sealed downstream actor, and every package actor passes the same ordered metadata and resource checks. The initially empty package cache restored only from the 45-file closed local feed. All four package callers and all four genuine-reference package replays exit zero with exact actor-byte and local-host proof.

The retained current-matrix actors remain distinct from the downstream/package-source actors. The actor provenance table preserves both sets. The whole-file/MVID difference comes from build context: the retained PDBs contain the GitHub SourceLink map rooted at `/workspace/ReactivePresentationFoundation`, while the isolated local clone has a local origin and does not emit that record. Existing matrix results remain bound to the retained actor hashes; this packet binds metadata, mutations, resources, package contents, and package callers to the downstream actor hashes.

Failed pack/build attempts are retained as diagnostics in `package-attempts.tsv`; the accepted final restore, build, pack, archive, and caller receipts all exit zero. No gate was waived.
