# Document destinations and dialog shortcut descriptors

RPF provides four additional WPF types in their canonical `PresentationFramework` assembly:

| Type | Supported contract |
| --- | --- |
| `System.Windows.Documents.LinkTarget` | Parameterless construction and mutable, unvalidated `Name`, including null |
| `System.Windows.Documents.LinkTargetCollection` | Sealed `CollectionBase` subtype with typed indexer, add/insert/remove/contains/index/copy operations and inherited non-generic collection APIs |
| `Microsoft.Win32.FileDialogCustomPlace` | Path and known-folder constructors, public getters and canonical private setters |
| `Microsoft.Win32.FileDialogCustomPlaces` | All 17 WPF shortcut properties with canonical Windows known-folder GUIDs |

Ordinary WPF application code can now use these declarations without introducing application-specific replacements:

```csharp
var destinations = new System.Windows.Documents.LinkTargetCollection();
destinations.Add(new System.Windows.Documents.LinkTarget { Name = "chapterOne" });
var documents = Microsoft.Win32.FileDialogCustomPlaces.Documents;
var shortcut = new Microsoft.Win32.FileDialogCustomPlace("/tmp/documents");
```

The collection deliberately follows `CollectionBase` rather than a generic collection. Its non-generic `IList` accepts arbitrary non-null objects; reading such an entry through the typed indexer throws `InvalidCastException`. Null insertion is rejected, duplicates preserve reference identity, removing an absent value throws, and mutation invalidates existing enumerators. `Name` does not enforce XAML identifier syntax.

The path constructor stores null as an empty string and leaves `KnownFolder` empty. The GUID constructor preserves any identifier, including an empty GUID, and leaves `Path` null. Neither constructor performs file-system validation. Known-folder shortcuts retain Windows identifiers on every platform; they do not claim to resolve Windows locations on Linux.

Runtime `System.Xaml.XamlServices` loads a `LinkTargetCollection` with named children in the ordinary presentation XML namespace. The SDK-switch fixture uses unchanged WPF C# and a generated ordinary WPF view with `Project Sdk="RPF.Sdk"`, `UseWPF=true`, a Windows target framework and `RPFBackend=Portable`.

## Verification

The reproducible fixtures are in [validation/DocumentAndDialogContracts](../validation/DocumentAndDialogContracts). They cover mutable names; typed and non-generic list behavior; copy bounds, null handling and exceptions; all known-folder IDs; constructor states; assembly identity; runtime XAML; an unchanged official-WPF-reference-compiled caller; and an actual packaged SDK consumer.

Fedora 45 x64 verification on 21 October 2026 passed the complete solution build across its declared targets with zero warnings/errors in 20m38s, the .NET 8–11 focused matrix (29 test executions), and all nine independent package-consumer tests. The four complete new production files cover 30/30 executable lines and 2/2 branch paths. The reference-compiled caller covers 14/14 lines and the SDK view covers 7/7 lines, both with zero raw branch points. A negative coverage-gate check rejects a missing selected file. All 17 known-folder values also match the pinned WPF source independently of the test constants.

The broader regression run passed 4,783 tests across 16 solution test modules with zero failures and three Windows-only skips. It ran on isolated X11 with native capture enabled, using .NET 10 except for the fixed-.NET 11 build-task module. These counts exclude the separately published application smoke suite, which was not rerun for this managed-contract slice. Raw logs, source and binary hashes, before/after feeds, metadata comparisons and coverage reports are retained locally in `artifacts/document-dialog-validation`.

The local package comparison retains SDK `0.1.0-preview.0.914` and its unchanged dependencies, and repacks only `PresentationFramework` under the same development version in a separate feed with a separate cache. All four packaged owner DLLs byte-match the strict solution outputs, and the .NET 10 test host loads that exact packaged DLL. The identical C# and XAML fail against the original package set because all four types are absent, then build and execute with the replacement owner. This is a controlled local package comparison, not a published release or a fresh build of every retained dependency. The project-file comparison verifies that migration from the checked-in WPF baseline changes only the SDK name and the RPF backend setting.

The contract reference is pinned to WPF 10.0.13: [LinkTarget and LinkTargetCollection](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/LinkTarget.cs), [FileDialogCustomPlace](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialogCustomPlace.cs), and [FileDialogCustomPlaces](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialogCustomPlaces.cs). A PE metadata comparison checks the public/protected type and method shapes for these four types, including owner, inheritance, flags, return/parameter types and parameter names. It does not compare custom attributes or private members; the tests separately check the retained private setters.

## Remaining work

These additions remove managed declaration and behavior blockers. They do not implement `OpenFileDialog`, `SaveFileDialog`, native dialog favorites, Linux known-folder mapping, fixed-document rendering or navigation to link destinations. Independently keyed compiled-XAML link collections remain outside this slice. The SDK view exercises the new APIs from its ordinary code behind; its markup does not declare a link collection. No genuine Windows WPF runtime or macOS execution is claimed. Historical parity inventory counts are unchanged, and arbitrary existing WPF applications still require further compatibility work.
