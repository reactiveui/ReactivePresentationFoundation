# Resource reference expression conversion

`System.Windows.Markup.ResourceReferenceExpressionConverter` converts the resource expression returned by `DynamicResourceExtension.ProvideValue` into a fresh `DynamicResourceExtension`. The expression advertises this converter through `TypeDescriptor`; consumers do not need access to its internal type or a dependency property to use it.

```csharp
using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

object key = new object();
object expression = new DynamicResourceExtension(key).ProvideValue(null!);
TypeConverter converter = TypeDescriptor.GetConverter(expression);

var extension = (DynamicResourceExtension)converter.ConvertTo(
    null,
    CultureInfo.InvariantCulture,
    expression,
    typeof(MarkupExtension))!;

bool sameKey = ReferenceEquals(key, extension.ResourceKey); // true
```

The supported destination is exactly `typeof(MarkupExtension)`, although the returned object is a `DynamicResourceExtension`. Requesting `typeof(DynamicResourceExtension)` is unsupported. Each successful conversion creates a new extension holding the identical key object captured by the expression. The converter does not stringify or resolve that key. Changing the original extension's `ResourceKey`, or the key on a converted extension, does not change the expression's captured key reference. Calling `ProvideValue(null!)` on the converted extension creates another real resource expression with that key.

## Capabilities and failures

| Operation | Behavior |
| --- | --- |
| `CanConvertFrom(context, sourceType)` | Always `false`, including a null source type, through `ExpressionConverter`. |
| `CanConvertTo(context, typeof(MarkupExtension))` | `true`. |
| `CanConvertTo(context, destinationType)` for any other non-null type | `false`, through `ExpressionConverter`. |
| `CanConvertTo(context, null)` | `ArgumentNullException` with `ParamName` equal to `destinationType`. |
| `ConvertFrom(context, culture, value)` | Delegates to `ExpressionConverter` and throws its `NotSupportedException`; it does not create an expression. |
| `ConvertTo` with a null or wrong-type value | `ArgumentException` with no `ParamName`, even when the destination is also null. A `DynamicResourceExtension` itself is a wrong-type input. |
| `ConvertTo` with a real resource expression and null destination | `ArgumentNullException` with `ParamName` equal to `destinationType`. |
| `ConvertTo` with a real resource expression and any other non-null destination | Delegates to `ExpressionConverter`, preserving its `NotSupportedException` behavior. This includes string, object, `DynamicResourceExtension`, and `InstanceDescriptor` destinations. |

Value validation precedes destination validation in `ConvertTo`. The unsupported conversion paths use the existing base exception factories, including the runtime converter name in their diagnostics.

The wrong-value diagnostic uses the retained `MustBeOfType` resource: `CurrentUICulture` selects the localized template, and `CurrentCulture` formats it with `value` and `ResourceReferenceExpression`. The `culture` argument to `ConvertTo` does not select the diagnostic language; passing `CultureInfo.InvariantCulture` does not force an invariant-language error. Successful conversion preserves key identity independently of these culture settings. The resources include neutral text and Czech, German, Spanish, French, Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Turkish, Simplified Chinese, and Traditional Chinese translations, with normal resource fallback.

## Validation boundary

The [focused parity fixture](../validation/ResourceExpressionConverterParityV1759/README.md) records a strict build with zero warnings/errors, six passing uninstrumented focused tests, a passing caller compiled against the pinned official 10.0.13 references, exact raw metadata parity with mutation controls, and localized diagnostics against retained official XML. Coverage reached **12/12 executable lines and 6/6 branches**. The [evidence dossier](validation/resource-reference-expression-converter-2026-10-18/README.md) retains independently extracted and verified source/hash/log receipts.

The coverage scope is the entire new `ResourceReferenceExpressionConverter.cs` file, including its resource-manager static initializer, plus only the new `ResourceKey` getter in `ResourceReferenceExpression.cs`. The expression's converter attribute supplies discovery metadata. This scope does not establish coverage for the rest of the expression implementation. All 26 actual culture DLLs and the eight baseline assemblies are pinned; all 1,124 production PDB source entries are bound to a retained source snapshot. The evidence does not assert an exact Git build identity.

This guide describes the direct type-conversion path. End-to-end XAML or BAML serialization is outside this validation boundary.
