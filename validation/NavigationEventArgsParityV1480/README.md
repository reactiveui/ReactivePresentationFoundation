# NavigationEventArgs parity validation

This fixture covers the standalone `System.Windows.Navigation.NavigationEventArgs`, `NavigatedEventHandler`, `LoadCompletedEventHandler`, and `NavigationStoppedEventHandler` contracts in PresentationFramework. The public, unsealed args class derives from `EventArgs` and has one internal constructor with parameters `(Uri uri, object content, object extraData, System.Net.WebResponse response, object Navigator, bool isNavigationInitiator)`. Its six public properties are read-only. Construction preserves reference identity, null payloads, and the initiator flag without validation or URI/content exclusivity. Nullable annotations are oblivious. There is no `NavigationEventHandler` type.

Complete canonical dotnet/wpf v10.0.0 sources are retained with their license:

- [NavigationEventArgs.cs](Guidance/NavigationEventArgs.cs.txt)
- [NavigationService.cs](Guidance/NavigationService.cs.txt), containing the three delegate declarations
- [Source URLs and official-reference version](Guidance/Sources.txt)
- [MIT license](Guidance/LICENSE.TXT)

`GenuineCaller` requires `OfficialReferenceDirectory` pointing to genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0` assemblies. It compiles against the official reference assemblies. `CallerHost` is configured to run that caller against six physical candidate assemblies: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, and System.Xaml. `ClosureGuard` checks their presence and loaded locations and emits their SHA-256 hashes. The internal constructor is invoked through reflection because ordinary consumers cannot construct the arguments.

`Metadata` links the shared `FullMetadata` extractor/comparator from `GenericRoutedPropertyOwnershipParityV1340`. It supplies tooling for comparisons of each of the four named types against the genuine reference; the retained receipts record completed comparisons.

`FocusedTests` defines five argument/delegate cases: physical candidate closure, constructor/property/type shape, raw payload storage, null payload storage, and the three delegate contracts. Raw-storage checks cover relative and absolute URI identity, simultaneous URI and content, extra-data/response/navigator identity, and both initiator values. A fake `WebResponse` supplies the response payload without network I/O. Delegate checks invoke each handler and check sender/argument identity, the distinct delegate types, their assembly ownership and base type, and `sender,e` parameter names.

[changed-lines.json](changed-lines.json) selects all four production source files for coverage. The delegate declarations have no executable bodies. The fixture targets .NET 10.0.13 with roll-forward disabled.

This bounded contract does not provide a navigation engine, event delivery integration, network requests, content loading, browser integration, or Windows-runtime replay. See the [consumer guide](../../docs/navigation-event-args.md) for the payload and handler surface.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationEventArgs`: 256; `NavigatedEventHandler`: 159; `LoadCompletedEventHandler`: 159; `NavigationStoppedEventHandler`: 159. Selected whole-source executable coverage passed at 16/16 lines (100%); branches 4/4 (100%). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](../../docs/validation/navigation-dpi-contracts-2026-10-17/README.md).

The sixth focused test verifies the existing WebBrowser RaiseNavigated and RaiseLoadCompleted producer helpers, including payloads and absent subscribers. Their accepted helper behavior does not establish acceptance of the existing navigation engine or a complete navigation pipeline.
