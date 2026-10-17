# Int32Collection parameter names V314 — rename proof PASS; full metadata HOLD

Root completed an independent strict PresentationCore net10 build: PASS, 0 warnings, 0 errors, 35.04 seconds. The after actor is `/workspace/scratch/int32-parameters-v322/actor`, with `PresentationCore.dll` SHA256 `5901e3d98e029db5639987449fe47c01ec0afaa9ebee4da3425fbd1a295c955e`. Across all 52 parent and nested methods, `BodyIdentity` reports 52 semantic bodies and 52 raw IL bodies identical, exactly ten approved parameter renames, and no other differences. Its executable negative control correctly failed comparison after changing the Enumerator constructor's initial index. Six canonical named-argument forms compiled against the actual product and passed basic runtime assertions. Since IL remained byte-identical, this proof makes no collection coverage claim.

This narrow rename result does not pass the complete V309 metadata contract. Both V309 modes still fail with 182 differences and no owner exemption, including parent attributes/nullability and the physical `RPF.WindowsBase` Freezable owner mismatch. Genuine collection runtime parity remains blocked by Linux native DirectWrite dependencies. Complete root evidence, exact before/after source snapshots and SHA256SUMS are in [docs/validation/int32-collection-parameters-2026-10-17](../../docs/validation/int32-collection-parameters-2026-10-17/README.md). Existing converter acceptance is unchanged.

## Preparation record

The following source-only preparation record describes the state before root execution; its HOLD statements are historical, and the actual result above supersedes them.

Source-only preparation. No product file was edited, and the preparer ran no build, test, PE extraction, IL comparison, named caller, Git operation, Python script or JavaScript script. These C# sources and commands have not been compiled or executed. Root must first commit the current converter documentation/source snapshot, then independently review/apply this patch, produce actual before/after builds, execute required strict checks, and write fresh verification records. No runtime or metadata acceptance is claimed here.

The reviewed [parameter-names.patch](parameter-names.patch) targets only `src/RPF.PresentationCore/Media3D/Int32Collection.cs`. [ProductDraft/Int32Collection.cs](ProductDraft/Int32Collection.cs) is the complete proposed source. Exactly ten parameter declarations change:

| Members | Position | Before | After |
| --- | --- | --- | --- |
| Add, Contains, IndexOf, Remove | 1 | item | value |
| Insert | 2 | item | value |
| CopyTo | 2 | arrayIndex | index |
| CloneCore, CloneCurrentValueCore, GetAsFrozenCore, GetCurrentValueAsFrozenCore | 1 | sourceFreezable | source |

Associated identifier uses and six XML parameter names change. Each affected method has narrow CA1725/SST1318 suppressions preserving the canonical collection parameter name where inherited collection/Freezable contracts use other names. No global suppression is added. Bodies otherwise preserve the exact source, including the unaffected `nameof(index)` exception string. The prior audit found no relevant named-argument use elsewhere in the repository and no affected `nameof` expression. No member, overload, dispatch, visibility, type, converter, serializer, adjacent collection, or nested Enumerator edit is proposed. The nested four canonical declared rows require no additions.

Prepared SHA256 anchors:

```text
14a6cd8f20f5d01c2140e16091f99542909524f704be9e7d469bad7acaf34022  original src/RPF.PresentationCore/Media3D/Int32Collection.cs
f5a05ac2806ca084ead1c1a9433a0bfeba9ae4d658fad53bdb194c5d2e735b53  ProductDraft/Int32Collection.cs
6a06c850e2b0133882b0dda6585a4938970867bc9a8e9510baf28929d4e4562e  parameter-names.patch
```

`BodyIdentity` accepts only root-provided actual before/after PresentationCore assemblies. It verifies own-source `_items`, `_version`, `CopyItems` markers before reading method bodies. No genuine Microsoft actor or reference assembly is an input. It maps all methods by physical metadata owner, name and complete decoded signature, ignoring parameter names and metadata row numbers. Public, protected, private, explicit-interface, static, constructor, and initializer bodies on the parent and all nested owners are included. Exactly the parent and Enumerator owner set is required, and added/missing methods fail.

For each method it compares method/implementation flags, body presence, max stack, InitLocals, decoded local signatures, every exception-region field, and IL instructions. Opcode bytes and non-token operand bytes remain exact. All token operands, even when token bytes are unchanged, resolve to semantic metadata identities including complete signatures, generic instantiations, modifiers, local types, user strings and physical assembly names/versions/cultures/keys/flags. The receipt also counts exact raw IL-byte matches. Unsupported tokens/opcodes/signature forms or malformed inputs throw and fail closed; no guessed fallback is used. Before/after parameter flags/defaults/sequence rows must match, with exactly the ten expected legacy-to-canonical names and no other renamed parameter. Assembly identity changes fail. Attributes, PDBs, other product types and canonical Microsoft metadata are outside this body proof.

`--write-executable-control` writes a new disposable actual after-binary copy whose Enumerator constructor starts at index 0 instead of -1. It changes one decoded opcode, validates the PE/code offset mapping, and leaves metadata names unchanged. The normal before/control comparison must fail for executable-body differences. Never execute, sign, distribute or promote this negative-control binary. This is prepared tooling, not a captured passing control.

`NamedArguments` compiles against actual build DLLs only, without compiling product source or referencing product projects. Its real C# calls use `Add(value:)`, `Contains(value:)`, `IndexOf(value:)`, `Remove(value:)`, `Insert(index:, value:)` and `CopyTo(array:, index:)`. Runtime assertions cover values/order, presence/absence, search indexes, destination offset, removal and enumeration. The caller checks the loaded PresentationCore SHA256 against the supplied actual after DLL and reports it. This small caller is a source-guided assertion of actual behavior; it supplies no genuine behavioral goldens or full collection coverage.

Root commands, from `/workspace/ReactivePresentationFoundation`, after the prerequisite converter snapshot commit and after retaining an independent strict actual before build and complete closure in a fresh absolute directory:

```sh
sha256sum src/RPF.PresentationCore/Media3D/Int32Collection.cs
patch --dry-run -p1 < validation/Int32CollectionParameterNamesV314/parameter-names.patch
patch -p1 < validation/Int32CollectionParameterNamesV314/parameter-names.patch
```

Root must then run the repository's required strict product build/check command and retain a fresh actual after build and complete closure. Both builds must use identical configuration/TFM/build properties and unchanged dependency binaries; do not rebuild only a source-linked subset or use earlier converter actors. Preserve complete logs and producer identity. The exact strict product command depends on root's selected supported build profile and is deliberately not replaced here with a permissive command.

Set the following variables to the actual independent actor directories and an unused absolute evidence directory. The example actor paths are placeholders, not existing accepted outputs:

```sh
int32_v314_before=/absolute/fresh/actual-before
int32_v314_after=/absolute/fresh/actual-after
int32_v314_evidence=/workspace/ReactivePresentationFoundation/artifacts/int32-parameters-v314-root-001
mkdir "$int32_v314_evidence"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionParameterNamesV314/BodyIdentity/BodyIdentity.csproj -c Release -o "$int32_v314_evidence/body-tool" > "$int32_v314_evidence/body-build.stdout" 2> "$int32_v314_evidence/body-build.stderr"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet "$int32_v314_evidence/body-tool/Int32CollectionBodyIdentityV314.dll" "$int32_v314_before/PresentationCore.dll" "$int32_v314_after/PresentationCore.dll" "$int32_v314_evidence/body-identity.json" > "$int32_v314_evidence/body-identity.stdout" 2> "$int32_v314_evidence/body-identity.stderr"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet "$int32_v314_evidence/body-tool/Int32CollectionBodyIdentityV314.dll" --write-executable-control "$int32_v314_after/PresentationCore.dll" "$int32_v314_evidence/executable-control.dll" > "$int32_v314_evidence/control-create.stdout" 2> "$int32_v314_evidence/control-create.stderr"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet "$int32_v314_evidence/body-tool/Int32CollectionBodyIdentityV314.dll" "$int32_v314_before/PresentationCore.dll" "$int32_v314_evidence/executable-control.dll" "$int32_v314_evidence/executable-control.json" > "$int32_v314_evidence/executable-control.stdout" 2> "$int32_v314_evidence/executable-control.stderr"
```

Inspect every exit status. The body comparison must exit 0 with `passed: true`, all methods semantically identical and exactly ten approved renames. The deliberately changed control comparison must exit 1 with `passed: false` and an Enumerator constructor executable-body difference; a crash or missing receipt is not the expected negative result.

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionParameterNamesV314/NamedArguments/NamedArguments.csproj -c Release -p:CandidateDir="$int32_v314_after" -o "$int32_v314_evidence/named-caller" > "$int32_v314_evidence/named-build.stdout" 2> "$int32_v314_evidence/named-build.stderr"
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet "$int32_v314_evidence/named-caller/Int32CollectionNamedArgumentsV314.dll" "$int32_v314_after/PresentationCore.dll" > "$int32_v314_evidence/named-run.stdout" 2> "$int32_v314_evidence/named-run.stderr"
```

Both named-caller commands must exit 0. Retain actor hashes, compiler stdout/stderr, caller stdout/stderr and all body receipts. Fresh evidence documentation must describe the executed commands, statuses, hashes, body counts and limitations. Do not rewrite earlier converter evidence as if it were captured after this rename.

The separate `validation/Int32CollectionMetadataV309` strict 31-row helper owns canonical metadata acceptance. Root must execute both `--compare` and `--compare-source` against a freshly extracted actual after actor, together with that helper's required controls. This rename does not relax raw signature owners or interface mappings. In particular, if FoundationStageA uses physical RPF.WindowsBase Freezable ownership where genuine canonical raw metadata requires WindowsBase, retain and report that mismatch honestly. No identity normalization or owner exemption may turn such debt into a strict pass. A body/caller pass cannot override a strict metadata failure.

Acceptance remains **HOLD** until root completes and reviews all required evidence. Genuine behavioral collection execution remains separately blocked by the existing Linux native-dependency limitation; this cohort makes no Microsoft runtime, frozen-golden, full collection support, package, all-TFM, coverage or Windows-runtime claim.
