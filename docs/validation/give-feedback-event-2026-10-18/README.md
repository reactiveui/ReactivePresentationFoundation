# Give-feedback event validation — 18 October 2026

Status: **accepted for the bounded managed carrier and delegate contract**.

This record covers `System.Windows.GiveFeedbackEventArgs` and `System.Windows.GiveFeedbackEventHandler` in physical assembly `PresentationCore`. The [consumer guide](../../give-feedback-event.md) explains how the payload behaves. [ROOT-RESULTS.md](ROOT-RESULTS.md) records the executed gates, and [`Evidence/root-v3826`](Evidence/root-v3826/) retains their raw artifacts in an 85-file manifest with SHA-256 `7d1eac068108e3a11a204477fed47d90c608480428bfe60afb1e060dc2b1210a`.

## Accepted contract

| Area | Result |
| --- | --- |
| Ownership | Namespace `System.Windows`; assembly `PresentationCore`; repository project `RPF.PresentationCore` |
| Payload | Public sealed `GiveFeedbackEventArgs : RoutedEventArgs`, with one internal constructor and no public constructor |
| State | Private mutable `_effects` and `_useDefaultCursors` fields; getter-only `Effects`; read/write `UseDefaultCursors` |
| Effect validation | The genuine inline diagnostic mask permits bits `0x80000007`; undefined bits reach `Debug.Fail` when compiled in and are still stored unchanged |
| Dispatch | Protected override casts to `GiveFeedbackEventHandler` and invokes it with the original sender and payload |
| Delegate | Public sealed nullable-oblivious `GiveFeedbackEventHandler(object sender, GiveFeedbackEventArgs e)` with the canonical runtime-generated surface |

The earlier v3767 proposal is rejected because it added a private `IsValidDragDropEffects` member that genuine WPF declares on the absent `DragDrop` service. The accepted source keeps the exact mask expression inside the constructor and does not introduce that service or helper.

## Verification result

- Strict Release builds passed with zero warnings and errors for `net8.0`, `net9.0`, `net10.0`, and `net11.0`.
- The focused .NET 10.0.13 executable discovered exactly five tests: 5 passed, 0 failed, 0 skipped.
- Changed-code coverage passed at 16/16 executable lines (100%) and 0/0 branches (N/A) for the complete payload file. The declaration-only handler has no executable Cobertura row and is bound by source hash and its metadata test.
- Public/protected metadata profiles for both types are byte-identical across the candidate, genuine WPF 10.0.13 reference assembly, and genuine WPF 10.0.13 Windows runtime assembly.
- Six deliberate metadata mutations were rejected, covering each type and the `Effects` property against both genuine actors.
- The focused tests separately verify the internal constructor, two mutable private fields, explicit accessors, generated delegate members, nullable-oblivious signatures, and absence of the rejected helper.

Exact hashes, actor identities, MVIDs, raw logs, test results, coverage, metadata profiles, mutation controls, source authority, and package evidence are in [ROOT-RESULTS.md](ROOT-RESULTS.md), [PINS.md](PINS.md), and the evidence manifest.

## Behavior and failures

The constructor preserves all 16 allowed effect masks and either cursor Boolean. It also preserves representative undefined masks without throwing or normalization. Changing `UseDefaultCursors` does not change `Effects`.

Typed dispatch preserves sender and payload identity, permits a null sender, follows normal multicast order, and exposes handler mutations to later callbacks. An incompatible handler produces `InvalidCastException`; a null handler produces `NullReferenceException` when invoked; a handler exception propagates by identity.

## Boundary

Acceptance covers managed storage, mutation, direct typed dispatch, declared shape, multi-target compilation, package inclusion, and the recorded metadata actors. It does not establish a `DragDrop` service, drag loop, routed-event registration or production, cursor selection, pointer updates, device integration, rendering, native integration, Windows execution of RPF, or full WPF drag-and-drop behavior.

## Authority

Implementation and private shape come from dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Public metadata comes from `Microsoft.WindowsDesktop.App.Ref` 10.0.13. Runtime metadata comes from `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13. The retained upstream source and license accompany the evidence.

