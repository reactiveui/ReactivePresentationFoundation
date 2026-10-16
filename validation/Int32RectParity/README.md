# Int32Rect family validation

This standalone harness validates `System.Windows.Int32Rect`, `System.Windows.Int32RectConverter` and `System.Windows.Converters.Int32RectValueSerializer`. The accepted root review is dated 2026-10-16 and uses the root-built `artifacts/geometry-int32-rect-composed-v16/actor` snapshot. No product project is built by this harness.

## Accepted evidence

The independent root log is [root-int32-rect-review-v16.log](../../artifacts/root-int32-rect-review-v16.log). Top-level [records](records) contain the root rerun outputs. The earlier worker execution is preserved separately under [worker-v16-20261016T2008Z](records/worker-v16-20261016T2008Z); it is not an additional root review.

| Check | Root result |
| --- | --- |
| Focused canonical typed caller test | 1 passed, 0 failed, 0 skipped |
| Genuine managed WindowsBase behavior observations | 5,008/5,008 match |
| Canonical 10.0.13 declaration comparison | Pass, including attribute constructor signatures |
| Whole three-file executable coverage | 43/43 lines, 34/34 branches; 100% each |
| Post-collector originals and copies | Every DLL/PDB/caller restored exactly |

The caller exercises all-zero `Empty`, negative dimensions, integer limits, mutation, `HasArea` and short-circuit predicates, all equality entry points and hashing, grammar and overflow failures, cultures and custom format providers, `TypeDescriptor`, converter conversions, serializer conversions and discovery. [runtime-receipt.json](records/runtime-receipt.json) records the behavior result. The single **unfiltered** actual-assembly Cobertura XML is retained as `records/coverage.cobertura.xml.gz`; [coverage-receipt.json](records/coverage-receipt.json) measures the entire three new files, without line ranges, module/source/member collection filters or report merging. Other modules' aggregate coverage does not describe this family's changed-code gate.

The canonical reference is `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll`; genuine public observations come from the managed WPF 10.0.12 runtime. [reference-metadata.json](records/reference-metadata.json), [actor-metadata.json](records/actor-metadata.json) and [genuine-metadata.json](records/genuine-metadata.json) retain the public declaration metadata. Comparison includes public/protected members, public fields and constants, interfaces and explicit interface declarations, flags, parameter names, attributes with decoded constructor signatures, and nullable metadata. No private Microsoft state or method bodies were inspected.

## Explicit baseline differences

[serialization-flag-divergence.json](records/serialization-flag-divergence.json) records a real version discrepancy: genuine 10.0.12 public `Type.IsSerializable` is `true`, whereas canonical reference 10.0.13 and product are `false`. Public v10.0.0 source guidance also has `[Serializable]`. Product follows the canonical reference metadata. Agreement of 5,008 behavior observations does **not** claim full runtime serialization-flag parity; the genuine public flag observation is retained in [genuine-runtime-receipt.json](records/genuine-runtime-receipt.json).

Raw `Int32Rect` ClassLayout is `PackingSize=0, Size=1` in the reference and `PackingSize=0, Size=0` in the actor. The reference size describes a stripped declaration stub; zero in product metadata permits the natural managed struct layout and does not mean a zero-byte runtime struct. Declaration normalization compares packing and omits this stub size. Public field lists are empty in both. The raw metadata remains available for review, so the declaration PASS must not be read as raw ClassLayout equality.

## Immutable execution and reproduction

`Genuine/Calls.cs` is compiled against canonical WPF references. Its retained DLL and PDB, `records/frozen-caller.dll.gz` and `records/frozen-caller.pdb.gz`, are restored exactly before collection and are never rebuilt by the guarded run. `IncludeSourceRevisionInInformationalVersion=false` and `EnableSourceControlManagerQueries=false` pin caller build metadata independently of the repository revision.

`Prelaunch` checks SHA-256, MVID and absolute paths for the frozen actor and runner copies, including the canonical caller, before collection and passes an immutable manifest into the child. The focused test verifies the manifest hash and loaded paths/MVIDs against those prebound values. Collector instrumentation may change runner files on disk; runtime does not require their pristine on-disk SHA during collection. [prelaunch-manifest.json](records/prelaunch-manifest.json) and [postlaunch.json](records/postlaunch.json) preserve the original/copy identities and exact post-collection DLL/PDB/caller restoration. Source, caller and harness checksums are also checked before and after execution.

The root rerun command from repository root is:

```bash
bash validation/Int32RectParity/RunGuarded.sh artifacts/geometry-int32-rect-composed-v16/actor > artifacts/root-int32-rect-review-v16.log 2>&1
```

It uses the existing root-built actor, builds only validation runners, restores the frozen canonical caller, executes under `COMPlus_ReadyToRun=0`, compares declarations, and invokes the shared `ChangedCodeCoverage` gate. Preserve accepted records before a subsequent run because the command writes top-level records. The retained metadata reader and shared gate binaries must already be available; root owns producer builds.

Frozen product source SHA-256 values are:

```text
5dc5e5fd73edc23ab7ba6f278a01b97c3a939ef8dae90569aa505909baa0e7a9  src/RPF.WindowsBase/Int32Rect.cs
1d641c960f2070889dd3ab2ab5fc0c5161cb172713e99197375ac3b611b3d64b  src/RPF.WindowsBase/Int32RectConverter.cs
d9d9bf5b4381d34c2873278b7b3540d9fa87d5ff13e98ebe61d500b40387484d  src/RPF.WindowsBase/Converters/Int32RectValueSerializer.cs
```

Frozen canonical caller DLL SHA-256 is `8cb48d0fc7332a022f59a2b73fd3cc1a2b529f5577d6fdc3456cc27795279dfc`; its PDB SHA-256 is `c0bc94cad729bcb47fc45326910841e62b22eab7beb2ae07ba69d1d70b200395`. The root actor `RPF.WindowsBase.dll` SHA-256 is `e8cb9a801a91f380eec0ee966b824bca40a51a79c70baf54995de50d08dd6c82`, MVID `e349592a-a445-43b5-abce-15e0f8243909`; caller MVID is `4b3d893c-0198-4386-81c2-42adbf593750`.

## Public source guidance

The genuine public oracle ran before implementation. Public MIT `dotnet/wpf` tag `v10.0.0` C# sources supplied implementation guidance separately from the 10.0.13 declaration baseline and 10.0.12 runtime observations. [guidance-provenance.txt](records/guidance-provenance.txt) retains source URLs, retrieval date and SHA-256 values for `Int32Rect.cs`, generated `Int32Rect.cs`, `Int32RectConverter.cs`, `Int32RectValueSerializer.cs` and the [MIT license](records/WPF-MIT-LICENSE.txt). Sources originate in [dotnet/wpf v10.0.0](https://github.com/dotnet/wpf/tree/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows). The version distinction, including serialization metadata, is deliberate and disclosed above. This managed family probe establishes no native Windows rendering result.
