# TextDecorationCollectionConverter

`System.Windows.TextDecorationCollectionConverter` supports the WPF string grammar, converter discovery, and reconstruction through `InstanceDescriptor`. Strings accept the standard decoration names and comma-separated combinations, with the official handling of whitespace, `None`, duplicate decorations, and invalid tokens. Conversion to string is unsupported; the supported reconstruction path uses the collection constructor.

The collection carries `[TypeConverter(typeof(TextDecorationCollectionConverter))]`. Discovery through `TypeDescriptor.GetConverter(typeof(TextDecorationCollection))`, a property's collection attribute lookup, and the property descriptor's converter is exercised by the focused tests. The official attribute is retained on the handwritten partial declaration, `Guidance/TextDecorationCollection.official.cs.txt`; the generated partial supplies constructor guidance.

Localized diagnostics retain the three selected resource keys in the neutral resource and 13 satellite cultures. Tests cover culture handling and localized diagnostic lookup alongside parsing, supported conversion types, constructor errors, and descriptor reconstruction.

The selected converter's complete declared public/protected metadata agrees raw and semantically with the genuine .NET 10.0.13 reference; all 199 scalar leaf mutation controls are rejected. Four focused TUnit tests pass on .NET 10.0.13. Whole-file selected coverage is 50/50 executable lines and 36/36 branches (100% each), covering the converter and the entire foundation `TextDecorationCollection.cs`, including the default constructor, two added constructors, and discovery behavior. Attribute declarations are non-executable and do not contribute to these denominators.

A genuine-reference-compiled caller also passes against the frozen producer actor, with exit 0 and `text-decoration-contract-ok`; the retained stdout records actor and caller identities and resolved bindings.

The collection remains based on `Collection<TextDecoration>`. Its constructors and converter attribute do not establish full WPF collection parity: Freezable/Animatable behavior, dependency-object ownership and notifications, freezing, cloning, collection-wide mutation validation, and other collection APIs remain outside this cohort. The standard `TextDecorations` collections are not WPF's cached frozen collections. Rendering and native Windows WPF execution are outside this evidence.

The [retained evidence](validation/text-decoration-converter-2026-10-17/README.md) identifies the frozen actor and source by SHA-256 and PDB document checks. Its producer source predates unrelated current workspace changes; this is selected-source evidence and makes no exact-current-HEAD claim.
