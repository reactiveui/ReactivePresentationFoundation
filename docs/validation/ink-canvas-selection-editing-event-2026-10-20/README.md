# InkCanvasSelectionEditing event validation — 20 October 2026

Status: **bounded accepted** for the passive `System.Windows.Controls.InkCanvasSelectionEditingEventArgs` carrier and `InkCanvasSelectionEditingEventHandler` delegate on original technical commit `ccfcefd0aa05a5c11e9390a1a1a926d141526c03`, with its analyzer-only test repair recorded at `acb1183633c2e81e3f34043928c7752241302ca7`. The repair was validated from exact base `a46dd5c9b9ec95b5a06de2e6790e267c7af1bdc9`. The [consumer guide](../../ink-canvas-selection-editing-event.md) describes the usable behavior and boundary. The companion [`manifest.json`](manifest.json) is the machine-readable acceptance ledger.

## Original technical acceptance

The original technical commit has tree `eab5006881caab3cf25f15e94283fe7ff9e3911d` and parent `3d5513effaee6b00b5f4f3b89c4dc99882dbcef0`. It adds one product source, one focused-test source, and 28 validation paths. At that commit, the committed [technical checksum ledger](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/SHA256SUMS) seals its other 29 added paths; the historical ledger's own SHA-256 is `3dfe667b709943792e7d9495bcc719c98ec58a82c6fb9c57ffafdeb917df417d`. The original hashes remain recorded here and in the manifest as historical acceptance evidence.

| Technical path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationFramework/Controls/InkCanvasSelectionEditingEventArgs.cs` | `34a4afee95015a8a0ca2ff91a817b43236958f2a42f2dd503b408248dedbe391` |
| `tests/RPF.Presentation.Tests/InkCanvasSelectionEditingEventArgsTests.cs` | `851aa8f311ff4c6277b7f1899ba103bff89d0d3c22b341f6056b2fb6deb837b9` |
| `validation/InkCanvasSelectionEditingEventArgsParityV4007/README.md` | `7d89c8ce4901eee67a94315f2f54e63046837d5504ec14d4a0b95d244c119db1` |
| `validation/InkCanvasSelectionEditingEventArgsParityV4007/records/verification.json` | `3573dd3f5d5eb29eecd654567cacbc6ec9afd5fdbb9d4749d113a7b894197898` |

## Analyzer-only technical repair

Technical repair commit `acb1183633c2e81e3f34043928c7752241302ca7` has tree `b3c33f948db00f7afc7e61b62c2aa2960440751e` and parent `a46dd5c9b9ec95b5a06de2e6790e267c7af1bdc9`, the exact validated base. It changes only the focused [test source](../../../tests/RPF.Presentation.Tests/InkCanvasSelectionEditingEventArgsTests.cs) to satisfy analyzers and the [technical checksum ledger](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/SHA256SUMS) to bind that repaired test. It changes no product source or retained parity evidence.

| Repaired technical path | SHA-256 |
| --- | --- |
| `tests/RPF.Presentation.Tests/InkCanvasSelectionEditingEventArgsTests.cs` | `513627600fa8378a14714d46c22d5f897e1ae3d3b17f49c0d59dea91c9355b88` |
| `validation/InkCanvasSelectionEditingEventArgsParityV4007/records/SHA256SUMS` | `114ed8adddb45bbf732a44baa6449abc7f93c0309b4282a1b05bc5a9641a6811` |

| Repair validation gate | Repaired result |
| --- | --- |
| Strict integrated build | `net8.0`: 0 warnings, 0 errors; elapsed `28:55.65` |
| Focused build | `net10.0`: 0 warnings, 0 errors; elapsed `10:22.11` |
| Canonical focused tests | `net10.0`: 6/6 passed, 0 failed, 0 skipped |
| V4007 checksum ledger | 29/29 entries verified against repair commit `acb1183633c2e81e3f34043928c7752241302ca7` |
| Changed-production coverage | Retained from the original acceptance: 7/7 executable lines and 0 branch points; the repair changes no production byte |

## WPF 10.0.13 authority and exactness

The [authority record](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/authority.json) pins dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, selected `Events.cs` SHA-256 `6fb92c20d856443c2b7addb61fb53bd3ea9fb31756bed01519cabf0573534da2`, official reference `PresentationFramework.dll` SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`, and official win-x64 runtime `PresentationFramework.dll` SHA-256 `2446f9a75f17bef03b966329170c7ff1971af716b54f2511230c9cbda424273a`.

The carrier is a public, concrete, unsealed `CancelEventArgs` subclass with one internal `(Rect oldRectangle, Rect newRectangle)` constructor, two private mutable `Rect` fields, getter-only `OldRectangle`, and get/set `NewRectangle`. Constructor IL calls the base constructor and stores old then new; the three accessors operate directly on their corresponding fields. The public delegate is nullable-oblivious `void (object sender, InkCanvasSelectionEditingEventArgs e)` with the canonical runtime-generated constructor, `Invoke`, `BeginInvoke`, and `EndInvoke` members.

The committed public comparisons report raw equality, including nullable encodings, for all 144 carrier leaves and 159 delegate leaves against both official reference and runtime assemblies. The [candidate IL](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/candidate-il.txt) and [official runtime IL](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/official-runtime-il.txt) are equal after their identifying first line; constructor field order and all accessor storage operations are exact.

## Original behavior, builds, coverage, and callers

Construction snapshots both value-type rectangles. `OldRectangle` remains fixed, while `NewRectangle` and inherited `Cancel` round-trip independently. Getter results are value copies. Typed direct invocation preserves sender and payload identity, supports multicast ordering and removal, and passes null values through under the nullable-oblivious runtime contract.

The following table records the original technical acceptance at `ccfcefd0aa05a5c11e9390a1a1a926d141526c03`. The later analyzer-only repair gates are recorded separately above.

| Gate | Original acceptance result |
| --- | --- |
| Strict source build | Zero warnings and errors on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Source callers | Four passes, one on each supported target |
| Focused tests | 6/6 passed, 0 failed, 0 skipped on `net10.0` |
| Changed-production coverage | 7/7 executable lines; 0 branch points; 98% gate passed |
| Genuine reference caller | Compiled cleanly against Microsoft.WindowsDesktop.App.Ref 10.0.13 and passed against the candidate closure |
| Strict package caller build | Zero warnings and errors on all four targets |
| Package callers | Four passes, one on each supported target |

The [verification record](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/verification.json), [coverage receipt](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/line-coverage-receipt.json), and [package receipt](../../../validation/InkCanvasSelectionEditingEventArgsParityV4007/records/package-receipt.json) are the authority for these counts. Package version `10.0.13-passive4007` uses an exact seven-package dependency closure; the receipt binds every package by SHA-256.

## Documentation and acceptance boundary

This seven-path documentation overlay adds the consumer guide, this dossier, and the machine-readable manifest, plus additive entries in the repository README, consumer navigation, compatibility worklist, and `RPF.PresentationFramework` README. Dated machine-generated API baselines and JSON worklists remain frozen historical snapshots.

The accepted result establishes the passive carrier and delegate, exact selected public/reference/runtime metadata, exact runtime storage IL, four-target source and package consumption, and bounded managed behavior. It does not establish `InkCanvas`, a selection engine, selection mutation, moving or resizing behavior, an event owner or producer, routed-event registration or dispatch, stylus or mouse input, rendering, platform integration, or native Windows execution.
