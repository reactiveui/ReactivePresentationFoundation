# Vector3D collection conversion

`System.Windows.Media.Media3D.Vector3DCollectionConverter` is a public sealed `TypeConverter`. `Vector3DCollection` advertises it through `TypeConverterAttribute`, so `TypeDescriptor.GetConverter(typeof(Vector3DCollection))` discovers it.

```csharp
var converter = TypeDescriptor.GetConverter(typeof(Vector3DCollection));
var vectors = (Vector3DCollection)converter.ConvertFromInvariantString("1,2,3 4,5,6")!;
var text = converter.ConvertToString(null, CultureInfo.InvariantCulture, vectors);
```

The converter accepts strings through `Vector3DCollection.Parse`; the supplied input culture does not change that parser's invariant numeric parsing. Conversion to string delegates to `Vector3DCollection.ToString(culture)`, including the collection's existing culture-sensitive formatting. String capabilities are added to the base converter's capabilities. Other types use the base implementation; null input to `ConvertFrom` raises its conversion exception.

The collection's existing split parser accepts repeated, leading and trailing commas by removing empty tokens. Its exact grammar compatibility with WPF remains unproven. Product tests comparing converter results with `Parse` or `ToString` establish delegation, not independent WPF behavior. Overflow-to-infinity behavior also comes from the existing numeric parser.

## Validation recorded on 2026-10-17

The [retained evidence](validation/vector3d-collection-conversion-2026-10-17/INDEX.md) records strict builds across all four target frameworks with zero warnings and errors, matching complete public declared metadata (constructor plus four overrides), and three passing actual TUnit tests against frozen product assemblies. Whole-converter coverage is 10/10 executable lines and 12/12 branches (100% each), exceeding the 98% gate. Assembly-wide coverage totals are not the converter coverage denominator.

The identical genuine-reference-compiled caller succeeded against the product actor in Availability and Run. Genuine WPF Availability and Run both failed during native initialization: `DirectWriteForwarder` could not load `api-ms-win-crt-heap-l1-1-0.dll`. Genuine availability was therefore not established; there is no executable genuine semantic oracle or native behavioral parity claim.

The converter retains the current project MIT header and attribution for portions adapted from dotnet/wpf v10.0.0. Its referenced upstream license remains at `validation/Int32CollectionConversionParityV287/Guidance/LICENSE.TXT`.
