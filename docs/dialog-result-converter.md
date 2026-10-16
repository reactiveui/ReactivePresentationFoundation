# DialogResultConverter

`System.Windows.DialogResultConverter` is a public, extensible `TypeConverter` in `PresentationFramework.dll`. It rejects every conversion.

| Call | Result |
| --- | --- |
| `CanConvertFrom(context, sourceType)` | Always `false`, including a null source type |
| `CanConvertTo(context, destinationType)` | Always `false`, including a null destination type |
| `ConvertFrom(context, culture, source)` | Always throws `InvalidOperationException` |
| `ConvertTo(context, culture, value, destinationType)` | Always throws `InvalidOperationException`, including a null destination type |

Both conversion methods use the exact message `DialogResult property cannot be set in markup or serialized to string.` Context, culture and input values are ignored; even a context whose members throw and a value whose `ToString()` throws produce that same rejection. Inherited convenience conversion overloads dispatch through these overrides. Subclasses can override all four methods.

A consumer property can select the converter with `[TypeConverter(typeof(DialogResultConverter))]`. The focused consumer verifies discovery through `TypeDescriptor`, rejection of string parsing and serialization, and preservation of its existing nullable Boolean property value after a failed conversion. This validates a custom consumer property; it does not establish a `Window.DialogResult` API or window behavior.

The public parameterless constructor, four public virtual non-final overrides, parameter names, constructor-aware attributes, flags, interfaces and effective nullable metadata match Microsoft.WindowsDesktop.App.Ref **10.0.13**. Reference-type annotations are oblivious (`Unknown`). An unchanged caller compiled against that canonical reference produces **498/498 exact matching public observations** against the frozen RPF actor and an official **10.0.12 PresentationFramework** runtime. The matrix includes null and hostile inputs, cultures, inherited behavior and property converter discovery. Public MIT WPF v10.0.0 source guidance and its provenance are retained separately; localization beyond the installed genuine runtime satellites is not claimed.

The independent root collection passes **5/5 tests**. Whole-file coverage from one unfiltered actual-DLL report is **4/4 executable lines (100%)**. There are **0 branch sequence points**, so branch coverage is **N/A**. The strict PresentationFramework producer [build log](../validation/DialogResultConverter/records/product-build/pf-build.log) records **54.79 seconds with 0 warnings and 0 errors**. These results describe the frozen actor at `artifacts/input-culture-converters-composed-v12/actor`, not general WPF parity. See the [validation README](../validation/DialogResultConverter/README.md) for evidence, identities and reproduction.
