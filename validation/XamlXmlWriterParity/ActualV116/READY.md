READY — V171 preparation only for the optional V167 replacement supplement. Root alone owns actual product build/test acceptance.

Use the new immutable fixture `/workspace/artifacts/xamlxmlwriter-v171-fixture-final`.
Independent manifest SHA256: `f9c96d96a377e2110b3f44c8243e317869ff40d8be7397d9f290385020e58126`.
It contains the original 246 canonical rows plus the nineteen V167 supplement
rows, **265 distinct rows total**. V167 replaces V145; the historical sixteen
rows are not added a second time. All previous fixture inputs, manifests and
receipts remain unchanged. V167 preserves the sixteen semantic V145 rows and
adds three genuine cases where an existing `x` prefix still requires a
TypeArguments element because an argument namespace is new.

The fixed V167 profile pins `SupplementV167/frozen/manifest-csharp.json` at
`bb51a368c289694de141f28f3c8e1ca03b3e66be941e65c4567b4b723d5bedbf`.
Its distinct caller is `XamlXmlWriterParity.GenericSupplementV167`, public
`XamlXmlWriterParityV167.Program.Collect(string)`, DLL SHA256
`beee06fa48eddf8814f0d2375ef808a91179218a774e5072aa4ea861bc211cdb`,
PDB SHA256 `065b52e3db669e4b9a47953b52d626b408c19cd7e5a145a37c62a9c824053b57`,
MVID `c527c0f7-5d90-41a5-9ff9-19484d8df0f9`, CodeView GUID/age
`2ede83a6-08bf-478d-bf01-8e46a3dd40e5` / 1. Its expected evidence SHA256 is
`1125d1b8e12b14c06f34e1af7cdb07877e64f6d79385846323e3b20813f51c69`;
identity SHA256 is `7aca000ff9b2c62167f0394e026147b363deda55c2c83f6a79fb97f61120002b`.
Only the two known independently pinned V145 and V167 profiles are accepted.
The Focused project has an explicit conditional Private reference for each
distinct caller; each fixture contains exactly one optional caller profile.

Pack and genuine Replay built with zero warnings/errors. The new same-process
genuine replay passed 246 original plus 19 supplement rows (PID 374481), with
zero stable differences, zero diagnostic differences, empty collector stdout
and unchanged recursive fixture/runner inputs. Combined receipt:
`/workspace/artifacts/xamlxmlwriter-v171-receipts/genuine-final.json.combined.json`
SHA256 `368754ce3dd97671f4a4cd21aba44fb1412a3a69762877ebe7cdcbd43ba96619`.
The original and supplement comparisons, full actual observations, stdout and
loaded-path/MVID/SHA audit are adjacent sidecars. This proves genuine harness
reproduction only. Focused and Launcher were neither built nor run here.

Fresh Pack compatibility proofs reproduced the exact historical manifests:
`/workspace/artifacts/xamlxmlwriter-v171-original-flow-proof` has the original
246-row manifest `f77294753d727461c9d516beff70a6a6a77abefb2e0e1e857f927e093875b1c1`;
`/workspace/artifacts/xamlxmlwriter-v171-v145-flow-proof` has the historical
262-row manifest `d4cfd8af4135d248bf5666f04c784e1d987644ab94d839c7d54048bbfd6b3326`.
The optional-root-free and V145 flows therefore remain available unchanged.

The sole unfiltered TUnit test invokes each frozen public collector exactly
once in the same process. The exact ten-key typed recursive error guard is
unchanged: only Raw and StackTrace are excluded from stable comparison and
their full diagnostic differences remain separate. No runner SHA is used as
an in-flight pristine-byte assertion. Immutable source SHA checks and loaded
runtime path/MVID checks remain authoritative during collection. Launcher
retains the 180-second watchdog and complete pre/post recursive path, SHA,
binding bytes/MVID, harness source, manifest and restoration guards. The
fixture, independent actor and optional supplement trees must remain separate.

Root-only commands, from `/workspace/ReactivePresentationFoundation`, after
root independently builds the current product actor. Use fresh output paths:

```bash
: "${XAML_WRITER_V171_ACTOR:?Set the absolute current product actor directory}"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Focused/Focused.csproj -c Release --nologo -p:BuildProjectReferences=false -p:CandidateDir="$XAML_WRITER_V171_ACTOR" -p:FixtureDir=/workspace/artifacts/xamlxmlwriter-v171-fixture-final -o /workspace/artifacts/xamlxmlwriter-v171-actual-runner
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Launcher/Launcher.csproj -c Release --nologo -o /workspace/artifacts/xamlxmlwriter-v171-actual-launcher
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v171-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V171_ACTOR" /workspace/artifacts/xamlxmlwriter-v171-actual-runner /workspace/artifacts/xamlxmlwriter-v171-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v171-actual-results/plain /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV167 --results-directory /workspace/artifacts/xamlxmlwriter-v171-actual-results/plain-tunit
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v171-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V171_ACTOR" /workspace/artifacts/xamlxmlwriter-v171-actual-runner /workspace/artifacts/xamlxmlwriter-v171-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v171-actual-results/coverage /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV167 --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/artifacts/xamlxmlwriter-v171-actual-results/coverage-tunit
```

The remaining text preserves historical V149 and V116 preparation details.

HOLD — V149 optional 246+16 integration, preparation only. Root alone owns actual product acceptance.

The new immutable combined fixture is
`/workspace/artifacts/xamlxmlwriter-v149-fixture-final`.
Its independent manifest SHA256 is
`d4cfd8af4135d248bf5666f04c784e1d987644ab94d839c7d54048bbfd6b3326`.
All previous fixtures and receipts remain untouched. The original frozen 246
caller, genuine evidence, identity, PDB and archive retain their independent
anchors below. The optional sixteen-row unique caller and full frozen C#
manifest are retained under the new fixture's `supplement` directory; its
caller files also appear under `callers` for independent runtime binding.
The active supplement manifest SHA256 is
`255968c16fa8ef435f8c864a9c7a913bfe119eab7deabc66440516b5254fea4c`.
This active manifest pins the historical supplement manifest without replaying
its superseded JavaScript source references. No JavaScript was executed.
The optional-argument-free Pack flow was also checked in a fresh directory,
`/workspace/artifacts/xamlxmlwriter-v149-original-flow-proof`; it reproduced
the exact original manifest SHA256
`f77294753d727461c9d516beff70a6a6a77abefb2e0e1e857f927e093875b1c1`.

The isolated Pack and genuine Replay helpers built with zero warnings/errors.
The fresh combined genuine replay passed 246 original and 16 supplement rows
in one process (PID 364464), with zero stable differences, zero diagnostic
differences, empty stdout for each collector, and unchanged recursive inputs.
Combined receipt:
`/workspace/artifacts/xamlxmlwriter-v149-receipts/genuine-final.json.combined.json`
(SHA256 `3b28946dc74ecb5ab36126663cbebc228a31fee9dd7e513e2da97ad174617e5c`).
The original comparison is `genuine-final.json`; the supplement comparison is
`genuine-final.json.supplement.json`. Each has complete `.actual.json` and
`.stdout.txt` sidecars; the shared `.audit.json` retains loaded path/MVID/SHA.
Focused and Launcher were not built or run during this preparation.

The sole unfiltered TUnit test replays each frozen public `Collect(string)`
exactly once in the same process against the same loaded actor assemblies,
with all 262 distinct row IDs required. The original exact ten-key typed
recursive error normalization remains unchanged. Full metadata, ordered rows
and separate diagnostic differences are retained independently for each caller.
The Focused project has explicit private caller, metadata dependency and actor
references so the distinct caller identities are registered in its deps file.

Pack accepts `ORIGINAL_WRITER_ROOT NEW_FIXTURE [SUPPLEMENT_ROOT]` and always
requires a new directory. Launcher accepts the optional `SUPPLEMENT_ROOT`
immediately after its external result prefix, before any coverage options.
The combined fixture requires that explicit root to match packed provenance.
Launcher inventories the full actor, runner, fixture and supplement trees;
checks bytes/SHA/MVID before launch; checks immutable source hashes and loaded
runtime path/MVID during collection; and checks complete recursive paths,
bytes, MVID, sources and manifest after restoration. Instrumented runtime SHA
values are observations only during collection. The watchdog is 180 seconds.

Root-only commands from `/workspace/ReactivePresentationFoundation`, using
fresh runner/launcher/result paths and an independently built current actor:

```bash
: "${XAML_WRITER_V149_ACTOR:?Set the absolute current product actor directory}"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Focused/Focused.csproj -c Release --nologo -p:BuildProjectReferences=false -p:CandidateDir="$XAML_WRITER_V149_ACTOR" -p:FixtureDir=/workspace/artifacts/xamlxmlwriter-v149-fixture-final -o /workspace/artifacts/xamlxmlwriter-v149-actual-runner
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Launcher/Launcher.csproj -c Release --nologo -o /workspace/artifacts/xamlxmlwriter-v149-actual-launcher
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v149-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V149_ACTOR" /workspace/artifacts/xamlxmlwriter-v149-actual-runner /workspace/artifacts/xamlxmlwriter-v149-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v149-actual-results/plain /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145 --results-directory /workspace/artifacts/xamlxmlwriter-v149-actual-results/plain-tunit
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v149-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V149_ACTOR" /workspace/artifacts/xamlxmlwriter-v149-actual-runner /workspace/artifacts/xamlxmlwriter-v149-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v149-actual-results/coverage /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145 --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/artifacts/xamlxmlwriter-v149-actual-results/coverage-tunit
```

The remaining text records the original V116 preparation and anchors.

HOLD — original V116 preparation only. Root alone owns actual product acceptance.

The isolated Pack and Replay helpers were built; neither Focused nor Launcher
was built or executed. No product build/test, product source edit, Git command
or Python execution occurred. The frozen canonical caller was never rebuilt.

Use this final immutable fixture (the preliminary fixture remains untouched):

`/workspace/artifacts/xamlxmlwriter-v116-fixture-final`

Independent manifest SHA256:
`f77294753d727461c9d516beff70a6a6a77abefb2e0e1e857f927e093875b1c1`

Frozen DLL SHA256:
`2b5ffd1f5ddc75abbbc7f1dc247e304138fab2cb6d9bedda273490a9baa5d07d`

Frozen PDB SHA256:
`ade7b482e87f57cbf20cb8294fdd927a73a817c01ae69b2e4a5666ff9090904c`

Frozen MVID: `8b5345ee-fa5e-404f-9e0a-f6b412c998b4`.
CodeView GUID/age: `7fb75f8a-7456-4f89-92ba-ece6578b2077` / 1.

Genuine final replay exited 0 with all 246 unique ordered rows, zero stable
differences, zero diagnostic differences and empty frozen collector stdout:

`/workspace/artifacts/xamlxmlwriter-v116-receipts/genuine-final.json`

SHA256: `6fb768712636b0b7c5f28ba8b4377e7c572e57c7f11e823976352766974b67de`

Full original-format actual observation file is the same path plus `.actual.json`
(SHA256 `dcda42f2b42aab43bcced29c4c6cad35610a790642aea6fa3c1c662c20ec2479`).
Loaded path/MVID/SHA audit is the same path plus `.audit.json`
(SHA256 `9a4d10b34bb436229e801c2156c6213761197971387b8d8a3fa5b2e03f5def13`).
Captured full stdout is the same path plus `.stdout.txt`
(SHA256 `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855`).

The sole `[NotInParallel]` TUnit test invokes the exact frozen public
`XamlXmlWriterParityV105.Program.Collect(string)` once. It sets the canonical
working directory explicitly inside the test and restores the saved directory
in finally. Exact stdout capture has a narrow TUnit0055 suppression and restores
Console.Out in finally. There are no per-case filters or projected case subsets.

Stable comparison includes every ordered row field, typed input/result, partial
XML output, callback, public runtime metadata, culture, flags, and recursive
error Type/Message/HResult/ParamName/ObjectName/line fields/Inner. Only Raw and
StackTrace are excluded, solely when an object matches the exact ten-key typed
recursive error schema. Nullability and integer/string types are checked; extra
keys or malformed Inner objects prevent exclusion. Both diagnostic fields are
retained in complete observations, with separate diagnostic differences. There
is no StackTrace or TargetSite equivalence claim. Caller and runtime identity
records are retained separately and audited independently of behavior.

The fixture independently anchors original genuine rows, frozen identity and
archive hashes, exact caller DLL/PDB/MVID, CodeView/PDB pairing, every portable
PDB source document (including generated documents), original build inputs,
official input pins, reference metadata, schema and handoff/reproduction files.
Every fixture file and original source/provenance file is hashed. The complete
recursive fixture inventory is checked, including its file count.

Before launch, every recursive actor file and every frozen caller input is
bound byte-for-byte and by SHA256 to its runner destination; DLL MVIDs are
checked independently. System.Xaml symbols and all four actual actor assembly
identities are required. Explicit Private references register all four actor
identities in Focused deps.json, including WindowsBase. The actor, runner and
fixture are independent non-nested trees.

During collection, only immutable source SHA checks and loaded runtime path/MVID
checks are authoritative. Instrumented runner bytes are never checked against
frozen hashes inside the collector. The unchanged frozen Collect inherently
records its own Caller/Runtime SHA fields; these are retained as observations,
never used for in-flight pristine-byte assertions. After collector exit and
restoration, Launcher checks the full recursive actor/runner/fixture inventory,
all binding bytes/SHA/MVID, harness source inventory and independent manifest
hash. Launcher bounds the collector at 180 seconds and retains full TUnit stdout
and stderr. All result receipts must be outside the guarded trees and harness.

Root-only commands, from `/workspace/ReactivePresentationFoundation`:
set `XAML_WRITER_V116_ACTOR` to the independent current product actor directory.
These commands build only Focused/Launcher; building the product actor remains
root's separate responsibility. Use fresh output directories and prefixes.

```bash
: "${XAML_WRITER_V116_ACTOR:?Set the absolute current product actor directory}"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Focused/Focused.csproj -c Release --nologo -p:BuildProjectReferences=false -p:CandidateDir="$XAML_WRITER_V116_ACTOR" -p:FixtureDir=/workspace/artifacts/xamlxmlwriter-v116-fixture-final -o /workspace/artifacts/xamlxmlwriter-v116-actual-runner
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/XamlXmlWriterParity/ActualV116/Launcher/Launcher.csproj -c Release --nologo -o /workspace/artifacts/xamlxmlwriter-v116-actual-launcher
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v116-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V116_ACTOR" /workspace/artifacts/xamlxmlwriter-v116-actual-runner /workspace/artifacts/xamlxmlwriter-v116-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v116-actual-results/plain --results-directory /workspace/artifacts/xamlxmlwriter-v116-actual-results/plain-tunit
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/artifacts/xamlxmlwriter-v116-actual-launcher/XmlWriterLauncherV116.dll "$XAML_WRITER_V116_ACTOR" /workspace/artifacts/xamlxmlwriter-v116-actual-runner /workspace/artifacts/xamlxmlwriter-v116-fixture-final /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity /workspace/artifacts/xamlxmlwriter-v116-actual-results/coverage --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/artifacts/xamlxmlwriter-v116-actual-results/coverage-tunit
```

Coverage has no include/exclude filters or settings file. Launcher rejects
filter/settings options. Root must inspect the unfiltered full Cobertura report,
all stable differences, runtime audits and post-restoration receipts before
making any actual acceptance or coverage claim. Genuine replay proves harness
reproduction only.
