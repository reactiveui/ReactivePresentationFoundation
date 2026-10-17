# Size change contracts

`System.Windows.SizeChangedInfo` is a public, unsealed class in `PresentationCore`. `System.Windows.SizeChangedEventArgs` is a public, unsealed class derived from `RoutedEventArgs` in `PresentationFramework`, which also owns `SizeChangedEventHandler`. These types describe rendered size changes and provide typed event dispatch.

## Previous size, current size, and flags

The public constructor `SizeChangedInfo(UIElement element, Size previousSize, bool widthChanged, bool heightChanged)` stores its arguments unchanged. `PreviousSize` is the supplied value snapshot. Each read of `NewSize` returns the stored element's current `RenderSize`; it can change after construction as the element's rendered size changes.

`WidthChanged` and `HeightChanged` retain the supplied flags. They are not computed by comparing the sizes, and the constructor does not normalize or validate the supplied previous size. The internal `Update` method accumulates flags using Boolean OR: true remains true, while a false update never clears a flag. It leaves the previous size and element unchanged. An internal mutable `Next` link starts as null.

All four public properties have getters only. The constructor accepts a null element without throwing; reading that instance's `NewSize` subsequently throws `NullReferenceException`. Its previous size and flags remain readable.

## Event argument construction

`SizeChangedEventArgs` has an internal constructor, `SizeChangedEventArgs(UIElement element, SizeChangedInfo info)`, and no public constructor. It checks `info` for null before checking `element`, throwing `ArgumentNullException` with the corresponding parameter name. If both are null, the exception names `info`.

Construction copies `info.PreviousSize`, `info.WidthChanged`, and `info.HeightChanged`. Subsequent internal updates to the info flags do not change the event argument flags. `NewSize` remains live: every read returns the current `RenderSize` of the element passed to the event argument constructor. That element can differ from the element stored by `info`; their `NewSize` values then follow their respective elements independently. A non-null info whose own element is null is accepted when the event argument element is non-null.

Construction leaves `RoutedEvent` and `Source` null and `Handled` false. It does not assign a size change event identifier or raise an event.

## Typed handler dispatch

The delegate signature is `void SizeChangedEventHandler(object sender, SizeChangedEventArgs e)`. Its reference parameters, like the constructors' reference parameters, retain the canonical oblivious nullable metadata.

The protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)` override casts the delegate to `SizeChangedEventHandler` and invokes it directly with `genericTarget` as the sender and the same event argument instance. A null sender is passed through. A null handler throws `NullReferenceException`; a different delegate type throws `InvalidCastException`, even if its signature is compatible.

Multicast handlers run in invocation-list order and share the same argument object, including changes to `Handled`. The override does not stop the invocation list when a handler sets `Handled`. Handler exceptions propagate directly and stop subsequent multicast handlers. The fixture also exercises this typed override through an explicitly registered direct routed event.

## Validation scope

Root verification on 2026-10-17 accepted the frozen v1538 actor for this bounded contract. Its third strict Release/net10.0 build completed with 0 warnings and 0 errors in 55.29 seconds. The six-module DLL/PDB review retained 1,091 source documents. The focused launcher passed all 6 tests; whole-file source coverage was 34/34 executable lines and 4/4 branches (100%). Full raw public/protected metadata matched genuine reference observations for SizeChangedInfo, SizeChangedEventArgs, and SizeChangedEventHandler, including nullable encodings; mutation checks rejected 221, 210, and 159 leaf mutations respectively.

The genuine WindowsDesktop 10.0.13 reference caller passed against the physical candidate closure on .NET 10.0.13. Its host was built later during v1560 work, but all six physical DLL/PDB pairs were restored to the frozen v1538 actor before the actual caller run. The caller launcher receipt is therefore under `recovery-v1560-results/SizeChangedContractsParityV1505-caller-launcher`; that directory name does not change the accepted size actor.

See the [fixture README](../validation/SizeChangedContractsParityV1505/README.md) and [retained evidence dossier](validation/size-tooltip-contracts-2026-10-17/README.md).
This contract scope does not establish automatic `SizeChanged` event registration or raising, layout size-change detection, deferred notification queues, precision thresholds, a complete UI layout engine, rendering, native platform behavior, or Windows WPF runtime parity.
