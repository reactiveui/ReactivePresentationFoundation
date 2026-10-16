# XAML invocation parity record

This fixture compares a frozen set of XAML schema invocation observations with RPF's actual `System.Xaml` product assembly. The canonical caller entry is `Rpf.Xaml.InvocationParity.InvocationParityCases.Run`. The companion `RunActualCallbacks` entry invokes `CallBase` on actual callback arguments; its internal assertions verify the markup-extension and type-converter handler chains, including a custom-invoker base. It uses reflection to seed the candidate callback arguments' internal cursor state so it can reach these paths. This is candidate-only supplemental evidence and is not part of the official oracle JSON comparison. No Microsoft private implementation state or method bodies are inspected.

## Scope and interpretation

The fixture covers `XamlMemberInvoker`, `XamlTypeInvoker`, `XamlValueConverter<TConverter>`, `AllowedMemberLocations`, `ShouldSerializeResult`, `XamlCollectionKind`, and `XamlSetValueEventArgs`, `XamlSetMarkupExtensionEventArgs`, and `XamlSetTypeConverterEventArgs`. Cases include getter/setter invocation, constructor selection and failure, `Add`/dictionary insertion and item enumeration, `ShouldSerializeValue`, converter construction/cache/equality, exception shapes, and callback continuation. The detailed contract is in [the invocation guide](../../docs/xaml-invocation.md).

The official observations are frozen at `records/official.json`; the original caller binary and PDB are retained compressed as `records/canonical-caller.dll.gz` and `records/canonical-caller.pdb.gz`. Their decompressed SHA-256 values are `534128a0e0c2de56445fe98c287657fc4551c4d76d3bc402e0b47b8e65492621` and `f4c44a22e49a349c10281def94500971b83656d9ef7fa5c040d17a368ad82ab7`. The frozen case source is `InvocationParityCases.cs` (SHA-256 `a98841ae799a6f291ace1d2219e7bd4575a1a4fea023bfff2e6c4fc17010ab22`); the official JSON SHA-256 is `8ddc5dc6fe6d7f27a9edb250ab13fee01ef9f24bfe0178b72988218516888853`.

## Oracle and actual actor

The canonical caller is compiled against Microsoft WindowsDesktop reference package 10.0.13, from `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll`. It is run as unchanged caller code against the genuine public System.Xaml 10.0.12 runtime files retained under `artifacts/reference-extension-oracle/`; those runtime files are hashed in `records/caller-sha256.txt`. Thus 10.0.13 supplies reference declarations, while genuine 10.0.12 supplies runtime behavior. The installed SDK pin is `11.0.100-rc.2.26504.105` in `global.json`; `records/oracle-build-v7.txt` records the caller build. Restore was up to date for that recorded build.

The repaired actual-host run used the composed actor at `artifacts/xaml-schema-composed-v66/actor/`. `System.Xaml.dll` SHA-256 is `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162`, with MVID `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`; the matching PDB SHA-256 is `480e8a5bc69e3b5dcc2ef9d9d3058f502b3d5ee5bcc1aa3de6c2c9e640f88669`. The complete actor dependency SHA list is `artifacts/xaml-schema-composed-v66/actor.sha256`. The unfiltered cohort run is `validation/XamlSchemaFoundationParity/records/actual-attempt1-v66/`. The independent root review on the same actor and frozen package v61 is retained at `validation/XamlSchemaFoundationParity/records/root-review-v69/`.

The frozen official invocation observations matched on this actor, and all supplemental `RunActualCallbacks` assertions passed. In the same unfiltered host run, all nine requested D9 files were represented by their own per-file receipt when executable code applied. The shared report records:

| File | Lines | Branches |
| --- | ---: | ---: |
| `XamlMemberInvoker.cs` | 39/39 (100%) | 32/32 (100%) |
| `XamlTypeInvoker.cs` | 65/65 (100%) | 58/58 (100%) |
| `XamlValueConverter.cs` | 41/41 (100%) | 38/38 (100%) |
| `XamlSetValueEventArgs.cs` | 9/9 (100%) | 0/0 (not applicable) |
| `XamlSetMarkupExtensionEventArgs.cs` | 11/11 (100%) | 6/6 (100%) |
| `XamlSetTypeConverterEventArgs.cs` | 16/16 (100%) | 6/6 (100%) |
| `AllowedMemberLocations.cs` | N/A: declaration-only | N/A |
| `ShouldSerializeResult.cs` | N/A: declaration-only | N/A |
| `XamlCollectionKind.cs` | N/A: declaration-only | N/A |

The three enum rows are not reported as 100% coverage. The independent own-product PE/portable-PDB audit at `validation/XamlSchemaFoundationParity/records/cohort-repair-v67/actual-body-audit.json` found no IL bodies or executable sequence points for these files. The audit pins the same DLL/PDB and MVID and reports N/A for declaration-only source.

The repaired unfiltered cohort run records all 6,296 genuine observations as passing. All 28 per-file coverage receipts pass the 98% gate, with aggregate coverage of 1,995/1,999 lines and 1,856/1,871 branches; generated-call coverage also passes 4/4. The focused run exited 0. Independent root review v69 also exited 0 with an empty failure list; its restoration receipt records `restored: true`, `sameFileSet: true`, and `manifestUnchanged: true`. The applicable invoker/converter and callback-argument per-file receipts pass with no exemption. The initial v57 run's failures are retained as historical evidence under `records/actual-attempt1-v57/observations/failures.json` and are superseded by the repaired cohort result. Repair evidence is under `records/cohort-repair-v67/`; the full source build completed in 10.07 seconds with zero warnings/errors. Its independent public metadata comparison passes with no differences and no declared-owner exemption, scoped to 21 public/protected types and 490 metadata rows plus explicit interface contracts. Metadata comparison does not inspect Microsoft method bodies or execute Microsoft private implementation.

## Source and caller pins

Source SHA-256 values at the recorded actor snapshot:

| Source | SHA-256 |
| --- | --- |
| `src/RPF.System.Xaml/Schema/XamlMemberInvoker.cs` | `6dbc1fac623963acf04e716bafdc7f51f6ffd73c8ba144b1c054c7c4509b09c0` |
| `src/RPF.System.Xaml/Schema/XamlTypeInvoker.cs` | `a39daa6407b21d7661ef0455f0409f34cd981d217933da22057314f49937e78a` |
| `src/RPF.System.Xaml/Schema/XamlValueConverter.cs` | `f4c1fc88732924a05f25fe293e6a322a19edda1ed4ffff1dd85ead9beae9c073` |
| `src/RPF.System.Xaml/Schema/AllowedMemberLocations.cs` | `701e36eba2b07a742d4171c8de448e093ebc3e88d1888a79891e0472c4e30042` |
| `src/RPF.System.Xaml/Schema/ShouldSerializeResult.cs` | `ea7b0428385e35a334dcc4155b09ee997c5feaedb447a1fca277c42c1bf85334` |
| `src/RPF.System.Xaml/Schema/XamlCollectionKind.cs` | `393f3be582af1df4e058c35b56604f5dd5a519909bf62d6f284b9c91bfd83419` |
| `src/RPF.System.Xaml/Markup/XamlSetValueEventArgs.cs` | `35847803935e7a0bce4905e7fdf2032327009234fe9031a3a7f6e69c53637251` |
| `src/RPF.System.Xaml/Markup/XamlSetMarkupExtensionEventArgs.cs` | `8efd79d02781b781c6d47b6bf1dc9df44f61ac8f389b58e3ee0dd0977d124a60` |
| `src/RPF.System.Xaml/Markup/XamlSetTypeConverterEventArgs.cs` | `d9c58844fea35b166dd1dff2dcd9a3dd29d82a88f26ca0d16ef2b0496f944b69` |

The frozen caller's compressed files, expected-output JSON and source are retained in this directory. `records/caller-sha256.txt` records caller, reference runtime and companion hashes. The actor hash manifest and per-file validation receipts are retained in the shared XamlSchemaFoundationParity evidence tree. These pins identify the evidence; source changes require a fresh comparison.

## Public source guidance and license

Implementation guidance was downloaded on 2026-10-16 from the public dotnet/wpf `v10.0.0` sources. The exact retained files and hashes are listed in `records/guidance/sha256.txt`, and provenance plus URLs are in `records/guidance/provenance.txt`. The sources are licensed under MIT; the retained license is `artifacts/xaml-schema-design-v39/guidance/LICENSE.TXT`. Guidance files include `XamlValueConverter.cs` (`bd2f0679538633ccaeaddde3d349f6586701d3fd0210c7177413be38e1b68587`), `XamlSetValueEventArgs.cs` (`1e4aca0dc7d7984cf2ca40a50e11634746a8b3716a9e4120a92ce98bc9db0d87`), `XamlSetMarkupExtensionEventArgs.cs` (`4442abd5e43f91ea1fd0823b289fbe98723f19e565747caa5f1f60675e24d501`), and `XamlSetTypeConverterEventArgs.cs` (`e546709e52f48f60da111a4c4b5c3c8d1a5dfe0efc5d3e3b62fdb026ddbbf612`). These public source excerpts are design guidance; the behavior oracle remains the genuine 10.0.12 runtime and the candidate behavior remains the frozen RPF comparison described above.

## Reproduction boundary

`records/official.json` is the immutable expected record. `records/canonical-caller.dll.gz` and `.pdb.gz` retain the original caller; the project definition shows its 10.0.13 compile reference. The accepted v69 review pins the restored original caller, actor and dependency snapshot against the unfiltered host report. A source change requires a fresh comparison. This documentation update did not run a build or test.
