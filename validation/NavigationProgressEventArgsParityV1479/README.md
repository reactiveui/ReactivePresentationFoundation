# NavigationProgressEventArgs parity validation

The bounded contract comprises `System.Windows.Navigation.NavigationProgressEventArgs` and `NavigationProgressEventHandler` in PresentationFramework. The public, unsealed argument class has a single internal constructor, `NavigationProgressEventArgs(Uri uri, long bytesRead, long maxBytes, object Navigator)`, and four public, nonvirtual, getter-only properties. The constructor preserves URI and navigator reference identity, including null, and both independent signed 64-bit counts without validation or normalization. See the [API guide](../../docs/navigation-progress-event-args.md).

The focused fixture declares checks for physical assembly closure, constructor/property shape, signed counts, URI identity, navigator identity and ordinary event-args reference equality, and delegate behavior. The signed-count method loops over a nine-by-nine matrix of boundary values; these are loop cases within one focused check, not separate tests. Delegate checks cover sender/argument identity, multicast order and removal, null arguments, and propagated exception identity.

The complete retained canonical sources are [NavigationProgressEventArgs.cs](Guidance/NavigationProgressEventArgs.cs.txt) and [NavigationService.cs](Guidance/NavigationService.cs.txt), with the [MIT license](Guidance/LICENSE.TXT), from dotnet/wpf v10.0.0:

- https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/NavigationProgressEventArgs.cs
- https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/NavigationService.cs
- https://github.com/dotnet/wpf/blob/v10.0.0/LICENSE.TXT

The harness pins runtime 10.0.13 with roll-forward disabled. `GenuineCaller` compiles against official Microsoft.WindowsDesktop.App.Ref 10.0.13 supplied through `OfficialReferenceDirectory`. `CallerHost` and `FocusedTests` use six physical candidate assemblies (`PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml`); the closure guard requires each loaded assembly to come from the application directory and emits its SHA-256 hash. `Metadata` uses the shared full-metadata implementation. The whole production file is included in `changed-lines.json`.

Navigation engines, fetching, progress scheduling, routed events and Windows-runtime replay are outside this bounded contract.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `NavigationProgressEventArgs`: 172; `NavigationProgressEventHandler`: 159. Selected whole-source executable coverage passed at 10/10 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](../../docs/validation/navigation-dpi-contracts-2026-10-17/README.md).
