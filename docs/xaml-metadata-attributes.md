# XAML metadata attributes

RPF provides four public attributes in `System.Windows.Markup`, in `System.Xaml`. Their constructors store the supplied values, and their public properties expose those values.

| Attribute | Usage | Public constructors | Public properties |
| --- | --- | --- | --- |
| `NameScopePropertyAttribute` | Classes; one instance; inherited | `(string name)`; `(string name, Type type)` | Read-only `string Name`; read-only `Type Type` |
| `MarkupExtensionBracketCharactersAttribute` | Properties; multiple instances; not inherited | `(char openingBracket, char closingBracket)` | Read-only `char OpeningBracket`; read-only `char ClosingBracket` |
| `AcceptedMarkupExtensionExpressionTypeAttribute` | Classes; multiple instances; inherited | `(Type type)` | Mutable `Type Type` |
| `RootNamespaceAttribute` | Assemblies; one instance; inherited | `(string nameSpace)` | Read-only `string Namespace` |

`NameScopePropertyAttribute(string name)` delegates to the two-argument constructor with a null `Type`. The string-taking constructors retain null, empty text, whitespace, dotted names, embedded NUL, Unicode, and supplementary characters as supplied. The `Type` constructors and setter also retain null; they do not validate their inputs. Bracket characters are stored in the corresponding opening/closing properties, including NUL and surrogate code units.

```csharp
using System.Windows.Markup;

[assembly: RootNamespace("Example.App")]

[NameScopeProperty("NameScope", typeof(ViewRoot))]
[AcceptedMarkupExtensionExpressionType(typeof(string))]
[AcceptedMarkupExtensionExpressionType(typeof(int))]
class ViewRoot
{
    [MarkupExtensionBracketCharacters('(', ')')]
    [MarkupExtensionBracketCharacters('[', ']')]
    public object? Value { get; set; }
}
```

`AcceptedMarkupExtensionExpressionTypeAttribute` is a nonsealed class and is marked obsolete with the message, “This is not used by the XAML parser. Please look at XamlSetMarkupExtensionAttribute.” Its mutable `Type` property accepts replacement values without validation. The attribute's `AllowMultiple = true` and `Inherited = true` usage allows several declarations and normal inherited attribute lookup. `MarkupExtensionBracketCharactersAttribute` permits several declarations on a property and is not inherited. The class and assembly attributes use the declared class and assembly targets respectively.

The genuine runtime observations exercise `Attribute.Equals`, `Match`, `TypeId`, and `IsDefaultAttribute`: equal same-type instances with the same stored values compare equal and match; a derived accepted-expression attribute has a `TypeId` equal to its concrete runtime `Type`, and its equality with a base instance was false. `TypeId` on the four direct instances was their runtime type. `IsDefaultAttribute()` was false for the non-default samples used. These are recorded observations for those samples, not a claim about unobserved cases.

[Validation evidence](../validation/XamlMetadataAttributesParity/README.md) records the reference metadata comparison and the separate genuine-runtime observations. This page documents attribute declarations and storage only; it makes no claim about parser, compiler, or XAML feature processing.
