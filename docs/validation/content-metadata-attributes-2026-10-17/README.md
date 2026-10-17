# Content metadata attribute evidence — 2026-10-17

Scope: AssemblyAssociatedContentFileAttribute in actual PresentationCore, ThemeInfoAttribute and TextElementEditingBehaviorAttribute in actual PresentationFramework. This establishes public metadata and managed container behavior only, not whole-framework parity or a native Windows execution oracle.

The v950 actor was frozen at /tmp/leaf-v950-actor; receipts/actor-before.sha256 identifies its artifacts. The v960 caller compiled against genuine Windows Desktop 10.0.13 references ran against that actual actor under .NET 10.0.13. One focused test passed, process exit 0, no timeout. Selected-file coverage is 14/14 executable lines (100%); branches are 0/0, percentage N/A. Runner whole-assembly coverage uses a different denominator.

| Type | Raw equal | Semantic equal | Rejected scalar-leaf mutations |
| --- | --- | --- | --- |
| AssemblyAssociatedContentFileAttribute | true | true | 61 |
| ThemeInfoAttribute | true | true | 101 |
| TextElementEditingBehaviorAttribute | true | true | 177 |

Each type has reference.json, product.json, and comparison.json. The generic MetadataLoadContext extractor retains all declared public/protected metadata and effective nullability. Only nullable encoding attributes are normalized for semantic comparison; raw equality already holds. Every scalar leaf is independently mutated and rejected. The separate earlier PE reader targets only these three types; it does not restrict the generic extractor.

References are metadata/compiler inputs and were never executed. Each reference.json records its exact source path, SHA-256, and MVID. Genuine 10.0.13 PresentationCore SHA-256: bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5. PresentationFramework: bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8.

The caller checks null/empty/raw path retention, undefined enum preservation, initially false independently mutable editing flags, exact AttributeUsage including inheritance, assembly materialization, inherited and overridden class declarations, oblivious string nullability, and read-only getters. These containers do not copy content, implement editing, or provide a theme engine. WPF's internal ThemeInfoAttribute.FromAssembly is outside the compared API and unnecessary for this caller.

Historical strict net10 product/facade v956 build logs report zero warnings/errors. Final actor and other-target follow-up will be recorded when supplied; historical evidence is not a claim that later assembly-wide changes have been revalidated.

The compact raw.tar.xz includes source snapshots, C# harness/project inputs, full metadata/comparisons, launcher stdout/stderr/process receipt, coverage XML/receipt/gate, actor hashes, and build logs. RAW-SHA256SUMS covers unpacked files; SHA256SUMS covers the archive and documentation. Extract with tar -xJf raw.tar.xz and verify with sha256sum -c RAW-SHA256SUMS from this directory. Binaries/build trees are intentionally omitted: metadata identifies compared DLLs by path/hash/MVID, actor hashes identify dependencies, and the launcher receipt identifies the runtime. Reproduction needs those exact inputs and rebuilding the C# harness; this is an audit package, not an executable distribution.

Official v10.0.0 WPF source guidance was downloaded read-only on 2026-10-17 and retained with its MIT license. It supports interpretation; genuine 10.0.13 reference metadata remains API authority. URLs share https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/ with paths PresentationCore/System/Windows/Resources/AssemblyAssociatedContentFileAttribute.cs, PresentationFramework/System/Windows/ThemeInfoAttribute.cs, and PresentationFramework/System/Windows/Documents/TextElementEditingBehaviorAttribute.cs. License URL: https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT.

## Final actor acceptance (v966 / v973 / v977)

The final evidence in raw/final supersedes the historical actor acceptance above. The actual v966 actor at /tmp/leaf-v966-actor is identified by final/receipts/actor-before.sha256. Every listed artifact passed the after-focused hash check retained as actor-after-focused-v977.log. Against this actor, the v973 genuine-reference caller passed its single focused test under .NET 10.0.13, bounded child exit 0, no timeout. Final selected-source coverage remains 14/14 executable lines (100%) and 0/0 branches (N/A). The final launcher receipt, stdout/stderr, coverage XML, gate, and coverage receipt are retained.

Latest full metadata for all three types in final/metadata again reports raw and semantic equality, with every scalar-leaf mutation rejected (61, 101, and 177 respectively). Final strict managed net8.0, net9.0, net10.0, and net11.0 build logs each report zero warnings and zero errors. These are the supplied scoped producer checks; broader integration acceptance remains separate.

The retained PDB review reports all six modules' DLL/PDB identities and all 1,001 source-document SHA-256 checks passed. Its identity receipt and C# utility source are included. Three deliberately invalid controls were each rejected with bounded child exit 1: altered PDB identity, altered deterministic PDB checksum, and altered source checksum. Their process receipts, diagnostic stdout/stderr, and rejection checks are retained in final/pdb-controls. The actual bounded process launcher source/project is also retained.

The proof identifies producer source through the PDB source checks and selected source hashes. Upstream build/SDK changes merged in 6649ae0a after production; these actor results do not assert that the binaries were built from exact current HEAD. Binaries remain omitted and identified by retained hashes and metadata identities.
