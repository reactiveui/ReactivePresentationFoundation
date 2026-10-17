# Vector3D conversion

`System.Windows.Media.Media3D.Vector3DConverter` is a public sealed `TypeConverter`. `Vector3D` advertises it with `TypeConverterAttribute`, so `TypeDescriptor.GetConverter(typeof(Vector3D))` discovers the converter.

```csharp
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media.Media3D;

var converter = TypeDescriptor.GetConverter(typeof(Vector3D));
var vector = (Vector3D)converter.ConvertFromInvariantString("1,2,3")!;
var text = converter.ConvertToString(null, CultureInfo.InvariantCulture, vector);
```

String input delegates to `Vector3D.Parse`. The converter does not use the supplied culture to parse the string; parsing follows the existing `Vector3D.Parse` implementation. String output delegates to `Vector3D.ToString(culture)`, including its culture-sensitive formatting. The converter adds string support to the base converter's capabilities and delegates other types to `TypeConverter`. A null `ConvertFrom` value throws the base conversion exception. The converter remains sealed.

These checks establish converter delegation and compatibility for the exercised inputs. They do not independently establish the complete `Vector3D.Parse` grammar or certify every parsing edge case.

## Validation recorded on 2026-10-17

The [retained evidence capsule](validation/vector3d-conversion-2026-10-17/INDEX.md) records serial strict builds for net8.0, net9.0, net10.0 and net11.0, each with zero warnings and errors. An initial net8.0 build had four style analyzer errors; the source was corrected and the subsequent four framework builds passed without waivers. The capsule also records successful metadata, genuine caller and caller-host harness builds, three passing focused TUnit tests, and whole-converter coverage of 10/10 executable lines and 12/12 branches (100% for both).

The complete declared public metadata comparison against the .NET 10 reference passed across five rows, including effective nullability. A positive control with whitespace-only changes passed semantic comparison. Negative controls changing the converter type name, type flags, or a parameter were each rejected. The same frozen genuine-reference-compiled caller completed product Availability and Run with exit code 0. Both genuine runtime attempts exited 1 during native initialization because `DirectWriteForwarder` could not load `api-ms-win-crt-heap-l1-1-0.dll`; genuine availability is unestablished, so there is no genuine runtime behavior comparison or golden result.

The actor binaries are not duplicated in the capsule. Their before hashes, after-execution verification, caller hashes, raw compressed coverage report and machine-readable receipts are retained.
