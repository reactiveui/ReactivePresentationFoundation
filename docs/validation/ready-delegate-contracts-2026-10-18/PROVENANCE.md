# Source and MIT provenance

The declaration proposal pins dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The full retained sources, references, inventory observations and upstream MIT license are under [ReadyDelegateContractsV3427/Guidance](../../../validation/ReadyDelegateContractsV3427/Guidance). These retained inventory JSON files are source-review inputs; they do not replace the fresh three-actor full metadata and body proofs.

| Retained input | SHA-256 |
| --- | --- |
| `ComponentDispatcher.cs.txt` (contains the original ThreadMessage declaration) | `63c93e9d91ff843a4dc1636fc35c962dce1ce59cbf07a7d9ae7c4dab9d11a15a` |
| `InitializingNewItemEventHandler.cs.txt` | `8ef2601d57e8148d05aea09e661179ff3fdb966c0d06493922619b26d8d57260` |
| `WindowsBase.ref.cs.txt` | `5d4adeac2a8db69d3f0a498b558f3158b3c54799304d2a1890352a83a88c9f25` |
| `PresentationFramework.ref.cs.txt` | `0168bc28c5c8d658438f3f2bbacb6f7bf8624ff1dc307b8ad81dbb970bdc0995` |
| `ThreadMessageEventHandler.metadata.json` | `0463de78ef2ddf09a42eaaf050291908a4bbb32e9035eb36cfe8948cab3026b4` |
| `InitializingNewItemEventHandler.metadata.json` | `886a65a2221423ccfd6bbdc280b7702a15f15bb962a2efb74da7837b1f728c34` |
| `LICENSE.TXT` | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

The full upstream MIT notice is also retained locally as [DOTNET-WPF-LICENSE.txt](Guidance/DOTNET-WPF-LICENSE.txt). Repository source and fixture contributions use the [repository MIT license](Guidance/RPF-LICENSE.txt). Keep both notices with redistributed retained material. This packet copies no implementation from the upstream ComponentDispatcher class; that full retained source provides provenance for the delegate only.

The v3483 source proposal hashes are `0000b3781678d78c2c468e237fdc76a4539a8fa7a70b76b2423bcf7d319cef16` for `src/RPF.WindowsBase/Interop/ThreadMessageEventHandler.cs` and `d0f98b35afd89ed869027667d5f0a24a2a873d48af83a3886a84266c160e1c5f` for `src/RPF.PresentationFramework/Controls/InitializingNewItemEventHandler.cs`. Root must record actual accepted source hashes rather than assuming these preparation bytes were used.

The genuine REF preparation inputs are Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0/WindowsBase.dll`, SHA-256 `f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c`, and `PresentationFramework.dll`, SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`. Both full identities are version `10.0.0.0`, culture neutral, public key token `31bf3856ad364e35`. These are the review's pinned genuine REF bytes, not a record of compiler consumption or runtime owner bytes. Actual full keys, actor identities and replay pins are retained in the raw records described below; package and pre-process bootstrap provenance remain root responsibilities.

The real MSG generation chain is `schema/wpf-events.json` → `schema/browser-base-api.cs.template` → `tools/GenerateWpfEventApi.cs` → `Directory.Build.targets` → generated WindowsBase source. The real event-data source is `src/RPF.PresentationFramework/Controls/InitializingNewItemEventArgs.cs`. No replacement parent, DataGrid producer or message dispatcher is proposed. The actual four-target root build receipts are retained in this packet; generated-source and compiler binlogs remain external root artifacts.

## Actual root execution inputs

The successful actual WindowsBase declaration SHA-256 is `cc6b9843e99c3aa4b6b43d6299ad6f77f330931579a780a5a45d97e842124326`; the obsolete CA1045 suppression in the earlier preparation was removed. PresentationFramework remains `d0f98b35afd89ed869027667d5f0a24a2a873d48af83a3886a84266c160e1c5f`. The historical source hashes above describe preparation, not final bytes.

[Metadata input ledgers](metadata/input-pre.sha256), actor manifests and the successful [replay manifest](replay/root-inputs.json) retain actual SHA-256/MVID identities for candidate owners, genuine authorities, caller and host. Full public keys are present in raw extracts and runtime observations. [Fixture source](fixture/) retains the caller/host/preparer/negative tool project files, repository MIT license and upstream WPF notice; no DLLs are included. The manifests preserve original execution paths; copied raw text does not make those paths portable or reconstruct the binary artifacts. Product-build compiler/generator binlogs remain external root artifacts referenced by the receipt arguments; this text packet does not claim to contain them.

Candidate WindowsBase is SHA-256 `4f094fad976ad8bf4b2061be086cead5674b31e6aa9de28bb43bddc39ddde54c`, MVID `144d2382-7897-4ba9-91e4-f89f45098a07`; PresentationFramework is `01f56dfaba8fe4e218a0ed670fdae3e4a8b634ccc0282c2cabccb8d6976888f5`, MVID `194e4d72-4de2-47ed-9c79-262388d45097`. The retained caller SHA-256 is `8d10e94ff7fa9581c2709a068597fd6fc8d5a8292673271d0366dcf9bb399d77`, MVID `33389922-06fc-4729-96ca-35d785f36dd5`. These values identify the successful net10.0 metadata and candidate replay inputs, not all four TFM output sets.

The separate genuine-runtime data-only replay used WindowsBase SHA-256 `1569eafc8370e8f6ad29087beda0430ec04c08a339862341e20daedf9632a6ae`, MVID `4a9bd632-52d4-4987-ab0d-233b10ca1095`, and PresentationFramework SHA-256 `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`, MVID `eabbfb6a-5827-4079-836f-8bd5a531e293`. Its [manifest](official-replay/root-inputs.json) pins the same host and unchanged caller as the candidate run, and its raw report/observations retain full keys and physical identities. The owners are Microsoft.WindowsDesktop.App.Runtime 10.0.13 inputs; execution was Linux CLR 10.0.13 data-only, not Windows WPF execution. No DLLs were copied into this packet.
