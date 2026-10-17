# KeyTime declaration, behavior guidance, and validation evidence

Large generated JSON records are stored losslessly as `.json.gz`. Before replaying the metadata commands after a fresh checkout, restore their exact pinned bytes from the repository root:

```bash
/workspace/toolchains/dotnet/dotnet run --project validation/KeyTimeParity/Restore/Restore.csproj -c Release -- /workspace/ReactivePresentationFoundation
```

The restore helper checks every decompressed SHA-256 and preserves existing files, rejecting differing existing records. `compressed-evidence.sha256` pins these records across both KeyTime validation folders.

See [DESIGN-HANDOFF.md](DESIGN-HANDOFF.md) for the exact three-type contract, evidence, and source-guided behavior. The user-facing contract is summarized in [docs/key-time.md](../../docs/key-time.md).

Official 10.0.13 references were inspected as metadata only. A unique caller was compiled against them, frozen with its portable PDB/source checksums, then executed against verified genuine Windows Desktop 10.0.12 implementations with `COMPlus_ReadyToRun=0`. All 254 cases are blocked by DirectWriteForwarder/PresentationCore native module initialization on Linux; this is not a behavior parity result. Full recursive raw errors are retained in `frozen/expected-genuine-blocked.json.gz`.

Retained public MIT WPF v10.0.0 source provides behavior guidance. Root's actual v156 build passed the source-guided TUnit run. Its single unfiltered whole-file coverage report measured KeyTime at 52/52 lines and 20/20 branches and KeyTimeConverter at 68/68 lines and 38/38 branches (120/120 lines and 58/58 branches combined). The actual DLL/PDB enum declaration proof establishes zero MethodDef rows and zero source sequence points for KeyTimeType; see [the proof record](../KeyTimeEnumDeclarationProof/README.md). None of these results change the native-blocked genuine behavior status.

Public MIT WPF v10.0.0 files in `Guidance` provide separately labeled implementation guidance. The enum is **KeyTimeType : byte**. KeyTime accepts NaN and its NaN equality is nonreflexive. The converter is **System.Windows.KeyTimeConverter**, unsealed; there is no directly attached KeyTime serializer attribute.

Reproduce the frozen caller without building product code or recompiling against the product:

```bash
bash /workspace/ReactivePresentationFoundation/validation/KeyTimeParity/RunCanonical.sh
```

The script requires the existing verified genuine artifacts and installed toolchain. It checks compressed input hashes, restores frozen caller/host bytes, builds only the metadata helper, verifies PDB/source and execution identities, executes the caller and requires unchanged pre/post manifests. Rerun output goes to `records/rerun` by default. Root alone accepts product implementation and commits.
