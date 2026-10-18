Current validation: [actual managed results](validation/managed-contracts-2026-10-18/README.md) retain passing builds, 63 focused tests, whole-file coverage and exact runtime metadata. XmlAttributeProperties retains its reference-only BeforeFieldInit mismatch; genuine Windows behavior remains unverified. The source-preparation narrative below is historical where it describes pending checks.

# XmlAttributeProperties

The proposed `System.Windows.Markup.XmlAttributeProperties` addition supplies a sealed, non-static attached-property owner in PresentationFramework. Its private constructor prevents public construction. Four public static readonly dependency-property fields and eight static accessors expose XML attribute storage through the existing dependency-property engine.

| Field | Value type | Default | Inherits |
| --- | --- | --- | --- |
| `XmlSpaceProperty` | `string` | `"default"` | No |
| `XmlnsDictionaryProperty` | `XmlnsDictionary` | `null` | Yes |
| `XmlnsDefinitionProperty` | `string` | `"http://schemas.microsoft.com/winfx/2006/xaml"` | Yes |
| `XmlNamespaceMapsProperty` | `System.Collections.Hashtable` | `null` | Yes |

Each property has a `Get` and `Set` method: `GetXmlSpace`/`SetXmlSpace`, `GetXmlnsDictionary`/`SetXmlnsDictionary`, `GetXmlnsDefinition`/`SetXmlnsDefinition`, and `GetXmlNamespaceMaps`/`SetXmlNamespaceMaps`. Every accessor takes `dependencyObject`; each setter's second argument is `value`. A null target throws `ArgumentNullException` with `ParamName` equal to `dependencyObject`. Public reference annotations remain nullable-oblivious. Null values are permitted and become explicit local values; `ClearValue` removes the local value so the inherited value or default becomes effective again.

```csharp
using System.Windows;
using System.Windows.Markup;

var target = new DependencyObject();
var namespaces = new XmlnsDictionary { ["example"] = "urn:example" };
XmlAttributeProperties.SetXmlnsDictionary(target, namespaces);
XmlAttributeProperties.SetXmlSpace(target, "preserve");
var sameDictionary = XmlAttributeProperties.GetXmlnsDictionary(target);
```

The accessors use ordinary `GetValue`/`SetValue` storage. Strings are not constrained to recognized XML tokens; dictionary and map references are retained without copying. The three inheritable namespace properties follow existing logical ownership. A local value, including null, suppresses inheritance; clearing it restores inheritance. `XmlSpace` stays local even when a logical ancestor has a value.

`SetXmlnsDictionary` has one special rule: after checking the target for null, it silently skips assignment when `dependencyObject.IsSealed` is true, preserving the existing effective and local dictionary values. The other three setters call `SetValue` directly and retain its normal mutation restrictions. The proposed frozen `SolidColorBrush` test expects those setters to throw `InvalidOperationException`. The dictionary object's own `Seal` operation is a separate contract described in [XmlnsDictionary](xmlns-dictionary.md).

All four fields carry `Browsable(false)`; only `XmlSpaceProperty` carries `Localizability(NeverLocalize)`. Every getter has `AttachedPropertyBrowsableForType(typeof(DependencyObject))`. Namespace getters have `DesignerSerializationVisibility.Hidden`; `GetXmlSpace` and `GetXmlnsDefinition` request serialization as attributes.

The pinned genuine runtime source uses an explicit static constructor, so the proposal intentionally omits `TypeAttributes.BeforeFieldInit`. A reference-assembly flag discrepancy must be recorded separately from that runtime-source initialization contract; this preparation has not measured reference or Windows runtime metadata. Internal parser helpers and conditional `Lookups` APIs are outside this addition. This attached-property surface does not establish full XAML parser or loader integration.

The [validation dossier](validation/xml-attribute-properties/README.md) records exact source and license provenance, eight proposed test methods producing 11 expected cases, and the checks still owned by root. No test, metadata comparison, coverage measurement or Windows runtime result is claimed by this guide.
