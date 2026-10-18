# KeyTip accessed carrier source, dependency, test, and provenance pins

These SHA-256 identities bind the KeyTip carrier cohort accepted on 18 October 2026. Preparation identities are retained where they explain review lineage; the current candidate, executed actors, package, and root evidence below are the accepted result.

## Current integrated candidate

| Repository path | Lines | Bytes | SHA-256 | Role |
| --- | ---: | ---: | --- | --- |
| `src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` | 41 | 2,047 | `2ae96122404dbd56b031a476f310a6e7d3a55a17a0fd2df455cb579e040f3f81` | Product source with genuine auto-property, typed dispatch, explicit `System.Windows` import, and source analyzer suppressions. |
| `src/RPF.Ribbon/RPF.Ribbon.csproj` | 14 | 684 | `a31de3190b1687f674248a8737e682a2327decab0cab243f68c407aff6229020` | Physical owner and required direct `RPF.PresentationCore` project dependency. |
| `src/RPF.Ribbon/README.md` | 13 | 1,671 | `888b1fabfd65ff23a81e7c257fd1af2290bed3a7dd4655e0629b25a9b2a36508` | Owner documentation and dependency boundary. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/Contracts.cs` | 289 | 19,042 | `1ea75c7c988c6c154f2507331dde0b2ebe301ee884b878ca1b0edb7fad2d05f4` | Four focused behavior and exact-shape tests, with source-level analyzer suppressions. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/RibbonKeyTipAccessedCarrierParityV3755.csproj` | 14 | 508 | `9bdbc5a565a08427e0cface133cf3228800efe07ecfa6ea875c137223425caa5` | Standalone focused project pinned to runtime framework 10.0.13. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/coverage-settings.xml` | 7 | 197 | `377f388e72a393bf4deaad3f362d00100c06822a1599f870e5073b998b71ffbf` | Coverage module selection. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/coverage-scope.json` | 5 | 97 | `7d8159da62872e3f8bae1cd3ad9b3c9a19c451bab811d33bf643842e8976c1be` | Complete-file product coverage scope. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/Guidance/README.md` | 3 | 467 | `7ed5abc5f65af894913b804367ee2460a89c7537f0f89a540b91f20a68820b28` | Authority description. |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/Guidance/INPUTS.sha256` | 27 | 5,586 | `4b19c80373a225c048e77e7bf28f05b04681ddd07ca2d035df1b587321fed377` | Retained authority manifest. |

## Required dependency closure

`RPF.Ribbon.csproj` contains:

```xml
<ProjectReference Include="../RPF.PresentationCore/RPF.PresentationCore.csproj" />
```

That direct dependency is required for `System.Windows.RoutedEventArgs`. `RPF.PresentationCore` directly references `RPF.WindowsBase`, the owner of `System.Windows.DependencyObject`, so the latter is supplied transitively to Ribbon.

| Repository input | SHA-256 | Role |
| --- | --- | --- |
| `src/RPF.PresentationCore/RPF.PresentationCore.csproj` | `26f1726c1288db5b3b7e11014ef0ffe6404bb9ac9e9ff497a19fd7dec62e0b8e` | Direct Ribbon dependency and `RoutedEventArgs` owner. |
| `src/RPF.WindowsBase/RPF.WindowsBase.csproj` | `1aa68b9194e2c1ec2bda787e884b36e1d227bf341161d3d4981bbb97d5ee807d` | Transitive dependency and `DependencyObject` owner. |
| `Directory.Build.props` | `1305d708bb28c2e7880ce87d4cad0600ca5eebe5accc05b84c69d223eaa95a55` | Default target/runtime/analyzer policy context. |
| `.editorconfig` | `1a1d549c8cacdc08561b00061379355b173f4e38cbf235be7714481e8454a046` | Analyzer policy context. |
| `LICENSE` | `2aa4882af31d8f61f7bf9eee176efdb74aba7b0095db75ac4112b605163a49d5` | RPF project license. |

The retained build and package receipts bind this graph to the accepted outputs. The package declares `RPF.PresentationCore` in every target-framework dependency group; `RPF.WindowsBase` remains transitive.

## Accepted root evidence

| Result | SHA-256 |
| --- | --- |
| 109-file evidence manifest, `Evidence/root-v3803/MANIFEST.sha256` | `7756eeb648b32059bbad53b14bf735007bc08de5680f58994f4838f34a203e93` |
| Four-target `RPF.Ribbon` package | `446dbb96e0f0f58ba965e0456c94ebae07adf338642dcc42bf6ac17a42510114` |
| Package-embedded `README.md` | `888b1fabfd65ff23a81e7c257fd1af2290bed3a7dd4655e0629b25a9b2a36508` |
| Genuine WPF 10.0.13 REF actor | `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448` |
| Genuine WPF 10.0.13 runtime actor | `985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611` |
| Candidate .NET 10 implementation actor | `97446bf8303da542ed582cebf79eee60b444dd85885ca6e7dea04b14d07da4f4` |
| Candidate .NET 10 reference output | `e35ce66e657d0dc615c50cdfd184c4fe09722fe3d296bbcfce9b6b3606463ace` |
| Accepted result record, `ROOT-RESULTS.md` | `2aa62b4761901dc710d087840ba048d021ff34b14bd72332aa477400c2994faa` |
| Consumer guide, `docs/key-tip-accessed-event-args.md` | `a1c3ea426a0f7b26ea81ae191b55bdcf6a56f9fa43ba7bd83ce7e8d7f85bd6e0` |
| Dossier overview, `README.md` | `6170341ec4715a101c8aa632b4a0fb7fd624623620e2e38710f30061977c5fc8` |

The evidence manifest excludes itself and was verified after assembly. The embedded package README is byte-identical to the owner README in the integrated cohort. `ROOT-RESULTS.md` records the strict four-framework builds, 4/4 focused tests, 5/5 covered executable lines, metadata comparisons, package inventory, actor identities, and claim limits.

## Corrected lineage and review provenance

| Input | SHA-256 | Meaning |
| --- | --- | --- |
| `/workspace/scratch/ribbon-keytip-carrier-review-v3755/REVIEW.md` | `8e480c655c323d45cfdeee3a8b2c9d45bb303eeabe4b9805e592ce0befc5a071` | Independent rejection of v3743 and acceptance of the corrected v3755 source/test design for root execution. |
| `/workspace/scratch/ribbon-keytip-carrier-review-v3755/OVERLAY-SHA256SUMS.txt` | `0f972ba88ad41e3d2582229c59e39b04940698332af5c81fdc36ae4437694b59` | Original corrected three-file overlay manifest. |
| `/workspace/scratch/ribbon-passive-audit-v3743/AUDIT.md` | `5459548c511bb20904354adbe32383d10b336559f998836259985b7c0f073155` | Original selection and scope audit; its explicit-storage proposal is superseded. |
| `/workspace/scratch/ribbon-passive-audit-v3743/PACKET.sha256` | `27cf8ca3494f9b30a70e21f3d267abfa946598db4006c7dfea96ed06d9c67d9c` | Original audit packet identity. |
| `/workspace/scratch/rpf-agent-rules-v2322.md` | `4802944be458f932b981f6a023c3e2c5e91eb213dbf5574d7d87509aec32d676` | Delegation, authority, coverage, and root-execution constraints. |

The original v3755 overlay product hash was `78d307801968df2ffdcf48f49dbef80e727b8edf8b7847cdf846dc8651218a0d`; its focused test hash was `ec9e7646e83614c11582b81746ec8f7d9af01f6acbe3f4aba036804d027b1416`. The current integrated files differ through repository-integration imports/suppressions. The v3755 project file remains byte-identical.

The original v3743 product hash `673f2d8ae6f27d2e237fc0b6d90f2df2e9c27d38d0bd488a3cca81d20d1c7ed6` and test hash `0d2ac37457389c2eaa599ef934351f3a54b60d62b5f729d1e10c0c88ca2a2a61` remain rejected cohort identities.

## Genuine WPF 10.0.13 and license authority

Source repository pin: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

| Authority input | Role | SHA-256 |
| --- | --- | --- |
| `/workspace/scratch/genuine-source-recovery-v3035/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.tar.gz` | Pinned dotnet/wpf source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Archive member `LICENSE.TXT` | Complete upstream MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| Archive member `src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipAccessedEventArgs.cs` | Genuine implementation source | `072d2ce72cb8bd9249971708d15663237a2a584448e183c9917ca7e105eda3fc` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 package | Genuine reference package | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Reference-package `LICENSE` | Reference-package MIT license | `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab` |
| Reference `System.Windows.Controls.Ribbon.dll` | Public/protected declaration authority | `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448` |
| Reference `System.Windows.Controls.Ribbon.xml` | Canonical XML contract support | `66c74f2de89c9a92b4534ab9fb4e600537b9fcd819a88b921f70d795e64ba20f` |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 package | Genuine runtime package provenance | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Runtime `System.Windows.Controls.Ribbon.dll` | Genuine runtime metadata/body actor | `985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611` |
| `src/RPF.Ribbon/DOTNET-WPF-LICENSE.txt` | Repository-retained upstream license | `c78c510c274bc401795dce7b5d770c40f3c4ae380b8d4b3f89043dea416b1edf` |

The source and package commits are separately pinned inputs and are not asserted to be the same revision. Preparation-time `/tmp` runtime locators from the earlier packet are not durable evidence paths; the accepted dossier retains the final authority bytes and binds comparisons to their exact identities.

## Documentation merge bases

These hashes identify the live documents inspected before this follow-up. They make later drift visible but do not authorize blind replacement of newer content.

| Live document | SHA-256 |
| --- | --- |
| `docs/key-tip-accessed-event-args.md` | `2fb545d9fb9041b94d91404709e3a2e478f6e507dbb2d0b6df2c53d372fc28f9` |
| `docs/validation/ribbon-key-tip-accessed-event-args-2026-10-18/README.md` | `e778105f6752649c7a523782bda78e76565603bd46e4e218eb8a67d208f9f40d` |
| `docs/validation/ribbon-key-tip-accessed-event-args-2026-10-18/PINS.md` | `53f54a7d908d01bee98beed247a3d7e5de3a1ca86a4970499bc7cd19c7f9374d` |
| `docs/validation/ribbon-key-tip-accessed-event-args-2026-10-18/ROOT-RESULTS-PENDING.md` | `5fc88b4c4cb37e077ce960f9a94ae5daac1544458e9fb20ac023f474cd3048be` |

These four hashes remain historical merge bases. The accepted documentation identities appear in the root-evidence table above.
