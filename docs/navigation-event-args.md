# Navigation event arguments

`System.Windows.Navigation.NavigationEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its only constructor is internal: `NavigationEventArgs(Uri uri, object content, object extraData, System.Net.WebResponse response, object Navigator, bool isNavigationInitiator)`. The capitalized `Navigator` parameter name is part of that constructor's metadata. Applications cannot construct these arguments through a public constructor.

Six public properties expose the constructor payloads through getters with no setters:

| Property | Type | Payload |
| --- | --- | --- |
| `Uri` | `System.Uri` | URI supplied to the constructor |
| `Content` | `object` | Content object supplied to the constructor |
| `ExtraData` | `object` | Extra navigation data |
| `WebResponse` | `System.Net.WebResponse` | Supplied response object |
| `Navigator` | `object` | Supplied navigator object |
| `IsNavigationInitiator` | `bool` | Supplied initiator flag |

Construction retains all five reference payloads unchanged, including null, and preserves either boolean value. Relative and absolute URIs are stored as supplied. URI and content can both be present; the constructor imposes no exclusivity rule, validation, or normalization. The properties are read-only, but referenced objects are not made immutable. Storing a `WebResponse` does not issue a request or read the response. Nullable annotations are oblivious, matching the canonical contract.

Three distinct public delegates use these arguments: `NavigatedEventHandler`, `LoadCompletedEventHandler`, and `NavigationStoppedEventHandler`. Each has signature `void (object sender, NavigationEventArgs e)` in the same namespace and assembly. There is no `NavigationEventHandler` type.

```csharp
using System.Windows.Navigation;

NavigatedEventHandler navigated = (sender, e) =>
{
    var content = e.Content;
    var navigator = e.Navigator;
    bool initiatedHere = e.IsNavigationInitiator;
};

LoadCompletedEventHandler completed = (sender, e) => { };
NavigationStoppedEventHandler stopped = (sender, e) => { };
```

This scope covers the event-data primitive and three delegate contracts. It does not establish navigation event delivery, a navigation engine, network requests, content loading, browser integration, or Windows-runtime replay.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationEventArgs`: 256; `NavigatedEventHandler`: 159; `LoadCompletedEventHandler`: 159; `NavigationStoppedEventHandler`: 159. Selected whole-source executable coverage passed at 16/16 lines (100%); branches 4/4 (100%). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).

The sixth focused test verifies the existing WebBrowser RaiseNavigated and RaiseLoadCompleted producer helpers, including payloads and absent subscribers. Their accepted helper behavior does not establish acceptance of the existing navigation engine or a complete navigation pipeline.
