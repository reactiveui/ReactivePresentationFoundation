# Dependency-property identity and type checks

RPF implements the WPF `DependencyProperty.GlobalIndex`, `IsValidType(object)`,
`GetHashCode()` and `ToString()` declarations. Existing WPF source can use these
members without changing its calls.

`ValidateValueCallback` also preserves WPF's nullable-oblivious input contract.
Existing callbacks that unbox `value` compile unchanged with nullable warnings
treated as errors. This corrects a generated RPF annotation that rejected the
unchanged genuine-reference example; runtime validation and null handling are
unchanged. `IsValidType` and `ToString` likewise match the reference annotations.

`GlobalIndex` identifies a registered property within the loaded property system.
Adding an owner or overriding metadata preserves that identity. Concurrent
registrations receive different identifiers, and an identifier is never reused
after its property is collected. Registration assigns the identifier before
metadata callbacks run, including callbacks that register another property.
Failed registration can leave a gap. Do not persist an index or hash across
application runs, or treat it as a registration count.

`IsValidType(value)` checks CLR assignment compatibility only. It accepts derived
reference types, implemented interfaces and boxed nullable values. Null is
accepted for reference and nullable types. An enum value has the correct type
even when it has no named enum constant; an integer does not become that enum.
The method never calls `ValidateValueCallback`. Use `IsValidValue(value)` to
apply the registered validator as well. Wrong types bypass that callback, and
exceptions raised by the callback continue to propagate.

```csharp
var property = DependencyProperty.Register(
    "Progress", typeof(int), typeof(DependencyObject),
    new PropertyMetadata(0), value => (int)value >= 0);

bool compatible = property.IsValidType(-1); // true: an int
bool accepted = property.IsValidValue(-1);  // false: validator rejects it
```

RPF returns `Name` from `ToString()` and `GlobalIndex` from `GetHashCode()`.
Equality retains reference identity. These diagnostic choices satisfy the
documented string/hash contracts; exact numeric hashes, index sequences and
string formatting have not been compared with native WPF on Windows.
`UnsetValue` remains a sentinel in the property system: a type-only query for an
`object` property accepts its CLR type, as the existing `IsValidValue` behavior
does. Sentinel handling by property writes is outside this slice and has not
been changed or certified against native WPF.

The identifier uses one integer field per registered property, with an observed
8-byte allocation increase after object alignment on Linux x64. It adds no
field to `DependencyObject`. A bounded atomic reservation avoids an additional
global lock, per-lookup allocation or strong property registry. Exhaustion fails
explicitly rather than reusing an identity.

## Verification and measurements

The C# [reference fixture](../validation/DependencyPropertyIdentity/Genuine/IdentityCalls.cs)
is compiled against genuine Microsoft WPF public reference assemblies. The same
frozen DLL is run before and after the change through the C#
[private-context observer](../validation/DependencyPropertyIdentity/Observer/Program.cs).
The baseline reports missing `GlobalIndex` and `IsValidType`; the updated runtime
passes both callers, owner/metadata identity checks and diagnostic checks. Its
existing property read/write and value-validation control continues to pass.
The selected public metadata declarations match the reference exactly,
including inherited override slots and parameter names.

The same 4,096-iteration actor measures these allocations on Linux x64:

| Operation | Before | After |
| --- | ---: | ---: |
| `DependencyObject` construction | 120 B | 120 B |
| Warm `GetValue` | 0 B | 0 B |
| Warm `IsValidValue` | 0 B | 0 B |
| Registration, including name, metadata and inventory growth | 1,071.029 B | 1,079.029 B |
| Warm `IsValidType` | unavailable | 0 B |
| Warm `GlobalIndex` | unavailable | 0 B |
| Warm hash and string representation | 0 B | 0 B |

Elapsed times are retained as observations under a shared Linux host; they are
not a claim of native WPF performance or a stable throughput comparison.
Windows and macOS execution remains to be verified. These additions do not
establish full dependency-property or WPF parity.

See the [validation records](validation/dependency-property-identities/README.md)
for product/actor guards, failures retained during observer setup and test results.

The current integration includes all preceding foundation changes and an actual
RPF SDK build of the same physical reference-fixture source. Its separate
[integration record](validation/dependency-property-identities/root/README.md)
distinguishes current results from the historical isolated worker measurements.

To build the fixture and observer with the .NET 10 SDK or later:

```sh
dotnet build validation/DependencyPropertyIdentity/Genuine/Identity.ReferenceFixture.csproj -c Release
dotnet build validation/DependencyPropertyIdentity/Observer/Identity.Observer.csproj -c Release
dotnet run --project validation/DependencyPropertyIdentity/Observer/Identity.Observer.csproj -c Release -- /path/to/rpf-runtime /path/to/Identity.ReferenceFixture.dll TypeOnly
```

The runtime directory must contain a coherent RPF `WindowsBase.dll` facade,
`RPF.WindowsBase.dll`, `RPF.Core.dll` and their managed dependencies. The observer
loads that directory in a private assembly context so the host's empty
`WindowsBase` facade cannot substitute for the tested product.
