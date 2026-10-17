# Vector collection

`System.Windows.Media.VectorCollection` is a sealed `Freezable` collection of two-dimensional `Vector` values. It implements generic and non-generic list interfaces and exposes a nested value-type enumerator. `VectorCollectionConverter` and `System.Windows.Media.Converters.VectorCollectionValueSerializer` provide text conversion and serialization.

```csharp
var vectors = VectorCollection.Parse("1,2 3,4");
vectors.Add(new Vector(5, 6));
var independentCopy = vectors.Clone();
var text = vectors.ToString(CultureInfo.InvariantCulture);
vectors.Freeze();
```

`Parse(null)` produces an empty collection. Parsing uses invariant numeric syntax and requires complete coordinate pairs; incomplete pairs raise `InvalidOperationException`. Leading, trailing, and repeated commas are rejected. Formatting uses the supplied culture, including its numeric list separator. The type converter delegates string input to `Parse` and string output to collection formatting; the value serializer uses invariant formatting. Both are discoverable through the collection's attributes.

Mutable collections follow `Freezable` thread affinity. Freezing permits shared reads and prevents mutation. Clones own separate collection storage. Mutations invalidate enumerator movement; `Current` caches its last value, while access before the first item or after enumeration ends raises `InvalidOperationException`. Non-generic `IList` operations validate value types, and collection notification behavior is covered by focused product tests.

The [dated evidence dossier](validation/vector-collection-2026-10-17/README.md) records complete public/protected semantic metadata matching for the three types and nested enumerator, four strict target-framework builds, and three passing TUnit tests. Whole-file coverage of the three new product files reached 189/189 executable lines and 76/76 branches. Coverage measures exercised product code; it does not establish every native WPF behavior.

The unchanged genuine-reference-compiled caller succeeded against the frozen product actor. Genuine WPF execution remains **HOLD** on Linux because `DirectWriteForwarder` could not load `api-ms-win-crt-heap-l1-1-0.dll`. No genuine runtime goldens were obtained. The implementation and source-guided assertions use retained official dotnet/wpf v10.0.0 guidance and its license.
