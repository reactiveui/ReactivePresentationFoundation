# ModifierKeysValueSerializer validation

Serializer-v13 status: **passed independent root acceptance**. Complete `ModifierKeys` enum and `ModifierKeysValueSerializer` metadata matches the canonical reference, **111/111 genuine WindowsBase observations** match exactly, and the root focused suite passes **2/2 plain and 2/2 with coverage**. One unfiltered actual-DLL report covers the whole serializer file at **4/4 executable lines and 2/2 branches (100% each)**. See the [behavior guide](../../docs/modifier-keys-value-serializer.md).

## Evidence and scope

| Evidence | Scope | Records |
| --- | --- | --- |
| Canonical metadata | Microsoft.WindowsDesktop.App.Ref 10.0.13 WindowsBase; complete enum and serializer public/protected declarations, underlying type, constants, flags, parameter names, nullable metadata, and attribute constructor signatures | [reference-normalized.json](records/reference-normalized.json), [root-v13-public-metadata.json](records/root-v13-public-metadata.json), [root-v13-normalized-metadata.json](records/root-v13-normalized-metadata.json) |
| Genuine runtime | WindowsBase 10.0.12; 111 public observations, exact complete-array equality including exception types, messages, and parameter names | [official-public-probe.json](records/official-public-probe.json), [official-public-probe.stderr](records/official-public-probe.stderr), [root-v13-oracle-observations.json](records/root-v13-oracle-observations.json), [root-v13-actor-observations.json](records/root-v13-actor-observations.json) |
| Canonical typed caller | Unchanged canonical-reference caller executed against genuine and product assemblies | [genuine-typed.txt.gz](records/genuine-typed.txt.gz), [genuine-typed-runtime.json](records/genuine-typed-runtime.json), [root-v13-plain-runtime.json](records/root-v13-plain-runtime.json), [root-v13-coverage-runtime.json](records/root-v13-coverage-runtime.json) |
| Source preflight | Full repository source configuration and frozen serializer/enum sources | [source-preflight.txt.gz](records/source-preflight.txt.gz), [frozen-source.sha256](records/frozen-source.sha256) |
| Root tests and coverage | Whole serializer file, one unfiltered report, no source/member/module filters or merged reports | [root-v13-plain.txt](records/root-v13-plain.txt), [root-v13-coverage.txt](records/root-v13-coverage.txt), [root-v13-coverage.cobertura.xml.gz](records/root-v13-coverage.cobertura.xml.gz), [root-v13-coverage-receipt.json](records/root-v13-coverage-receipt.json) |

The independent acceptance log is [root-modifier-keys-serializer-review-v13.log](../../artifacts/root-modifier-keys-serializer-review-v13.log). Records prefixed `worker-v13-final-` retain the worker's separate final run; records prefixed `root-v13-` retain the independent root rerun. They are not merged.

The metadata normalization includes both complete types. In particular, it checks **both** `TypeConverterAttribute(Type)` and `ValueSerializerAttribute(Type)` constructor signatures and payloads on the enum, as well as `FlagsAttribute`. The serializer has a public parameterless constructor and four non-final virtual overrides with canonical parameter names and oblivious nullable metadata.

The genuine probe uses `artifacts/reference-extension-oracle/WindowsBase.dll` with `COMPlus_ReadyToRun=0`. The [oracle input hashes](records/oracle-inputs.sha256) identify its inputs. All retained behavior observations are genuine managed WindowsBase observations executable on Linux; no branch in this section is labelled native-blocked. The matrix covers null/invalid/alias text, all 16 valid enum combinations and invalid flag boundaries, wrong boxed types, type/property discovery, and a temporary `TypeDescriptionProvider`. Provider rows verify null converter context, null read culture, invariant write culture under `fr-FR`, independent capability checks, exception propagation, and provider restoration. The supplied serializer context throws on access, verifying that the serializer does not consume it.

## Frozen inputs and identity

The [root-built actor](../../artifacts/modifier-keys-serializer-composed-v13/actor/) is bound by [actor.sha256](../../artifacts/modifier-keys-serializer-composed-v13/actor.sha256). It contains RPF.WindowsBase, the WindowsBase and PresentationCore facades, System.Xaml, RPF.Core, and their PDBs.

| Input | SHA-256 | MVID |
| --- | --- | --- |
| RPF.WindowsBase.dll | `e80fb12edafaabdb9d9c87b5aa4e14bf1449b197c0fdd778426fdbb550ed1c23` | `636a12c2-a5ce-41c9-bc30-39a1d1b8fb68` |
| ModifierKeysValueSerializer.Genuine.dll | `8be6f902351eedb7dbd827ad5c174c6462175550eaa18efa045bb7d1afdfbbbe` | `f1d8c619-d42d-4ac0-9f33-11f1f2bed0ef` |

Frozen source hashes are `d7f66e30f0de527aae3a5c3695d3cf4cc3d44e9c7d993bd1c20270e96b6b5014` for `ModifierKeysValueSerializer.cs` and `0088d91107878bbd962ab8afa8b70ec244ea7eab86f3fbc8c7d5c057842b9d1e` for `ModifierKeys.cs`. The caller PDB hash is `158eb0b36448d126e83701938e1da4378af6846ba89424cfd829871fdc396e5d`.

The C# evidence launcher compares frozen actor DLL/PDB originals and canonical caller DLL/PDB originals with their execution copies before launch. Its immutable prelaunch manifest binds SHA-256 hashes, MVIDs, and paths; runtime tests verify the loaded actor/caller paths and MVIDs. Coverage may instrument execution copies, so runtime checks do not demand pristine execution-copy hashes during collection. The launcher subsequently verifies exact restoration of every pinned input, including frozen originals and execution copies. Root [plain-before](records/root-v13-plain-before.json) and [coverage-before](records/root-v13-coverage-before.json) manifests retain the bindings; [plain-after](records/root-v13-plain-after.json) and [coverage-after](records/root-v13-coverage-after.json) both record `ExitCode: 0` and `restored: true`.

An initial worker attempt rebuilt the canonical caller after a Git revision change. SDK-generated informational-version metadata changed its hashes, and the prelaunch gate rejected it before actor tests ran. [worker-v13-initial-failure.json](records/worker-v13-initial-failure.json) and [worker-v13-initial-rebuilt-caller.sha256](records/worker-v13-initial-rebuilt-caller.sha256) retain that failure. Final acceptance restored the unchanged original oracle caller. Its DLL and PDB are retained as [gzip fixtures](records/frozen-caller/), with separate [archive hashes](records/frozen-caller-archives.sha256) and [uncompressed hashes](records/frozen-caller.sha256); replay restores missing originals and then verifies their hashes. Raw caller DLL/PDB files are generated local inputs, not committed fixtures.

The whole-file coverage gate uses a 98% threshold and no line ranges. Its 100% counts apply only to the four executable serializer lines and their two branches. Enum declarations and attributes do not enter either denominator. Broader assembly coverage in the raw report is not an overall parity measure.

## Replay

From the repository root, with the frozen actor, built coverage gate, and `/workspace/toolchains/dotnet/dotnet` available, the exact independent root rerun command is:

```bash
bash validation/ModifierKeysValueSerializer/rerun.sh \
  "$PWD/artifacts/modifier-keys-serializer-composed-v13/actor" \
  "$PWD/validation/ModifierKeysValueSerializer/records/root-v13" \
  "$PWD/validation/ModifierKeysValueSerializer/bin/root-v13"
```

The script verifies source/archive hashes, restores missing canonical caller DLL/PDB files from gzip, builds only metadata/evidence tools and focused tests, and verifies the unchanged caller hashes. It copies the frozen actor into separate plain and coverage execution directories, launches both runs through the evidence launcher, applies the whole-file coverage gate, compares complete canonical metadata, and compares every genuine observation. It finishes by checking frozen source/caller hashes again. It does not rebuild the product or canonical caller, or regenerate the oracle.

The command rewrites its record prefix. Use a fresh record prefix and runner directory to preserve retained acceptance evidence. Product or frozen source changes require a new snapshot rather than reusing this acceptance record.
