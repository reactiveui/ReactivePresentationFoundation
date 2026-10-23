# StaticResourceExtension compatibility scope

The staged implementation adapts the Microsoft .NET Foundation MIT-licensed
[`StaticResourceExtension.cs`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/StaticResourceExtension.cs)
and the static-resource receiver branch in
[`Setter.cs`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Setter.cs).
The exact English `MarkupExtensionNoContext` and `ParserNoResource` messages come
from the same pinned revision's
[`Resources/Strings.resx`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Resources/Strings.resx).
Source headers preserve attribution. Resource messages are currently English
literals; translated framework satellite-resource behavior is outside this change.

The public extension remains inheritable, has the canonical constructors and
markup/localization attributes, and exposes an oblivious `object ResourceKey`
whose default value is null. Constructor and setter null arguments are rejected.
Lookup requests real `IXamlSchemaContextProvider` and `IAmbientProvider` services,
then searches the writer's nearest ambient dictionaries and Resources/BasedOn
members for FrameworkElement, FrameworkContentElement, Style, and Application.
Dictionary lookup includes merged dictionaries and distinguishes stored null from
a missing key. Style lookup consumes the real `Style.TryFindResource(object,
out object?, out bool)` helper introduced by the adjacent Style work.

An explicit `Application.CurrentOrNull.Resources` fallback handles writers whose
ambient stack omits the application. A null result in this fallback remains a
missing resource, as in WPF's application/system fallback; an ambient dictionary
containing null remains a successful lookup. Missing services preserve WPF's
exception types and runtime extension name. A null service provider retains the
canonical dereference failure. Missing resources throw `System.Exception` with
the pinned parser message, with narrow analyzer suppressions for that contract.

Setter handles a StaticResourceExtension by immediately assigning its provided
value and setting `Handled`. Existing dynamic-resource and binding branches and
receiver argument validation remain in place. Immediate evaluation does not
implement WPF's deferred-reference receiver path.

Known gaps remain: internal SystemResourceKey handling, theme/system resources,
FrameworkTemplate.Resources ambient scope because FrameworkTemplate is absent,
deferred resource references, BAML prefetched values, and resource-dictionary
diagnostic events. There are no synthetic system values or ignored deferred
lookup flags standing in for these mechanisms.

Tests exercise public `System.Windows.Markup.XamlReader.Parse` for dictionary
aliases, merged dictionaries, element scope precedence, inherited Style resources
in a Setter, ambient null resources, and missing-key diagnostics. Small providers
are used only to test absent XAML services; resource resolution uses the real
writer. Other tests inspect public metadata and receiver argument validation.

Local Linux/net10.0 strict product and test builds passed with zero warnings and
errors. All 488 selected cases passed across 50 presentation groups, including
the 12 new StaticResource cases and the 49 Style46 resource/expression regression
groups. The accompanying JSON summary and logs record the runs. Reflection tests
also verify oblivious ResourceKey and ProvideValue nullability metadata.

This validates the stated scope, not complete StaticResource or WPF parity.
