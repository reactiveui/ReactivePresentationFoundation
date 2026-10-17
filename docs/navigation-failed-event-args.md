# Navigation-failed event arguments

`System.Windows.Navigation.NavigationFailedEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its paired delegate is `void NavigationFailedEventHandler(object sender, NavigationFailedEventArgs e)`.

The only constructor is internal, with the canonical signature `NavigationFailedEventArgs(Uri uri, object extraData, object navigator, WebRequest request, WebResponse response, Exception e)`. Applications have no public construction entry point. The public getter-only properties `Uri`, `ExtraData`, `Navigator`, `WebRequest`, `WebResponse`, and `Exception` retain the supplied references unchanged, including null values. Construction performs no validation or normalization, sends no request, reads no response, and does not throw the supplied exception. The payload references cannot be replaced through these properties; the referenced objects themselves are not frozen.

`Handled` is the only writable property. It starts as `false` for each instance and can be set repeatedly to either value without changing the failure payload. Ordinary delegate invocation preserves sender and argument identity. Multicast handlers run in registration order and observe the same mutable `Handled` state; setting it does not itself stop later delegates.

```csharp
using System.Windows.Navigation;

NavigationFailedEventHandler handler = (sender, args) =>
{
    Exception failure = args.Exception;
    args.Handled = true;
};
```

This contract covers the event-data primitive and delegate. It does not establish navigation execution, event production by a navigator, network activity, failure recovery, full WPF parity, other target frameworks, or Windows-runtime replay.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationFailedEventArgs`: 354; `NavigationFailedEventHandler`: 159. Selected whole-source executable coverage passed at 16/16 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).
