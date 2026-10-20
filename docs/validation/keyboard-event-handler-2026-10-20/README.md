# KeyboardEventHandler validation — 20 October 2026

Status: **bounded accepted** for the passive `System.Windows.Input.KeyboardEventHandler` delegate on original technical commit `501d88f679cf7f7083fbc7560fa3ef2695030f90`, with its analyzer-only focused-test repair recorded at `c297627f93a07296be8112a14cd88c63779b8a9a`. The repair's exact parent is documentation base `58495d1cc1e4a456d663a45085804d05500fbe46`. The [consumer guide](../../keyboard-event-handler.md) describes the usable contract and behavior boundary. The companion [`manifest.json`](manifest.json) is the machine-readable acceptance ledger.

## Original technical acceptance

The original technical commit has tree `bed39afacee452616bbac2c8f674fa20a7843906` and parent `cbe93d96bed098222404bb69543689d095841490`. It changes exactly 15 paths: one existing product source plus a focused test and 13 validation-harness or evidence paths. The following 15 hashes remain pinned to that original commit as historical acceptance evidence; the later analyzer-only repair does not rewrite them.

| Technical path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/KeyboardEventArgs.cs` | `4527c69ead83c7f2e2ac51ffc997f9146b526d6efd87046d558c5aaa934a0c83` |
| `tests/RPF.Presentation.Tests/KeyboardEventHandlerTests.cs` | `f1bf03e8ce1fd298af66be3f81ce680644f129c4bc363fff871f5be1c282f34e` |
| `validation/KeyboardEventHandlerParityV4008/Directory.Build.props` | `9d705127e40ee4ad6eb03065262e7b4b0587b2574d8523e0f59c2dfde90ea3ae` |
| `validation/KeyboardEventHandlerParityV4008/Directory.Build.targets` | `a413488e9a97ae53cd20914f73a29cb3a43304ba8911450d0d36d5856f8944d9` |
| `validation/KeyboardEventHandlerParityV4008/FocusedTests/FocusedTests.csproj` | `5232bda4f7b7a78b14bea3b11a937d8a4491145ab98efa95cb15a032d3e44063` |
| `validation/KeyboardEventHandlerParityV4008/GenuineCaller/Caller/Caller.cs` | `2590b34c207f8d2f7a0d51c617a7ca545b2c06a111bef2b354811dd087f0f065` |
| `validation/KeyboardEventHandlerParityV4008/GenuineCaller/Caller/Caller.csproj` | `fec73183c3770fe400fffa58f91eb93e8fbbe716416477b53c75792363fbed26` |
| `validation/KeyboardEventHandlerParityV4008/GenuineCaller/Host/Host.csproj` | `b0ca9b108896167c1c656a7fff4e5271bc6fb601e90e28607456cac53e063de9` |
| `validation/KeyboardEventHandlerParityV4008/GenuineCaller/Host/Program.cs` | `2b2d1b358e64f4ed057e4a2acdf0b637b08a28cdd7166486c267f2d2396d906c` |
| `validation/KeyboardEventHandlerParityV4008/PackageCaller/PackageCaller.csproj` | `095b5611320d30e9c64621c94efe7e37f30ee251ae0e8c2b86668fba40b03f79` |
| `validation/KeyboardEventHandlerParityV4008/PackageCaller/Program.cs` | `e35f096f426d8e4785b0049ef1daac4bafe6514d3151bbb4d04d22cb89ad8030` |
| `validation/KeyboardEventHandlerParityV4008/README.md` | `4a8e0dde0236ee394eba352f45f96708ad7f0fc1f1f120147fbb197dc893a9c7` |
| `validation/KeyboardEventHandlerParityV4008/SourceCaller/Program.cs` | `0b7ca1951ca2f13e31d40f6575d51b26e484f2e024ebf99e26efb418d13f37be` |
| `validation/KeyboardEventHandlerParityV4008/SourceCaller/SourceCaller.csproj` | `38550afc45929959260d649ef840d0c67905aea6ba11ec7e9afd2fb66847abe5` |
| `validation/KeyboardEventHandlerParityV4008/verification.json` | `52edaf5df4871bbb623b0ef9dc816c2b333a51928398e4ec6605fa68dcbac67e` |

## Analyzer-only technical repair

Technical repair commit `c297627f93a07296be8112a14cd88c63779b8a9a` has tree `af403718d9926ff4f51fcebab89aac6c2302ecb6` and parent `58495d1cc1e4a456d663a45085804d05500fbe46`, the exact documentation base. It changes only the focused [test source](../../../tests/RPF.Presentation.Tests/KeyboardEventHandlerTests.cs): analyzer-facing documentation was added to its assertion helpers, and the parameter-attribute check was expressed with `Array.TrueForAll`. It changes no product, project, validation-harness, package, or retained parity-evidence path. The preimage remained byte-identical from the original technical commit through the repair parent.

| Repaired technical path | Original and repair-parent SHA-256 | Repair SHA-256 |
| --- | --- | --- |
| `tests/RPF.Presentation.Tests/KeyboardEventHandlerTests.cs` | `f1bf03e8ce1fd298af66be3f81ce680644f129c4bc363fff871f5be1c282f34e` | `b91574373dfbaa41a78eb71cdfce1d2627c3aeb62b5cc2b209a40486f35542e9` |

| Repair validation gate | Repaired result |
| --- | --- |
| Strict default-analyzer build | `net10.0`: 0 warnings, 0 errors; elapsed `3:45.77` |
| Focused tests | `net10.0`: 2/2 passed, 0 failed, 0 skipped |

The original acceptance results below remain historical evidence for commit `501d88f679cf7f7083fbc7560fa3ef2695030f90`. The two repair gates above bind only the analyzer-only test postimage at `c297627f93a07296be8112a14cd88c63779b8a9a`; they do not claim a package rebuild or a rerun of the other original gates.

## Evidence lineage and exact-base audit

The overlay was originally prepared at `3d5513effaee6b00b5f4f3b89c4dc99882dbcef0`. Main then gained the isolated InkCanvas selection-editing slice and focus-cancellation changes to three `PresentationCore` production files. Every affected owner, focused, source-caller, genuine-caller, candidate-metadata, and package gate was rebuilt from exact evidence base `a46dd5c9b9ec95b5a06de2e6790e267c7af1bdc9`.

The interval from `a46dd5c9b9ec95b5a06de2e6790e267c7af1bdc9` through `acb1183633c2e81e3f34043928c7752241302ca7` changes only the InkCanvas focused test and its integrity ledger. The interval from `acb1183633c2e81e3f34043928c7752241302ca7` through exact integration base `cbe93d96bed098222404bb69543689d095841490` changes nine WPF parity-matrix, UserControl parity, and Ink analyzer-dossier paths. Across those 11 post-rebuild paths, the audit found zero overlap with the KeyboardEventHandler overlay; `PresentationCore` compile, project, and generator inputs; focused or genuine-caller inputs; and seven-package inputs. The `a46` evidence is therefore retained at exact `cbe` base. The guarded candidate preimage SHA-256 is `084cbd7bbdd5f4bef7081dfaccdae4bb61d2d9210cd39fc829c214a613f23add` at both bases.

## WPF 10.0.13 authority, ownership, and metadata

The retained [WPF reference declaration](../../../validation/GestureRecognitionResultParityV3953/Authority/Source/PresentationCore.ref.cs#L3724) has SHA-256 `5ec4de4a6575a96263c3aa05ccac444e7fde76337be6e3099bf4ff231b412f6a`. The genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` has SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`; the genuine Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 assembly has SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31`.

The canonical nullable-oblivious declaration is `public delegate void KeyboardEventHandler(object sender, KeyboardEventArgs e)`. The generated public sealed `MulticastDelegate` surface contains the runtime-implemented `(object object, nint method)` constructor, `void Invoke(object sender, KeyboardEventArgs e)`, `IAsyncResult BeginInvoke(object sender, KeyboardEventArgs e, AsyncCallback callback, object object)`, and `void EndInvoke(IAsyncResult result)`. None has a managed body. The delegate and its existing `KeyboardEventArgs` dependency are physically owned by `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

The retained official reference-versus-runtime comparison has raw and semantic equality. The reference-versus-candidate comparison was rebuilt from the exact `a46` owner, then retained after the zero-input-overlap audit; it also has raw and semantic equality. Each comparison rejects all 159 independent canonical scalar-leaf mutations. The rebuilt `net10.0` candidate assembly used by metadata comparison has SHA-256 `8c834ae7e1039edd7e51659b096bf659b4ce7ac29031e744451236f7d337d9c8`.

## Behavior, builds, callers, and coverage

Direct typed invocation preserves sender and payload identity. Multicast handlers execute in registration order; removal leaves the remaining handler, and null arguments pass through without delegate-side validation. These are ordinary CLR delegate effects. The declaration itself does not create or raise an event or observe keyboard state.

| Gate | Result |
| --- | --- |
| Strict `PresentationCore` owner builds | `Release`, no incremental build, warnings as errors, `AnalysisMode=All`; 0 warnings and 0 errors on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Source callers | Passed on .NET 8.0.31, 9.0.20, 10.0.13, and 11.0.0-rc.2.26504.105 against the corresponding exact owner assets |
| Focused tests | 2/2 passed, 0 failed, 0 skipped on .NET 10.0.13 |
| Genuine WPF caller | Compiled only against Microsoft.WindowsDesktop.App.Ref 10.0.13, then passed against the exact candidate closure; caller SHA-256 remained `c97c57a382fcc99fc549f5cf619bd3fea8e7c0d1e18b054a4d3834035efee615` before and after execution |
| Strict package-caller build | 0 warnings and 0 errors on all four target frameworks with warnings as errors and `AnalysisMode=All` |
| Package callers | Passed on .NET 8.0.31, 9.0.20, 10.0.13, and 11.0.0-rc.2.26504.105 |

Fresh coverage at the rebuilt evidence base has report SHA-256 `fde222c0777b095ed513162077bee0e3c64512476cdc3d16fa87ee8436727be4`. It hits all 3 existing executable lines in `KeyboardEventArgs.cs`. The new `KeyboardEventHandler` declaration and runtime-supplied methods contribute zero executable lines, zero branches, and no class or delegate sequence point. New-code line and branch coverage are N/A on the zero-body denominator; no 100% branch-rate claim is made. A broad test project was not run for this declaration-only slice.

## Exact package delivery and protected inputs

The exact-current feed uses version `10.0.13-passive4035`, and every package records repository commit `cbe93d96bed098222404bb69543689d095841490`. It contains this exact seven-package closure:

| Package | SHA-256 |
| --- | --- |
| `RPF.Core` | `3331121e3846fd3ab905504ada0dbc33589b4238e13818faa8fc525e50e9b4be` |
| `RPF.Input.Manipulations` | `87925ab26a2e64fafefc5a67ce0d7c706b2f2995385d7aff22610b770d39a1e8` |
| `RPF.PresentationCore` | `4619533cfd028182a6deaa3ab5eb851d8b15222edf77d931ab1be9ce37493c5c` |
| `RPF.PresentationFramework` | `e8d1707ba61d663768b9a7d137284ab5e75b10b6ba42aa846831978dadf7be6e` |
| `RPF.System.Xaml` | `5ec47601a814fb36bf2780d3c2018eb9accbe81075847400d59eb0231d376c7b` |
| `RPF.UIAutomationTypes` | `f0d6946f83485db22fee0251aa28de2c59af495c4d496d393fc79a73d815b754` |
| `RPF.WindowsBase.Canonical` | `c90a4858ef02d477fa31592b658d9cb2381281b8946a819e0aec34d444e39a19` |

The `RPF.PresentationCore` package resolves its exact six-package RPF dependency closure. A forced no-cache restore used a fresh isolated package directory and source mapping that admitted RPF packages only from this feed. Each packaged `PresentationCore.dll` is byte-identical to its audited owner build:

| TFM | `PresentationCore.dll` SHA-256 |
| --- | --- |
| `net8.0` | `584c732b7ea0202a350db43517b5b0288b99dc2da3bb07e3b7775bac3e2e361b` |
| `net9.0` | `ad9fcd4f4bed4b7ce003370aeef206f17413b50708c9960e945f157bfd4145bf` |
| `net10.0` | `8c834ae7e1039edd7e51659b096bf659b4ce7ac29031e744451236f7d337d9c8` |
| `net11.0` | `0f232b586a2700f3cbf0d8c3d49f383e637beda704a6d5a0c72ce91559b99be1` |

The package audit protects `src/RPF.PresentationCore/README.md` at SHA-256 `ca62c9e5ee260132b02d8e6b9d59a4ce88f7f1203947a84a8a3ddeb8a8080a7f` and `src/RPF.PresentationFramework/README.md` at SHA-256 `14da247e762727055320db938efcf839026f73ac1831bdfa0d4cf92fb23df557` as the historical exact packing inputs for the package evidence at `cbe93d96bed098222404bb69543689d095841490`. `PresentationCore` assets were built at `a46dd5c9`; `PresentationFramework` build evidence is based at `acb11836`; the zero-overlap audit retains both for the final `cbe` package composition.

Documentation commit `58495d1cc1e4a456d663a45085804d05500fbe46` later changed the source copy of the packed `src/RPF.PresentationCore/README.md`; its SHA-256 at the repair commit is `2e1468f908d15866739ec8de7d96ae774f791c3e0b5ea14ad26cc29855c797b3`. No package rebuild followed that documentation-byte drift. The current README hash is therefore recorded as repository state, not substituted for the historical `ca62c9e5...` protected input or claimed as evidence for package `10.0.13-passive4035`.

## Rejected stale evidence

Earlier package evidence is explicitly excluded:

| Rejected location | Reason |
| --- | --- |
| `/home/agent/.nuget/packages/rpf.presentationcore/10.0.13-passive4008` | Its assembly informational version identifies stale commit `f1747b8920778af889d4b7f69c29e630dac81f7d`. |
| `/tmp/passive4008-feed-3d` | Package metadata identifies `3d5513ef`, while embedded assemblies identify `04194e6a`. |
| `ccfcefd0` package closure | It predates a packed `PresentationFramework` README input. |
| `acd26c1f` package closure | It predates the `a46dd5c9` `PresentationCore` production changes and was rebuilt. |

## Documentation and acceptance boundary

This seven-path documentation overlay adds the consumer guide, this dossier, and the machine-readable manifest, plus additive entries in the repository README, consumer navigation, compatibility worklist, and `RPF.PresentationCore` README. It does not alter the technical validation fixture or broad dated machine-readable parity baselines.

The accepted result establishes the passive delegate identity, canonical nullable-oblivious signature, physical owner, generated runtime method surface, direct and multicast CLR behavior, exact public/protected metadata, four-target source and package consumption, and exact package closure. It does not establish a keyboard event, event owner or producer, routed-event registration or dispatch, `KeyboardEventArgs` production, keyboard-device state observation, focus acquisition, key translation, text input, native integration, or Windows execution evidence.
