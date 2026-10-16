# Public TypeExtension converter observations

All 40 reviewed selectors ran in separate fresh children with actual exit 0. Oracle and runner strict builds also exited 0 (2.34s and 3.97s, zero warnings/errors). The initial healthy descriptor child passed before the remaining 39 were started. Every report confirms the exact official implementation owner, own fixture owner, approved default BCL owners, unchanged expected inputs, no unmanaged requests or swallowed loader/native failure, contextual reflection inside the official ALC during the public call and restored null context afterward. The summary records 40 distinct cases and all guard predicates true. The driver and every numeric child exit are retained.

These are managed Linux observations of the verified official WindowsDesktop10.0.13 System.Xaml on .NET10.0.12 with ReadyToRun disabled. They do not certify native Windows behavior or inspect Microsoft implementation bodies/private members. The original acquisition signature warnings about unreachable revocation checks remain unchanged and qualified in the acquisition packet.

The sole converter acquisition was public TypeDescriptor.GetConverter(typeof(TypeExtension)) inside contextual reflection. It returned the official internal TypeExtensionConverter. Only its public TypeConverter APIs were called. Returned descriptors were never invoked. The ConvertFrom(own InstanceDescriptor) case intentionally exercised the public BCL conversion API with an own public NamedObject constructor; the BCL returned that own object. The oracle never called InstanceDescriptor.Invoke directly or supplied an official constructor to that ConvertFrom case.

| Public operation | Observed result |
| --- | --- |
| CanConvertTo(string), CanConvertTo(InstanceDescriptor) | true |
| CanConvertTo(null/Type/object/int) | false |
| CanConvertFrom(InstanceDescriptor) | true |
| CanConvertFrom(null/string/Type/object/int) | false |
| ConvertTo InstanceDescriptor for default/named/reset-name | public TypeExtension(Type) constructor, one null argument, IsComplete=true |
| ConvertTo InstanceDescriptor for direct/resolved/reset-type/derived | same base public TypeExtension(Type) constructor with the current Type, IsComplete=true |
| ConvertTo InstanceDescriptor null/wrong value | ArgumentException, message `'value' must be of type 'TypeExtension'.`, ParamName=null |
| ConvertTo null destination with null/wrong/valid value | ArgumentNullException, ParamName=destinationType |
| ConvertTo string | normal BCL TypeConverter fallback: extension type name, derived override result, own wrong-value ToString result, null becomes empty string |
| Own throwing ToString via ConvertTo string | exact original sentinel exception identity retained |
| ConvertTo object/int | BCL-style NotSupportedException, no ParamName |
| ConvertFrom string/Type/null | BCL-style NotSupportedException, no ParamName |
| ConvertFrom own InstanceDescriptor | own NamedObject materialized through public base conversion |

The unresolved named extension retains TypeName but its descriptor still carries null Type. No string constructor descriptor is selected, and no converter-side name resolution occurs. Prior resolution contributes exactly one real service lookup and Resolve call during state setup; descriptor/string conversion adds none. Resetting TypeName clears the descriptor argument to null, while resetting Type replaces it with the new Type. A derived extension still serializes using the base TypeExtension(Type) constructor. No state changes were observed during conversion.

The real ITypeDescriptorContext remained entirely unused in these cases: zero Instance/PropertyDescriptor/Container reads, service calls and component-changing/changed calls. Enabling a sentinel throwing GetService accessor did not throw because it was never called. This is a zero-use observation, not proof of an automatic framework serializer or provider.

The converter's custom policy can therefore stay bounded to InstanceDescriptor capability and conversion. Inherited BCL handling explains string conversion, unsupported destinations, ConvertFrom support for InstanceDescriptor, and errors from those fallback operations. Those behaviors should be retained by calling the base implementation, rather than reimplemented or described as missing custom behavior.

The earlier noncontextual TypeDescriptor result was a BCL fallback caused by discovery context and cannot support a no-converter implementation. Both original identity002 reports and all earlier class/test actors are retained unchanged. No TypeExtension/MarkupExtension/converter product edits were made for this observation task.
