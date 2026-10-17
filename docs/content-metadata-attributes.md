# Content, theme, and editing metadata attributes

The managed `PresentationCore` assembly supplies `System.Windows.Resources.AssemblyAssociatedContentFileAttribute`; managed `PresentationFramework` supplies `System.Windows.ThemeInfoAttribute` and `System.Windows.Documents.TextElementEditingBehaviorAttribute`.

These are sealed metadata containers. `AssemblyAssociatedContentFileAttribute` retains its constructor string exactly, including null, empty strings, whitespace, casing, separators, and relative path segments. Its read-only `RelativeContentFilePath` does not validate or normalize paths. `ThemeInfoAttribute` retains both `ResourceDictionaryLocation` arguments verbatim, including undefined enum values, in read-only properties. `TextElementEditingBehaviorAttribute` has a public parameterless constructor and two independently mutable Boolean properties, `IsMergeable` and `IsTypographicOnly`, both initially false.

| Attribute | Valid target | Allow multiple | Inherited |
| --- | --- | --- | --- |
| AssemblyAssociatedContentFile | Assembly | true | true |
| ThemeInfo | Assembly | false | true |
| TextElementEditingBehavior | Class | false | true |

A consumer can declare content and dictionary locations and annotate a formatting element:

```csharp
using System.Windows;
using System.Windows.Documents;
using System.Windows.Resources;

[assembly: AssemblyAssociatedContentFile("Assets/help.html")]
[assembly: ThemeInfo(ResourceDictionaryLocation.None,
                     ResourceDictionaryLocation.SourceAssembly)]

[TextElementEditingBehavior(IsMergeable = true, IsTypographicOnly = true)]
public class FormattingMarker { }
```

Consumers can retrieve these declarations through ordinary custom-attribute reflection. Class annotations inherit unless a derived class supplies its own declaration. These attributes alone do not copy content files, implement an editor, load dictionaries, or provide a theme engine. The internal WPF `ThemeInfoAttribute.FromAssembly` helper is outside this public contract and is not required by the validated caller.

The [validation dossier](validation/content-metadata-attributes-2026-10-17/README.md) records comparison with genuine Windows Desktop 10.0.13 reference metadata and a caller compiled against those references, then executed against actual managed product assemblies. This is narrowly scoped evidence for these three attributes; it is neither whole-framework parity nor a native Windows execution oracle.

Final v966 actor acceptance passed the genuine-reference caller on .NET 10.0.13 and full raw metadata comparison for all three types. Selected-source coverage is 14/14 executable lines; branch coverage is N/A (0/0). Strict managed builds for net8.0, net9.0, net10.0, and net11.0 reported zero warnings/errors. The dossier records actor identities, PDB/source verification, and the distinction between producer source and later upstream build/SDK changes.
