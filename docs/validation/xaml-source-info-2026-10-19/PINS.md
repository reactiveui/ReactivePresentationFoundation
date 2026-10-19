# XamlSourceInfo pins

These pins identify the final reviewed inputs and results.

## Final integration state

| Input | Exact pin |
| --- | --- |
| Full technical carrier evidence base | main `63f06619edad5abc203ed51082151bf80dc444f0` |
| Final admission/current-main base | main `9e6437862e2ccd993010d917df9a687dec515d72`; direct parents after the technical base are `24a49805e9f5f0bd03f2f229aecb8f4335cbbd1c` and then `9e643786` |
| Original prepared code packet | `/workspace/scratch/xaml-source-info-final-v3899`; manifest SHA-256 `69d7c1d121637c7dc11bc3987c0d711c55a6700aa9e92c7bffd6396193d305ee` |
| Original documentation packet | `/workspace/scratch/xaml-source-info-docs-v3907`; manifest SHA-256 `b79c1dba2be6923c320cbe06813e572d5806937018ed295de55807f5436635a4` |
| Final product source | SHA-256 `2488aaf4d1f5ebc00d38dc51711920d1b02b3bdb922ae04333960d413f5704d8` |
| Final main test | SHA-256 `b15a5697ef2e5352bff0bc3c46b8d98d233bcf508695e1fc676bca2e4605252a` |
| Coverage mutator source | SHA-256 `cbf71fa453246392ffefd82449ad49fb71d11435827e7a5d53637b799e87b002` |
| Metadata inspector source | SHA-256 `86879213fd8213f0e7a1cb3fb86d98828160ac12ef4239f78fb9374b9ae7fe9d` |
| Negative-control source | SHA-256 `3806a8ddc8ce2949b9d4e57a7b35104a74cccd014f66e078bb232b4c7d308461` |
| Matrix, test, and coverage evidence | `docs/validation/xaml-source-info-2026-10-19/Evidence/root-v3907/` |
| Ordered metadata, mutation, resource, caller, and package closure | `docs/validation/xaml-source-info-2026-10-19/Evidence/downstream-v3948/` |
| Current-main admission successor | `docs/validation/xaml-source-info-2026-10-19/Evidence/current-main-v3952/` |
| Downstream component manifest | `Evidence/downstream-v3948/MANIFEST.sha256`; 232 repo-relative rows, excluding only itself; SHA-256 `e3e91820dc7886965d9f38db57195e17ac13a2e9ba85fd09da1347d037c816aa` |
| Final staged-cohort manifest | `docs/validation/xaml-source-info-2026-10-19/Evidence/root-v3907/MANIFEST.sha256`; repo-root paths cover every intended staged XamlSourceInfo cohort blob except the manifest itself; its SHA-256 is recorded by the external independent-review packet to avoid a circular tracked hash |

The original packet hashes identify preparation inputs. Root corrections changed the final source, test, caller, and tool bytes; the accepted actors and receipts bind the final hashes above.

## Actor provenance

The test matrix and downstream package closure were built in different sealed contexts. Their complete assembly hashes therefore differ even though each selected `XamlSourceInfo` block has the same exact ordered runtime profile.

| Target | Retained matrix actor | Clean downstream and package-source actor |
| --- | --- | --- |
| `net8.0` | `12bea38255246dc13e547b12b4b25be252fba017dd0f41eacc2693ea88de8e24` | `3f499e1f07fcf447c60b6b69e747dea7c8d918d6087c5920407030aa12031b21` |
| `net9.0` | `123fb480f2d81e1b9abc1641bda150e35b6492db44c5b2de9c34840e4d74eac0` | `41c19242ae7ae0e559b6544254c073da7013e6b09f2919359f78e2246dca9487` |
| `net10.0` | `d226325c4e84e4551bd065d1cbe488472acf4fb49330e11b6dc79b91d126f8a7` | `19d912ec89daafcf0ce6b5c13426e48143652d49dde88cff75d1f654f2c57d6f` |
| `net11.0` | `423dd66f908bacbe1fb6bd4f701fe0aa31182f9cc7c180373a8dedaaebecfee0` | `44d945ba1aa6af59a407ca490ad298beb2999ab149fe5c6a5ff541fb3b79f9f1` |

The exact admission-base actors are:

| Target | Current-main actor and current package actor SHA-256 |
| --- | --- |
| `net8.0` | `8eb23d8dd1c0a226860884d10c2502befceb3981200195be66bc197951a45792` |
| `net9.0` | `a733ad78abbd70fe6b8a830c9055f0c6f6879756a5f42fdca5028492ebffba73` |
| `net10.0` | `ca6f95b8f4fd68df2c47348b325ea1d9ee93efd4f1c0c6e9cf46c390e886eef1` |
| `net11.0` | `0cce983533fd86846491d30a26795f6419d8483ec2de46b086b60723f5b31f11` |

The complete actor bytes changed after `63f06619` because `24a49805` changed the compiled `Transform3D.cs` source and deterministic debug identity. All four admission actors still have the exact official 65-line selected `XamlSourceInfo` block, SHA-256 `7899be105427fb120a4ecb0760b639a3259e532e4e5b75cabf5fe6cd9b3509f7`.

## Authority

| Input | Exact pin |
| --- | --- |
| WPF reference package | Microsoft.WindowsDesktop.App.Ref 10.0.13; SHA-256 `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Reference `PresentationCore.dll` | 546,128 bytes; SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`; MVID `bdcaeba9-f472-4daf-93fa-96278e75bfdb` |
| WPF runtime package | Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13; SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Runtime `PresentationCore.dll` | 8,324,904 bytes; SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`; MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f` |
| WPF source | dotnet/wpf `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; archive SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Selected source member | SHA-256 `97c5cabfed4d5f04d0f0c537d14d72e6768b72d3134b55a01d6d27023d556567` |

Both official assemblies have identity `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

## Selected metadata and IL expectations

- Type flags: `1048577` (`Public | BeforeFieldInit`); base `System.Object`; no interface, event, or nested type.
- Constructor flags: `6278`; parameters `sourceUri`, `lineNumber`, and `linePosition`; no defaults, modifiers, or custom attributes.
- Getter flags: `2182`; private-setter flags: `2177`; backing-field flags: `1`.
- URI parameter, property, getter, private setter, and backing field are nullable-oblivious (`Unknown`).
- Runtime/candidate debugger blob: `01003B7B6C696E653D7B4C696E654E756D6265727D2C206F66667365743D7B4C696E65506F736974696F6E7D2C207572693D7B536F757263655572697D7D0000`.
- The constructor calls `System.Object::.ctor()`, then the `SourceUri`, `LineNumber`, and `LinePosition` setters in that order. Each accessor touches only its matching field.
- The reference assembly omits the debugger/private compiler profile. The runtime and candidate retain it. No resource row is attributable to this type.

## Technical-closure package

| Input | Exact pin |
| --- | --- |
| Package | `RPF.PresentationCore.0.1.0-preview.0.832.nupkg`; 1,867,519 bytes; SHA-256 `f9db58ce75d01d9dd37c2a8161920a5711943015e9e91fdd87dfb63fe526fa59` |
| Packed README | SHA-256 `2c9df358505489eaabd9676581da37f6051388de1c850e78b89ea4bdca0b3dca` |
| Primary library assets | One `PresentationCore.dll` and one XML file for each of the four targets |
| Existing satellite/resource assets | 52 resource assemblies across 13 cultures per target; 60 total `lib/` assets and 67 total package entries |
| Exclusions | No PDB or validation payload |
| Clean local feed | 45 packages; restore exit 0 |
| Actor binding | All eight primary package DLL/XML assets are byte-identical to the clean downstream source actor for its target |

## Current-main admission package

| Input | Exact pin |
| --- | --- |
| Package | `RPF.PresentationCore.0.1.0-preview.0.834.nupkg`; 1,867,607 bytes; SHA-256 `bf95818331566f491c8e0e0ce643ea58dedae49ccaab0cf5db3e6e258d20cb54` |
| Inventory | 67 entries; 60 `lib/` assets; four primary DLL/XML pairs; 52 satellites across 13 cultures per target; no PDB |
| Actor binding | Each primary package DLL is byte-identical to the corresponding current-main actor listed above |
| Callers | Project-local restore, build, actor binding, and execution pass on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
