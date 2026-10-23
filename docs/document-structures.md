# Document structure support

The `System.Windows.Documents.DocumentStructures` family models the public XPS semantic structure tree. Its `IAddChild` implementations accept only the child types defined by WPF. The public `Add` overloads reject null, while markup text nodes are ignored. `StoryFragments` and `StoryFragment` declare the same content properties as WPF.

WPF stores accepted children internally but its generic enumerators throw `NotSupportedException`; the nongeneric enumerators delegate to the generic enumerators and throw the same exception. This compatibility behavior is preserved.

## Pinned source

The implementation is based on dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

The source headers retain the .NET Foundation attribution and MIT license notice. This port covers the public document-structure API and its markup child contracts; it does not implement complete WPF document-structure integration with fixed-document layout. In particular, WPF's internal `FixedDSBuilder` and `FixedElement` machinery, including `FixedElement.ElementType` storage, is outside this API port's scope.

- `NamedElement.cs` defines the XPS XML namespace mapping, `BlockElement`, `StoryBreak`, and `NamedElement`.
- `SemanticBasicElement.cs` defines the semantic base and each section, paragraph, figure, list, and table child contract, including the unsupported typed enumerators.
- `StoryFragments.cs` defines story fragment content metadata, child validation, and the unsupported enumerators.

Source paths:

- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentStructures/NamedElement.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentStructures/SemanticBasicElement.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentStructures/StoryFragments.cs`

Linux validation receipts are under `docs/compatibility-receipts/document-structures35/`.
This section does not establish complete WPF API, layout or binary compatibility.
