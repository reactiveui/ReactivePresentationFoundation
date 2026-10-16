# XAML content-wrapper metadata attribute

RPF supplies `System.Windows.Markup.ContentWrapperAttribute` in System.Xaml. This public sealed attribute identifies a type that can wrap content in a collection. It derives from `System.Attribute` and is declared for classes with `AllowMultiple = true` and `Inherited = true`.

The single public constructor accepts a `Type` and retains the exact supplied value. It does not reject `null`; the public reference metadata leaves the parameter and `ContentWrapper` property nullable state unknown. `ContentWrapper` returns the retained type reference unchanged, including `null`.

`Equals` returns true for another `ContentWrapperAttribute` whose `ContentWrapper` compares equal to this instance's value; it returns false for `null`, a different wrapper type, or an object of another kind. `GetHashCode` returns the wrapper type's hash code, or zero when the wrapper is null. `TypeId` returns the attribute instance itself. It does not return the wrapper type or a shared identifier. Consequently, instances with equal wrappers compare equal and have matching hashes, while their `TypeId` values remain their own instances.

Multiple declarations on a class are permitted and preserved as separate metadata entries, including repeated wrapper types and a null wrapper. Because the attribute is inherited, reflection that requests inherited attributes can include the base class declarations along with declarations on the derived class; direct-only queries see only declarations applied directly to the queried class. Consumers should decide how to interpret the resulting sequence for their own metadata use.

```csharp
using System.Windows.Markup;

[ContentWrapper(typeof(List<string>))]
[ContentWrapper(typeof(List<int>))]
public sealed class CollectionHost;

var metadata = new ContentWrapperAttribute(typeof(List<string>));
// metadata.ContentWrapper retains typeof(List<string>).
// metadata.TypeId is metadata itself.
```

This is a managed metadata attribute contract. It does not itself wrap content, enumerate collection items, or implement XAML parsing or object construction.

[Validation and retained evidence](../validation/ContentWrapperAttributeParity/README.md) record exact selected-type declaration comparison with the canonical WindowsDesktop **10.0.13 reference**, plus **9 matching public observation rows** against the separate genuine managed System.Xaml **10.0.12 runtime oracle** using an unchanged reference-compiled caller. One focused actual-product test passed. Whole-file scoped coverage was **5/5 executable lines (100%)** and **4/4 reported branches (100%)**. These results establish this attribute's bounded metadata contract.
