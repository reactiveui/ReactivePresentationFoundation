# ResourceDictionaryInfo source, test, authority, and evidence pins

These identities bind the information-carrier cohort. Executed results and limitations are recorded in [ROOT-RESULTS.md](ROOT-RESULTS.md).

## Final Phase A repository inputs

| Repository path | Lines | Bytes | SHA-256 | Role |
| --- | ---: | ---: | --- | --- |
| `src/RPF.PresentationFramework/Diagnostics/ResourceDictionaryInfo.cs` | 57 | 3,746 | `df1622b9ffb22bae440a0a1582ceb351ff56deb2c1041ffd3012c9754adbd06f` | Final analyzer-clean product source. |
| `tests/RPF.Presentation.Tests/ResourceDictionaryInfoTests.cs` | 233 | 14,148 | `74e28b1eb30945d4682371522b7db3599c378008b62b7de557901cb2e70bd25d` | Final three-case focused test. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/README.md` | 9 | 1,508 | `95e15fd428ff4f14514ee3e24a074501671b53b191eff5f41ddb84fe9321c349` | Authority boundary. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/PROVENANCE.md` | 23 | 3,154 | `8fb471ad3f049be92320172ff344c19aa20864e3b03cb73954a40e9790bdf103` | Package, assembly, source, member, and license identities. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/SHA256SUMS.txt` | 6 | 519 | `e6372c518982223980113a1d328ce0ed54e99fcf5e5caad2b3745bd4c7aa1b25` | Guidance seal. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/LICENSE.TXT` | 23 | 1,116 | `cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310` | Complete retained upstream MIT license. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/PresentationFramework.ref-excerpt.txt` | 11 | 467 | `8cbcc1b3c2e11daacb7f84e6da9ab66c1491429d7037b166726bffbc936aeaa3` | Focused generated REF excerpt. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/ResourceDictionaryInfo.cs` | 48 | 1,835 | `d9379d7e9a07e2868334db8f04251da53dad22caf8de489beab6766c9ab37a1d` | Complete retained genuine WPF source. |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/expected-contract.json` | 43 | 2,421 | `ae10909ed6bc51b3d7543b66799c2354b6d397a49a3a3f20a494c1c8669395f3` | Expected contract derived from authority. |
| `validation/ResourceDictionaryInfoParityV3824/changed-lines.json` | 8 | 139 | `605e82153121db0665d3664bfe81a23c7f5dedc40f41a9508f990fc6d10eed3a` | Tracked complete-file coverage selector. |

Phase A contains ten added files. Only the product and test are compile inputs. The package README edit is a separate Phase A patch.

## Repair lineage

The v3824 source hash `4d0f6d0c5073a09829f293293b6d7ccef97b54135e5fd121a17dac23de20c152` was superseded after the constructor XML summary was changed for `SST1642`.

The v3824 test hash `1b3c18be08ce7ea459743f3a8cea261aa71d5c70142a3b0b3181024da1c6f825` was superseded after replacing the LINQ lookup, adding the exact debugger-attribute assertion, naming the accessor multiplier, and removing the terminal blank line for `PSH1100`, `PSH1000`, `SST1471`, and `SST1508`.

## Project and navigation identities

| Repository path or state | Lines | Bytes | SHA-256 | Use |
| --- | ---: | ---: | --- | --- |
| `src/RPF.PresentationFramework/RPF.PresentationFramework.csproj` | 28 | 1,280 | `7674fcd5c4ad3b6d25b1107c721f62a886cb0063305defc5edec3ef5d7727e4b` | Owner, package ID, dependencies, and default compile inclusion. |
| `src/RPF.PresentationFramework/README.md` after Phase A | 36 | 3,460 | `57e2a322e382767b370ccee839948f44b05e1fbbc28170e876c2cbe720d6d92e` | Package README input; 12 links, target once. |
| `README.md` before documentation patch | 301 | 54,282 | `34534fec3fc6e62e94c7b14195acca56486eba7c36acd7bcf2a009d82590bab8` | Exact repository-navigation guard. |
| `README.md` after documentation patch | 303 | 54,761 | `01628f48a3b0aa177792c571a3ecb3a8e6bb8438651eb83a3b1cf8bb116a2169` | Deterministic patch output. |
| `docs/consumer/README.md` before documentation patch | 178 | 39,890 | `8f32f3fa623db50b72f4013885fbe107b012b637985fb85e79d55029eb479684` | Exact consumer-navigation guard. |
| `docs/consumer/README.md` after documentation patch | 178 | 40,109 | `cf3a7f0b1eadf52558a1998a6e3731b4abd622f6d3ade7f042df173d9de00003` | Deterministic patch output. |
| `LICENSE` | 4,914 | 255,920 | `2aa4882af31d8f61f7bf9eee176efdb74aba7b0095db75ac4112b605163a49d5` | Repository package-license source. |

## WPF 10.0.13 authority

These authority identities are bound by the integrated guidance and retained owner assemblies. Root accepted them for this scoped carrier review; this table does not claim a reusable archive of every upstream package member.

| Authority input | Exact identity |
| --- | --- |
| Public contract package | `Microsoft.WindowsDesktop.App.Ref` 10.0.13; 7,717,232 bytes; SHA-256 `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480`; dotnet/dotnet commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. |
| Public owner | `ref/net10.0/PresentationFramework.dll`; 535,848 bytes; SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`; MVID `800492ad-d4f6-46d8-9b86-7fec4a69c9b4`. |
| Public XML | `PresentationFramework.xml`; 3,712,670 bytes; SHA-256 `7ede0d79a113e963c9e611b2b9a1167dc4681eace7ac05e55831cab0e2625246`. |
| Implementation package | `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13; 39,195,063 bytes; SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`; dotnet/dotnet commit `4099f83977f4d29604a9aeb971fb0a7bc1d5f699`. |
| Runtime owner | `runtimes/win-x64/lib/net10.0/PresentationFramework.dll`; 15,824,720 bytes; SHA-256 `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`; MVID `eabbfb6a-5827-4079-836f-8bd5a531e293`. |
| Package licenses | Both packages carry a 1,137-byte `LICENSE`; SHA-256 `a89886665765362eb77e0f8e26602c924520041d1711b2eedc136434fe4d01ab`. |
| Source archive | dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; 20,720,666 bytes; SHA-256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. |
| Retained source | `ResourceDictionaryInfo.cs`; 1,835 bytes; SHA-256 `d9379d7e9a07e2868334db8f04251da53dad22caf8de489beab6766c9ab37a1d`. |
| Retained WPF license | 1,116 bytes; SHA-256 `cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310`. |

Both genuine assemblies identify as `PresentationFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

## Evidence seal state

The retained directory [`Evidence/root-v3824`](Evidence/root-v3824/) contains 149 files listed by `MANIFEST.sha256`. The manifest has SHA-256 `728c2722b8f26516f3af08dec2783c1c244a43a6b72b8c996c3af61ad570e5f7` and passed independent `sha256sum -c` verification. The integration map requires tracked-row verification, including force-added ignored formats, and the final allowed-diff check immediately before publication.
