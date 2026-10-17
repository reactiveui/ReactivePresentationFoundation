# SizeChanged contracts parity fixture

This fixture targets `System.Windows.SizeChangedInfo` in `PresentationCore` and `System.Windows.SizeChangedEventArgs` / `SizeChangedEventHandler` in `PresentationFramework`. It is configured for .NET 10.0.13 with runtime roll-forward disabled. Root verification accepted the bounded results below on 2026-10-17.

## Inputs and actors

- `Guidance` retains complete canonical dotnet/wpf v10.0.0 sources for the three types and their MIT license. `Guidance/SOURCES.md` records source URLs and SHA-256 hashes.
- `Metadata` invokes the shared `FullMetadata` observer from `GenericRoutedPropertyOwnershipParityV1340` for comparison of genuine reference and candidate contracts.
- `GenuineCaller` compiles `SizeChangedContractsReferenceCaller` against genuine WindowsDesktop 10.0.13 reference assemblies supplied through `OfficialReferenceDirectory`.
- `CallerHost` invokes that caller against the candidate closure. `ClosureGuard` requires physical copies of `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml` beside the executable, checks loaded assembly paths, and prints SHA-256 hashes.
- `FocusedTests` exposes the TUnit methods `PhysicalClosure`, `Metadata`, `Payloads`, `Copies`, `DelegateIdentity`, and `DelegateMulticast`. Contract checks are shared with the genuine-reference caller. The accepted launcher passed all six methods.
- `changed-lines.json` selects the three complete production source files for coverage review.

## Contract checks

Metadata checks inspect physical assembly ownership, unsealed classes, the routed base class, the internal event argument constructor and its parameter names, the protected virtual dispatch override, getter-only properties with explicit accessor metadata, oblivious nullable encodings, and the internal mutable `Next` field.

Payload checks combine default, ordinary, empty, and NaN/infinite previous sizes with all width/height flag combinations. They require unchanged previous-size snapshots, supplied flags, current `RenderSize` reads, initial routed state, and retained element identity. Internal flag updates use Boolean OR and leave previously constructed event argument flags unchanged. A null element is accepted by `SizeChangedInfo`; its `NewSize` getter must throw `NullReferenceException`. Event argument construction rejects null `info` before null `element`, with exact parameter names.

Copy checks construct info and event arguments with different elements, arrange those elements, and require each `NewSize` to follow its respective element while `PreviousSize` stays fixed. They also inspect the initially null, mutable internal link. These arrange calls support getter observations; they do not establish a layout notification engine.

Dispatch checks require sender and argument identity, null sender propagation, `NullReferenceException` for a null handler, and `InvalidCastException` for other delegate types. Multicast checks cover invocation order, shared `Handled` state, and direct propagation of the original handler exception. A synthetic direct routed event exercises typed dispatch through `AddHandler`, `RaiseEvent`, and `RemoveHandler`; it is not an automatic framework `SizeChanged` event.

## Interpretation and limits

Root verification on 2026-10-17 accepted the frozen v1538 actor for this bounded contract. Its third strict Release/net10.0 build completed with 0 warnings and 0 errors in 55.29 seconds. The six-module DLL/PDB review retained 1,091 source documents. The focused launcher passed all 6 tests; whole-file source coverage was 34/34 executable lines and 4/4 branches (100%). Full raw public/protected metadata matched genuine reference observations for SizeChangedInfo, SizeChangedEventArgs, and SizeChangedEventHandler, including nullable encodings; mutation checks rejected 221, 210, and 159 leaf mutations respectively.

The genuine WindowsDesktop 10.0.13 reference caller passed against the physical candidate closure on .NET 10.0.13. Its host was built later during v1560 work, but all six physical DLL/PDB pairs were restored to the frozen v1538 actor before the actual caller run. The caller launcher receipt is therefore under `recovery-v1560-results/SizeChangedContractsParityV1505-caller-launcher`; that directory name does not change the accepted size actor.

Evidence: `recovery-v1538-results/framework-third.log`, `size-focused-launcher/{receipt.json,stdout.log}`, `size-whole-source-coverage-second.json`, the three `SizeChanged*-comparison.json` files, and the later caller launcher receipt and output. See the [retained dossier](../../docs/validation/size-tooltip-contracts-2026-10-17/README.md), its `SHA256SUMS`, and `evidence.tar.gz`.

The fixture covers payload storage, live rendered-size getters, constructor behavior, and typed handler dispatch. It does not establish automatic size-change event integration, deferred notification queues, size-change detection or precision thresholds, a complete UI layout engine, rendering, native platform behavior, or Windows WPF runtime parity. See the [public contract guide](../../docs/size-changed-contracts.md) for the documented behavior.
