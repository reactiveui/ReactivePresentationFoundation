# Navigation-progress event arguments

`System.Windows.Navigation.NavigationProgressEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its only constructor is internal: `NavigationProgressEventArgs(Uri uri, long bytesRead, long maxBytes, object Navigator)`. The capitalized parameter name `Navigator` follows the canonical WPF contract. Application code receives these arguments through a handler; there is no public or parameterless constructor.

`Uri`, `BytesRead`, `MaxBytes`, and `Navigator` have public, nonvirtual getters and no setters. The constructor stores all four arguments unchanged. `Uri` preserves the original reference, including null, relative URIs, and absolute URIs. `Navigator` likewise preserves the original object reference or null. The byte counts are independent signed 64-bit values: negative values, zero, values beyond the signed 32-bit range, and `long.MinValue`/`long.MaxValue` are retained without validation, clamping, normalization, or arithmetic. No relationship between `BytesRead` and `MaxBytes` is enforced. Separate argument instances retain ordinary reference equality.

```csharp
using System.Windows.Navigation;

NavigationProgressEventHandler handler = (sender, args) =>
{
    Uri uri = args.Uri;
    long bytesRead = args.BytesRead;
    long maximumBytes = args.MaxBytes;
    object navigator = args.Navigator;
};
```

`NavigationProgressEventHandler` is a public delegate in the same namespace and assembly with signature `void (object sender, NavigationProgressEventArgs e)`. Invocation forwards sender and event-argument references unchanged. It adds no null validation; a handler can receive null references, and its body determines how they are handled. Ordinary multicast invocation order and removal apply, and a handler's exception propagates unchanged.

The implementation follows the [complete retained dotnet/wpf v10.0.0 event-args source](../validation/NavigationProgressEventArgsParityV1479/Guidance/NavigationProgressEventArgs.cs.txt) and the delegate declaration in the [retained NavigationService source](../validation/NavigationProgressEventArgsParityV1479/Guidance/NavigationService.cs.txt), with the [retained MIT license](../validation/NavigationProgressEventArgsParityV1479/Guidance/LICENSE.TXT). It uses oblivious nullable annotations and explicit property getters to preserve the canonical accessor metadata.

This scope covers the standalone event-data class and delegate. Navigation engines, fetching, progress scheduling, routed events, and Windows-runtime replay are outside this contract.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationProgressEventArgs`: 172; `NavigationProgressEventHandler`: 159. Selected whole-source executable coverage passed at 10/10 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).
