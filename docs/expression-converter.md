# ExpressionConverter

`System.Windows.ExpressionConverter` is a public, extensible `TypeConverter` that reports conversion as unsupported. RPF implements it in `RPF.WindowsBase.dll`; the `WindowsBase.dll` compatibility facade forwards the canonical type identity to that implementation.

| Call | Result |
| --- | --- |
| `CanConvertFrom(context, sourceType)` | Always `false`, including a null type |
| `CanConvertTo(context, destinationType)` | Always `false`, including a null type |
| `ConvertFrom(context, culture, value)` | Throws the exception produced by `TypeConverter.GetConvertFromException(value)` (`NotSupportedException` for the observed inputs, including null) |
| `ConvertTo(context, culture, value, destinationType)` | Throws the exception produced by `TypeConverter.GetConvertToException(value, destinationType)` (`NotSupportedException` for the observed non-null destination types; `NullReferenceException` for a null destination) |

The standard exception helpers preserve converter subclass identity in messages. The converter ignores context and culture and does not format input objects. Inherited convenience overloads dispatch through these overrides. It does not serialize or parse expressions, including conversion to strings or `InstanceDescriptor`.

`Expression` carries `[TypeConverter("System.Windows.ExpressionConverter")]`. `TypeDescriptor.GetConverter(typeof(Expression))` discovers this converter. The converter has a public parameterless constructor and four public virtual, non-final overrides. Their parameter names, types, flags and attributes match Microsoft.WindowsDesktop.App.Ref **10.0.13** public metadata. Reference-type parameter and return nullability is oblivious (`Unknown`), preserved with a scoped annotation directive. Microsoft implementation bodies and private state were not inspected.

The unchanged caller compiled against the canonical **10.0.13 WindowsBase** reference assembly produces **83/83 matching public observations** against both the actual RPF DLL and an unmodified official **10.0.12 WindowsBase** runtime DLL. The matrix covers capability queries, unsupported conversion exceptions and messages, null values and destination types, hostile contexts and inputs, cultures and converter discovery. These observations establish the tested converter behavior; they do not establish general WPF, XAML serialization or native UI equivalence.

The focused collection and separate plain execution pass **4/4 tests**, as does the independent root rerun. Whole-file actual-DLL coverage is **4/4 executable lines (100%)**. There are **0 branch sequence points**, so branch coverage is **N/A**, not a measured 100%. The file passes the 98% coverage gate without ranges, exclusions or merged reports.

The strict `RPF.WindowsBase` producer build completed in **20.41 seconds**, with **0 warnings and 0 errors**. The frozen actor is `artifacts/expression-converter-composed-v6/actor/RPF.WindowsBase.dll`, MVID `dadc5be3-5009-41a1-906f-1611b26c2ddb`, SHA256 `6c7286693247b764c9991244921a9eab9927bf1262948e54717c9a0928976b49`. See the [validation README](../validation/ExpressionConverter/README.md) for retained evidence and reproduction details.
