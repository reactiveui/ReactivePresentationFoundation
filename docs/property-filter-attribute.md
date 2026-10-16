# PropertyFilterAttribute and PropertyFilterOptions

`PropertyFilterAttribute` carries a `PropertyFilterOptions` bit mask for a property query. It can annotate properties and methods, allows one instance per declaration, and is inherited. The type is sealed. Its public readonly `Default` field contains `All` (15). The field is a stable shared instance, but `Default.IsDefaultAttribute()` is false.

The enum is marked `[Flags]` and defines `None = 0`, `Invalid = 1`, `SetValues = 2`, `UnsetValues = 4`, `Valid = 8`, and `All = 15` (the bitwise union of the four nonzero named flags). These names describe property categories; the attribute stores the mask and does not itself run a property query.

The constructor accepts any `PropertyFilterOptions` value and stores it unchanged. This includes `None`, combinations, and unnamed values such as 16, -1, and `int.MinValue`; there is no validation or normalization. `Filter` returns the stored value. For example:

```csharp
var filter = new PropertyFilterAttribute(
    PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues);
// filter.Filter is SetValues | UnsetValues (6)
```

`Equals` compares the complete stored masks, so it is symmetric and distinct masks are unequal even when one contains the other. `GetHashCode()` is the enum value's hash code; equal masks produce equal hashes. Both methods, and `Match`, return false for null or an object of another type.

`Match` is directional: the receiver's mask must be a subset of the argument's mask. In source terms, `left.Match(right)` is true exactly when `(left.Filter & right.Filter) == left.Filter`. Thus `SetValues.Match(SetValues | UnsetValues)` is true, while the reverse call is false. `None` matches every `PropertyFilterAttribute`, because the empty mask is a subset of every mask. This behavior also applies to unnamed values as ordinary integer bit masks; for example, `-1` contains all bits and matches any value, while a smaller mask generally cannot match `-1`.

The attribute's `TypeId` is the `PropertyFilterAttribute` type. This makes equal filter attributes interchangeable in an `AttributeCollection`; a collection containing one filter can satisfy `Contains` for an equal-valued instance, while a different filter does not. In the consumer probe, a property declared with `SetValues | UnsetValues` reports 6, and the derived property's inherited attribute reports the same value.

The source files are [PropertyFilterAttribute.cs](../src/RPF.WindowsBase/ComponentModel/PropertyFilterAttribute.cs) and [PropertyFilterOptions.cs](../src/RPF.WindowsBase/ComponentModel/PropertyFilterOptions.cs). The retained source digests are recorded in [frozen-source.sha256](../validation/PropertyFilterParity/records/frozen-source.sha256).

The parity evidence and its scope are documented in [PropertyFilterParity validation](../validation/PropertyFilterParity/README.md).
