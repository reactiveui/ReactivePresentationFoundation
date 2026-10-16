# ModifierKeysConverter validation

Converter-v12 status: **passed independent root acceptance**. Canonical converter metadata matches, all **89 retained genuine WindowsBase observations** match exactly, and the root focused suite passes **2/2 plain and 2/2 with coverage**. The whole converter file reaches **54/54 executable lines and 48/48 branches (100% each)**. See the [behavior guide](../../docs/modifier-keys-converter.md).

## Evidence boundaries

| Evidence | Scope | Retained records |
| --- | --- | --- |
| Canonical metadata | Microsoft.WindowsDesktop.App.Ref 10.0.13 WindowsBase; converter declarations, parameter names, flags, nullable metadata, and attribute constructor signatures | `reference-metadata.json`, `reference-normalized.json`, `root/actor-public-metadata.json`, `root/actor-normalized-metadata.json` |
| Genuine public runtime matrix | Managed WindowsBase 10.0.12; 89 public observations, including errors; exact equality of complete observation arrays | `official-public-probe.json`, `official-public-probe.stderr`, `root/actor-public-matrix.json`, `root/actor-oracle-observations.json`, `root/actor-actor-observations.json` |
| Canonical typed caller | Unchanged caller compiled against the canonical reference; genuine and product execution | `frozen-caller.sha256`, `oracle-typed.txt`, `oracle-typed-before.json`, `oracle-typed-after.json`, `root/actor-plain.txt`, `root/actor-coverage.txt` |
| SOURCE GUIDANCE | Public MIT WPF v10.0.0 C#; parser behavior and formatting order | `source-guidance.json`, `upstream-ModifierKeysConverter-v10.0.0.cs.txt`, `upstream-LICENSE.TXT`, `upstream.sha256` |
| Source and consumer checks | Frozen product source and canonical caller, full repository source preflight, discovery and property-descriptor integration | `frozen-source.sha256`, `frozen-validation.sha256`, `source-preflight.txt`, `preflight-metadata.json`, `preflight-normalized.json` |
| Independent root coverage | One unfiltered actual-DLL report; whole `ModifierKeysConverter.cs`, no line ranges | `coverage-manifest.json`, `root/actor-coverage.cobertura.xml.gz`, `root/actor-coverage-receipt.json` |

Record paths above are relative to [records](records/). The independent acceptance log is [root-modifier-keys-converter-review-v12.log](../../artifacts/root-modifier-keys-converter-review-v12.log). [Worker records](records/worker/) are distinct from the [root rerun](records/root/); they are not merged into the acceptance report.

The converter-v12 normalization selects only `ModifierKeysConverter`. Its focused typed test separately checks the enum's `TypeConverterAttribute(Type)` constructor and payload, plus `TypeDescriptor` discovery. This is historical converter-only coverage. The later serializer-v13 section compares the complete enum and `ModifierKeysValueSerializer`, including `ValueSerializerAttribute(Type)`; see the [serializer behavior guide](../../docs/modifier-keys-value-serializer.md) and [serializer validation records](../ModifierKeysValueSerializer/README.md).

The genuine probe uses `artifacts/reference-extension-oracle/WindowsBase.dll` with `COMPlus_ReadyToRun=0`; its assembly identity is `WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The 10.0.12 package provenance is recorded in `source-guidance.json`. Public-source guidance supplements the genuine observations and does not add oracle rows. The focused product assertions extend coverage to all 16 valid combinations, invalid flag boundaries, aliases, Unicode whitespace, cultures, empty-token prefix handling, unsupported inputs/destinations, context access, and consumer conversion.

## Frozen identities and acceptance

The root-built actor directory is [artifacts/input-converters-wb-composed-v12/actor](../../artifacts/input-converters-wb-composed-v12/actor/). Its [actor.sha256](../../artifacts/input-converters-wb-composed-v12/actor.sha256) binds the WindowsBase implementation and facade, PresentationCore facade, System.Xaml, RPF.Core, and their PDBs. PresentationFramework is not needed by this validation.

| Input | SHA-256 | MVID |
| --- | --- | --- |
| RPF.WindowsBase.dll | `8cc8e8c6ca1b5e5ec919a07d6ec3fbdb875949affad2f786800050cc0de42512` | `84908683-bade-46e2-80a4-63ecf82e9572` |
| ModifierKeysConverter.Genuine.dll | `58ea9cdb0c5384a7019f2341ee3f6ca030954ecc39aee507da7977dadbbec470` | `bd9b8d1e-0f1a-4c21-a4d1-5825bab98707` |

The frozen converter source SHA-256 is `c0ee4cee27dac3e3591bc985dec7fbfa71fa5229e893caf568e9645f9cfb6dda`; the frozen `ModifierKeys.cs` SHA-256 is `7efff6c500fa61ebd6448a03cd6793e93e370452248cefe6017277e1f1f3f40c`. Canonical caller source SHA-256 is `13a8c0056f2e56575ce603baf32ae86ff74d4be615ae05d28750eb9f223ffa60`. These identify this snapshot, rather than any later serializer work or product build.

The C# evidence launcher compares every frozen actor DLL/PDB with its execution copy and compares the canonical caller DLL/PDB before launch. Its immutable prelaunch manifest pins hashes, paths, and MVIDs; runtime tests assert the loaded actor and caller paths and MVIDs. During collection the test does not require the instrumented execution copy to retain its pristine hash. After each run, the launcher verifies exact restoration of all pinned files, including frozen originals, runner inputs, and caller. Root `actor-plain-after.json` and `actor-coverage-after.json` both report `ExitCode: 0` and `restored: true`.

The root coverage receipt passes the 98% gate for the complete `src/RPF.WindowsBase/ModifierKeysConverter.cs` file. Non-executable declarations and enum attributes do not enter either denominator. The collector's aggregate assembly coverage is broader than this selected converter scope; the gate derives the stated counts from the single unfiltered report.

[Product-build records](records/product-build/) retain successful WindowsBase, PresentationCore, WindowsBase facade, and PresentationFramework build logs, each with zero warnings and zero errors. They also retain source/dependency hash guards and the frozen actor hashes. PresentationFramework's successful build is downstream integration evidence; it is not part of the focused runtime actor.

## Rerun

From the repository root, with the frozen actor, built validation tools, coverage gate, and `/workspace/toolchains/dotnet/dotnet` available, the independent root command is:

```bash
bash validation/ModifierKeysConverter/rerun.sh \
  "$PWD/artifacts/input-converters-wb-composed-v12/actor" \
  "$PWD/validation/ModifierKeysConverter/records/root/actor" \
  "$PWD/validation/ModifierKeysConverter/bin/root-execution"
```

The script checks frozen source/caller hashes, builds only the focused validation project against the supplied actor, copies inputs to the separate execution directory, runs plain and coverage tests through the evidence launcher, applies the whole-file coverage gate, and compares canonical metadata and every genuine observation. It rewrites the selected record prefix; choose a fresh prefix and execution directory to preserve acceptance records. It does not rebuild product assemblies, regenerate the canonical caller, or rerun the genuine oracle. Subsequent changes to the frozen enum source require a new snapshot rather than silently reusing this acceptance evidence.
