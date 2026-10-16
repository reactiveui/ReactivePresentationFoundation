# XAML name attributes

RPF supplies three public sealed `System.Attribute` subclasses in `System.Windows.Markup`, in System.Xaml:

| Type | Designated property |
| --- | --- |
| `RuntimeNamePropertyAttribute` | An object's runtime name |
| `UidPropertyAttribute` | A localization identifier |
| `DictionaryKeyPropertyAttribute` | An implicit dictionary key |

Each has one public constructor taking `string name`, and one public read-only `string Name` property with a nonvirtual getter. Construction stores the exact input reference. Null, empty text, whitespace, dotted names, embedded NUL, Unicode and long strings are accepted without validation or normalization. Reading `Name` returns that same reference. The constructor parameter, property and getter return retain the canonical reference API's effective nullable state `Unknown`; this metadata does not prevent null at runtime.

```csharp
using System.Windows.Markup;

[RuntimeNameProperty("ObjectName")]
[UidProperty("LocalizationId")]
[DictionaryKeyProperty("ResourceKey")]
class Resource
{
    public string ObjectName { get; set; } = string.Empty;
    public string LocalizationId { get; set; } = string.Empty;
    public string ResourceKey { get; set; } = string.Empty;
}
```

All three attributes target classes, allow one instance, and are inherited. Ordinary CLR attribute lookup with inheritance enabled finds a base class's attribute unless a derived class replaces that attribute. These attributes only designate a property name; they do not verify that the property exists.

The raw `AttributeUsage` declarations deliberately preserve the reference metadata, including which default-valued named arguments are explicitly present:

| Type | Declaration |
| --- | --- |
| `RuntimeNamePropertyAttribute` | `[AttributeUsage(AttributeTargets.Class)]` |
| `UidPropertyAttribute` | `[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]` |
| `DictionaryKeyPropertyAttribute` | `[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]` |

[Validation](../validation/XamlNameAttributes/README.md) compares declared public metadata exactly against the WindowsDesktop **10.0.13 reference assembly**. A separate genuine managed **10.0.12 runtime** supplies behavior observations; its nullable, getter and forwarding metadata differs and is not the chosen metadata contract. Two focused tests against the actual product passed, covering **6/6 executable lines (100%)**, with **0/0 branches (N/A)** across the three complete source files.

This is managed attribute storage and CLR reflection support. It does not establish XAML parser, loader, localization, name registration or dictionary key processing behavior.
