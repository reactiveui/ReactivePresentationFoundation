# NavigationFailedEventArgs parity validation

This harness targets the bounded contract of `System.Windows.Navigation.NavigationFailedEventArgs` and `NavigationFailedEventHandler` in PresentationFramework. The argument class is public, unsealed, and derives from `EventArgs`. Its only constructor is internal, with the exact parameter sequence and names `NavigationFailedEventArgs(Uri uri, object extraData, object navigator, WebRequest request, WebResponse response, Exception e)`. The delegate signature is `void (object sender, NavigationFailedEventArgs e)`.

The getter-only payload properties retain the supplied URI, extra data, navigator, request, response, and exception references, including null. Construction performs no validation, normalization, request execution, response processing, or throwing of the supplied exception. These are immutable property references, not a claim that the referenced objects are immutable. `Handled` starts false, is independent for each instance, and supports repeated and reversible writes without replacing the payload.

`GenuineCaller` is configured to compile against genuine WindowsDesktop 10.0.13 reference assemblies supplied through `OfficialReferenceDirectory`. It uses reflection to invoke the internal constructor because applications cannot construct these arguments publicly. `CallerHost` invokes that caller against the physical candidate closure. `ClosureGuard` requires PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, and System.Xaml beside the host, rejects fallback assembly locations, and prints their SHA-256 hashes. This is candidate execution of an official-reference-compiled caller, not Windows WPF runtime replay.

The six `FocusedTests` entry points verify these checks:

- Physical candidate assembly closure and load locations.
- Public extensible class shape, physical PresentationFramework ownership, internal-only construction, canonical constructor parameter names, and getter-only payload properties.
- Identity of all six payload references, including inert request and response subclasses, an unthrown exception, and default false handling state.
- Acceptance of an all-null payload without validation.
- Independent, reversible, and idempotent `Handled` state.
- Delegate sender and argument identity, multicast ordering with shared handling state, handler removal, and forwarding of null arguments.

The request and response fixture objects are inert; these checks do not require network access. `Metadata` delegates to the shared `FullMetadata` comparison tool. Retained canonical source and provenance are in [Guidance/SOURCES.txt](Guidance/SOURCES.txt), including the delegate declaration in `NavigationService.cs`.

This scope excludes navigation execution, navigator event production, network activity, failure recovery, full WPF parity, other target frameworks, and Windows-runtime replay. See the [contract guide](../../docs/navigation-failed-event-args.md) for a handler example.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationFailedEventArgs`: 354; `NavigationFailedEventHandler`: 159. Selected whole-source executable coverage passed at 16/16 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](../../docs/validation/navigation-dpi-contracts-2026-10-17/README.md).
