# Tooltip event contracts

Root verification on 2026-10-17 accepted the final v1560 actor for this bounded contract. Its fifth strict Release/net10.0 build completed with 0 warnings and 0 errors in 85.96 seconds. The final six-module DLL/PDB review retained 1,103 source documents. The focused launcher passed all 4 tests; whole-file coverage of ToolTipEventArgs.cs and ToolTipService.Events.cs was 26/26 executable lines and 10/10 branches (100%). Full raw public/protected metadata matched genuine reference observations for ToolTipEventArgs and ToolTipEventHandler, with 42 and 159 leaf mutations rejected; the six-member ToolTipService slice matched with 168 leaf mutations rejected. Raw equality includes nullable encodings and preserves the observed metadata without normalization.

The genuine WindowsDesktop 10.0.13 reference caller passed against the final physical candidate closure on .NET 10.0.13. Initial v1538 tooltip metadata failed for all six service members. The final actor corrected this through annotations-only alignment of the existing parent ToolTipService partial to canonical oblivious nullable metadata; the earlier failed comparisons remain retained evidence. This alignment does not accept the parent's existing dependency properties or the full service metadata.

`System.Windows.Controls.ToolTipEventArgs` is a public sealed `RoutedEventArgs` subclass in PresentationFramework. Its constructor is internal: `ToolTipEventArgs(bool opening)`. There is no public constructor. Opening arguments use the real `ToolTipService.ToolTipOpeningEvent` identity; closing arguments use `ToolTipService.ToolTipClosingEvent`. Construction leaves `Source` and `OriginalSource` null and `Handled` false. The constructor does not supply a sender or raise an event.

`ToolTipEventHandler` is the public delegate `void ToolTipEventHandler(object sender, ToolTipEventArgs e)`. Its parameters and the protected `InvokeEventHandler(Delegate genericHandler, object genericTarget)` override use oblivious nullable annotations. Dispatch explicitly casts to `ToolTipEventHandler`, passes the supplied sender and the same argument instance, preserves multicast order, and propagates handler exceptions. A null sender is forwarded. A null delegate fails with `NullReferenceException`; a different delegate type, including `RoutedEventHandler` or `EventHandler<ToolTipEventArgs>`, fails with `InvalidCastException`.

The accompanying `ToolTipService.Events.cs` partial introduces exactly these service members:

| Member | Contract |
| --- | --- |
| `ToolTipOpeningEvent` | Public static readonly `RoutedEvent`, named `ToolTipOpening` |
| `ToolTipClosingEvent` | Public static readonly `RoutedEvent`, named `ToolTipClosing` |
| `AddToolTipOpeningHandler` | Adds an opening handler to the supplied element |
| `RemoveToolTipOpeningHandler` | Removes an opening handler from the supplied element |
| `AddToolTipClosingHandler` | Adds a closing handler to the supplied element |
| `RemoveToolTipClosingHandler` | Removes a closing handler from the supplied element |

Both event IDs are registered with `ToolTipService` as owner, `ToolTipEventHandler` as handler type, and `RoutingStrategy.Direct`. Each accessor takes `(DependencyObject element, ToolTipEventHandler handler)`. Private helpers dispatch to `UIElement` or `ContentElement` handler storage. Adding then raising the matching event delivers the element as sender and retains the matching event ID; removal stops subsequent delivery, and removing an unregistered handler is permitted.

A null element throws `ArgumentNullException` with parameter name `d`, including when the handler is also null. On supported elements a null handler throws `ArgumentNullException`. An unsupported `DependencyObject` throws `ArgumentException`, including when its handler is null. The retained canonical helper also has a `UIElement3D` branch; this implementation does not provide that branch or establish UIElement3D support.

The [fixture README](../validation/ToolTipEventArgsParityV1511/README.md) records the source pins and verified bounded results. Canonical guidance retains the full upstream `ToolTipService.cs` containing the argument and delegate declarations, and the full upstream `UIElement.cs` containing attached-handler helpers. The implementation uses private equivalent helpers for its supported element types.

The acceptance boundary is the argument class, delegate, and six event members above. Existing ToolTipService dependency properties (13), hover behavior, popup lifecycle, automatic opening/closing integration, and the full service raw metadata are outside this boundary. They are outside acceptance; the parent partial received only the nullable-annotation alignment described above. No broader WPF parity or Windows-runtime replay is established.

See the [retained evidence dossier](validation/size-tooltip-contracts-2026-10-17/README.md) for receipts, raw observations, comparisons, coverage, and retained failures. Across the size and tooltip selected files, coverage totals 60/60 executable lines and 14/14 branches (100%); this is not repository-wide coverage.
