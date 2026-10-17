# Media3D value serializers

Seven public `ValueSerializer` classes in `System.Windows.Media.Media3D.Converters` provide scalar text conversion. Each corresponding struct has a `ValueSerializerAttribute`, so `ValueSerializer.GetSerializerFor(typeof(Point3D))` and property descriptor discovery select its serializer.

| Value type | Serializer | Text example |
| --- | --- | --- |
| `Matrix3D` | `Matrix3DValueSerializer` | `Identity`, or 16 comma-separated components |
| `Point3D` | `Point3DValueSerializer` | `1.5,2,3` |
| `Point4D` | `Point4DValueSerializer` | `1.5,2,3,4` |
| `Quaternion` | `QuaternionValueSerializer` | `Identity`, or `1.5,2,3,4` |
| `Rect3D` | `Rect3DValueSerializer` | `Empty`, or `1.5,2,3,4,5,6` |
| `Size3D` | `Size3DValueSerializer` | `Empty`, or `1.5,2,3` |
| `Vector3D` | `Vector3DValueSerializer` | `1.5,2,3` |

```csharp
using System.Windows.Markup;
using System.Windows.Media.Media3D;

var serializer = ValueSerializer.GetSerializerFor(typeof(Point3D));
var point = (Point3D)serializer.ConvertFromString("1.5,2,3", null);
var text = serializer.ConvertToString(point, null); // "1.5,2,3"
```

`CanConvertFromString` returns true even for null or malformed text; it advertises the supported conversion direction, without validating input. `ConvertFromString` delegates non-null text to the existing struct's strict invariant `Parse` method. Null uses base `ValueSerializer` behavior and throws `NotSupportedException`. `CanConvertToString` accepts the corresponding boxed struct; null and other types return false. `ConvertToString` formats that struct with `en-US`, independently of the ambient culture, and delegates unsupported values to the base implementation. Parsing can throw `FormatException`; size and extent constraints remain those of the existing structs.

Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` is the declaration authority. Full declared public/protected metadata for all seven serializer classes matches the genuine reference exactly, including effective nullability. Each raw comparison includes scalar-leaf mutation rejection controls. Upstream dotnet/wpf v10.0.0 source is retained as implementation guidance with its MIT license.

The focused test runs an unchanged caller compiled against genuine reference assemblies against the product actor on actual .NET 10.0.13. Its single test exercises all seven serializers, null and wrong-type paths, malformed and special text, contexts, discovery through types and properties, and four ambient cultures. The child exited 0. Whole-file coverage of the seven serializer implementations is 42/42 executable lines and 28/28 branches (100% each), passing the separate 98% gates. The seven discovery attributes have no executable coverage denominator. These percentages describe this bounded file cohort, not PresentationCore or the geometry engine.

The final strict product builds passed for net8.0, net9.0, net10.0 and net11.0 with zero warnings and errors. The separate V944 metadata comparison also passed for all seven serializer declarations and their seven struct discovery attributes; formatting-only changes were accepted and flags, parameter, nullability, discovery, method and nested-type mutations were rejected. Six module DLL/PDB identities and all 1,001 PDB source documents were verified against the retained producer snapshot. The final PresentationCore DLL and PDB are byte-identical to the focused-test actor. This identifies the tested producer snapshot; subsequent repository build/SDK changes are not claimed to be that exact source snapshot. This addition supplies serializer classes and discovery attributes; it does not introduce a geometry engine or native rendering backend. The genuine reference-compiled caller establishes product behavior, not behavioral equivalence to an executed Windows WPF runtime. No Windows runtime oracle is claimed.

The [evidence dossier](validation/media3d-value-serializers-2026-10-17/README.md) links the compact raw capsule, source, reproduction instructions, identity hashes and limits.
