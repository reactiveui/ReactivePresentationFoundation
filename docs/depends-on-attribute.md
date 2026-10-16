# XAML member dependency metadata

RPF supplies `System.Windows.Markup.DependsOnAttribute` in System.Xaml. This public sealed attribute derives from `System.Attribute` and identifies another member on which an attributed member depends. It applies to methods and properties, permits repeated attributes, and is inherited (`AttributeUsage.Inherited = true`).

```csharp
using System.Windows.Markup;

public class Example
{
    public string Source { get; set; } = "";

    [DependsOn(nameof(Source))]
    public string Result { get; set; } = "";
}
```

The sole constructor, `DependsOnAttribute(string name)`, stores its argument unchanged. The getter-only `Name` property returns that same string reference. Null, empty, whitespace, embedded-null, Unicode and long names are accepted; the attribute performs no member lookup or name validation.

The overridden getter-only `TypeId` returns the attribute instance itself. Repeated reads return the same object, while two separate attributes have distinct `TypeId` object references. Identity is separate from inherited `Attribute` equality: two instances holding equal names compare equal through `Equals` and `Match`, have equal hash codes, and their `TypeId` values compare equal through `Equals`. Different names compare unequal. The focused fixtures also check that null and wrong-type comparisons are false and that `IsDefaultAttribute()` is false.

The public declarations follow the WindowsDesktop **10.0.13 reference** contract: reflection reports unknown nullable state for the constructor parameter, `Name` and `TypeId`. This does not prevent a null name at runtime. The separate genuine managed **10.0.12 runtime oracle** reports nullable state for the name parameter and `Name`, and non-null state for `TypeId`; validation verifies this version distinction explicitly before comparing behavior.

This attribute provides metadata. The evidence does not establish parser dependency ordering, XAML loader integration or general System.Xaml parity.

[Validation and reproduction](../validation/DependsOnAttribute/README.md) retain exact selected-type declaration and effective canonical nullable metadata comparisons, plus matching managed oracle behavior through an unchanged reference-compiled caller. Two focused tests passed against the actual product assembly. Whole-file scoped coverage was **3/3 executable lines (100%)**, with **0/0 reported branches (N/A)**.
