# FragmentNavigationEventArgs parity validation

This fixture covers the standalone `System.Windows.Navigation.FragmentNavigationEventArgs` and `FragmentNavigationEventHandler` contracts in PresentationFramework. The args derive from EventArgs, expose a single internal `(string fragment, object Navigator)` constructor, preserve both payloads without validation, and expose read-only Fragment/Navigator plus an independently mutable Handled flag initially false. Nullable annotations remain oblivious as in canonical WPF.

Complete canonical sources are retained in Guidance with the MIT license:

- [FragmentNavigationEventArgs.cs](Guidance/FragmentNavigationEventArgs.cs.txt), from [dotnet/wpf v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/FragmentNavigationEventArgs.cs).
- [NavigationService.cs](Guidance/NavigationService.cs.txt), containing `public delegate void FragmentNavigationEventHandler(object sender, FragmentNavigationEventArgs e);`, from [dotnet/wpf v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/NavigationService.cs).
- [MIT license](Guidance/LICENSE.TXT), from [dotnet/wpf v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/LICENSE.TXT).

GenuineCaller must compile against Microsoft.WindowsDesktop.App.Ref 10.0.13 ref/net10.0 supplied as OfficialReferenceDirectory. It then runs in CallerHost against six explicitly referenced physical candidate assemblies; ClosureGuard rejects missing assemblies or fallback resolution. The nonpublic constructor is invoked through reflection since ordinary consumers cannot construct these args.

Metadata links the existing shared FullMetadata extractor/comparator. Extract and compare both named types separately against the genuine reference. The intended comparison includes declared public/protected metadata and exact nullable encodings, with leaf mutation controls to check the comparator.

FocusedTests contains six cases covering physical closure, constructor/property/delegate shape, null/empty/unusual fragment pass-through, boxed and reference navigator identity, default/repeated/reset/independent flags, multicast order and removal, null delegate inputs, and unchanged subscriber exception propagation with skipped later subscribers. changed-lines.json selects the whole executable args source for coverage. The delegate declaration has no executable body. .NET 10.0.13 is pinned with roll-forward disabled.

This bounded contract does not provide a navigation engine, fragment lookup, scroll behavior, browser integration, or Windows-runtime replay.


Accepted bounded validation: the official-reference-compiled caller passed against the six physical candidate assemblies; 6/6 focused tests passed with zero failures and zero skips. Raw and semantic declared public/protected metadata equality passed against Microsoft.WindowsDesktop.App.Ref 10.0.13, including nullable encodings. Rejected leaf mutations: `FragmentNavigationEventArgs`: 186; `FragmentNavigationEventHandler`: 159. Selected whole-source executable coverage passed at 8/8 lines (100%); branches 0/0 (N/A). Declaration-only delegates have no executable denominator. These are reference-assembly comparisons and candidate executions, not a Windows WPF runtime oracle or acceptance across all target frameworks.

See the [sealed validation dossier](../../docs/validation/navigation-dpi-contracts-2026-10-17/README.md).
