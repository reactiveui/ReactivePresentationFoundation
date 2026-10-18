# Give-feedback source, test, authority, and evidence pins

These identities bind the accepted `GiveFeedbackEventArgs` and `GiveFeedbackEventHandler` cohort. Executed results and build actor identities are recorded in [ROOT-RESULTS.md](ROOT-RESULTS.md).

## Final repository inputs

| Repository path | Bytes | SHA-256 |
| --- | ---: | --- |
| `src/RPF.PresentationCore/GiveFeedbackEventArgs.cs` | 3,743 | `d77f7b17e86b5b75eab69636893a3a6f46f77c3cc7a776f3563ad6f00d7d6592` |
| `src/RPF.PresentationCore/GiveFeedbackEventHandler.cs` | 1,073 | `84103768f1bd979c793aa0e153628191c95a412511d1b5626be6fd603f0349a1` |
| `tests/RPF.Presentation.Tests/GiveFeedbackEventArgsTests.cs` | 20,073 | `f0eb4c00330d1e91b9ff96947f7160e94090eaf9b887bc970d09cbc6038beb07` |
| `validation/GiveFeedbackEventArgsParityV3826/GiveFeedbackEventArgsParityV3826.csproj` | 771 | `a0826159e1922ca16482e8d6e08bdac0e70f5a5a5ce51fab5237da2c5f5806bb` |
| `validation/GiveFeedbackEventArgsParityV3826/changed-lines.json` | 121 | `24286cbeb08ca91105b399fa4973a50988db8220a4e3381353ab54943ef3c7d9` |

The two constructor-scoped analyzer suppressions and the field/property/delegate suppressions are source-only `SuppressMessageAttribute` uses. Release compilation does not emit them into the accepted contract metadata. Focused declared-shape tests and exact genuine-actor profiles guard that result.

## WPF source and license

The implementation authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, corresponding to WPF 10.0.13.

| Retained authority | Bytes | SHA-256 |
| --- | ---: | --- |
| `GiveFeedbackEventArgs.wpf.cs` | 3,398 | `4af28fccfb86411d6d1abfa645624f02866da813bdd6335176364c6dfa75a179` |
| `GiveFeedbackEventHandler.wpf.cs` | 456 | `b6a244ad15adae1f62c3727ab81f6342102f70ce1974749fa4367bb6eb4bdb18` |
| dotnet/wpf `LICENSE.TXT` | 1,115 | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

The product sources retain both the RPF MIT header and .NET Foundation MIT attribution.

## Genuine metadata actors

| Actor | Bytes | SHA-256 | MVID |
| --- | ---: | --- | --- |
| `Microsoft.WindowsDesktop.App.Ref` 10.0.13 package | 7,717,232 | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` | package |
| REF `PresentationCore.dll` | 546,128 | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | `bdcaeba9-f472-4daf-93fa-96278e75bfdb` |
| `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 package | 39,195,063 | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` | package |
| Runtime `PresentationCore.dll` | 8,324,904 | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | `6cb5dedb-eea3-4832-9a08-c0225e9ff82f` |

Both assemblies report `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The runtime inspection loaded the complete `runtimes/win-x64/lib/net10.0` desktop closure extracted from the pinned package.

## Rejected lineage

The v3767 source hash `46e9be6374cb864f0fedb2a13c1b062cfff7c3d60e8278b88ea5f2240ad77cc9` remains rejected because it adds the noncanonical private `IsValidDragDropEffects` method. The corrected v3772 payload and test hashes were valid review inputs, but final analyzer repairs changed them; their final replacements are pinned above.

The ignored `coverage-scope.json` proposal is also superseded. The tracked `changed-lines.json` uses the repository gate's actual `path` and `ranges` schema, and the executed receipt binds its complete-file selection to the final source hash.

