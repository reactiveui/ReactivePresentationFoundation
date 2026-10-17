# Fragment-navigation event arguments

`System.Windows.Navigation.FragmentNavigationEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its only constructor is internal: `FragmentNavigationEventArgs(string fragment, object Navigator)`, including the capitalized `Navigator` parameter name. Applications cannot construct it through a public constructor.

`Fragment` and `Navigator` have public getters and no setters. Construction stores both supplied references unchanged, including null, empty or unusual fragment strings, and an already boxed navigator value. It performs no validation or normalization. `Handled` has public get and set accessors, initially returns false, and supports repeated assignments and resetting to false. Its value is independent for each instance and does not change either payload.

The public typed delegate is `void FragmentNavigationEventHandler(object sender, FragmentNavigationEventArgs e)`. Ordinary delegate invocation preserves sender and argument identity, accepts null inputs, and invokes multicast subscribers in order. Subscribers share the same mutable arguments; an exception propagates unchanged and prevents later subscribers from running.

```csharp
using System.Windows.Navigation;

FragmentNavigationEventHandler handler = (sender, e) =>
{
    var fragment = e.Fragment;
    var navigator = e.Navigator;
    e.Handled = true;
};
```

This scope covers the event-data primitive and typed delegate. It does not establish a navigation engine, fragment lookup, scrolling, browser integration, or Windows-runtime replay.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `FragmentNavigationEventArgs`: 186; `FragmentNavigationEventHandler`: 159. Selected whole-source executable coverage passed at 8/8 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](validation/navigation-dpi-contracts-2026-10-17/README.md).
