# Template metadata attributes

`System.Windows.TemplatePartAttribute`, `TemplateVisualStateAttribute`, and `StyleTypedPropertyAttribute` describe a control's template contract in `PresentationFramework`. Each is a sealed `Attribute`, applies to classes, permits multiple declarations, and is inherited.

| Attribute | Writable properties | Meaning |
| --- | --- | --- |
| `TemplatePartAttribute` | `Name: string`, `Type: Type` | Expected named element and its type |
| `TemplateVisualStateAttribute` | `Name: string`, `GroupName: string` | Expected visual state and its group |
| `StyleTypedPropertyAttribute` | `Property: string`, `StyleTargetType: Type` | Style-valued property and its intended target type |

All three have a public parameterless constructor. Their properties initially return `null`, preserve assigned object references, and accept `null`, empty strings, and arbitrary type objects without validation. Signatures use nullable-oblivious metadata, matching the reference declarations; nullable-enabled callers may need a null-forgiving operator when deliberately assigning `null`.

```csharp
using System.Windows;
using System.Windows.Controls;

[TemplatePart(Name = "PART_Content", Type = typeof(ContentPresenter))]
[TemplateVisualState(Name = "Active", GroupName = "CommonStates")]
[TemplateVisualState(Name = "Inactive", GroupName = "CommonStates")]
[StyleTypedProperty(Property = nameof(ItemStyle), StyleTargetType = typeof(Control))]
public class StatusControl : Control
{
    public Style ItemStyle { get; set; }
}
```

These declarations supply discoverable metadata. They do not locate named elements, enforce template structure, execute state transitions, or apply styles. Control behavior requires the corresponding implementation elsewhere.

Reflection with inheritance enabled returns declarations from base classes as well as declarations on the derived class; requesting only directly declared attributes excludes the base declarations. Repeated declarations are retained.

The implementations use explicit fields and accessors to preserve reference accessor metadata. Replacing them with auto-properties changes compiler-generated accessor attributes even when property behavior remains the same. See the [validation record](../validation/TemplateAttributesParityV924/README.md) for the evidence boundary and retained records.
