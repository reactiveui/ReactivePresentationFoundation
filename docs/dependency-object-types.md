# Dependency-object type descriptors

RPF supplies the canonical `System.Windows.DependencyObjectType` API, the
`DependencyObject.DependencyObjectType` getter, and the dependency-object and
descriptor overloads of `DependencyProperty.GetMetadata`. Existing WPF source
can use these members without migration:

```csharp
DependencyObject owner = new MyControl();
DependencyObjectType type = owner.DependencyObjectType;
PropertyMetadata metadata = MyControl.ValueProperty.GetMetadata(type);
```

The descriptor identifies the actual runtime CLR type. Repeated and concurrent
requests return the same descriptor while its CLR type is alive. `BaseType`
follows the dependency-object inheritance chain and is null at
`DependencyObject`. `IsSubclassOf` excludes the same type, while
`IsInstanceOfType` includes derived instances. Null comparison operands return
false. `FromSystemType` rejects null and types outside that hierarchy.

Descriptors have unique, zero-based process-local identifiers. Their numeric
values depend on which types the application requests; do not persist an `Id`
or expect it to equal an identifier from another process or WPF runtime.
`GetHashCode` returns the descriptor identifier. The public type remains
nonsealed, as in WPF, and has no public or protected constructor.

All three metadata overloads resolve the closest registered owner metadata.
An owner added through `AddOwner`, a derived `OverrideMetadata`, and authorized
read-only property overrides use the same existing registration and cache
invalidation paths. Looking up metadata or an object's immutable CLR type does
not introduce a dispatcher-affinity check. Reading or changing the object's
property values retains its existing dispatcher requirements.

The descriptor cache uses weak CLR-type keys. Looking up an unregistered
collectible derived type also avoids the existing strong resolved-metadata
cache, including constructed generic types with collectible type arguments.
Explicit `AddOwner` or `OverrideMetadata` registrations continue to retain
their registered owner and metadata; this feature does not unload those
registrations.

## Validation and allocation measurements

The [public-reference caller](../validation/DependencyObjectTypes/ReferenceFixture/PublicCalls.cs)
is compiled against Microsoft's public WPF reference assemblies. Its unchanged
DLL fails against the frozen previous RPF products with missing-type or
missing-method exceptions, then executes actual identity, hierarchy and owner
metadata operations successfully against the new products. The
[portable C# host](../validation/DependencyObjectTypes/Host/Program.cs) loads the
RPF facade and products in a separate assembly-load context; its runtime needs
only `Microsoft.NETCore.App`.

```sh
dotnet build validation/DependencyObjectTypes/ReferenceFixture -c Release
dotnet build validation/DependencyObjectTypes/Host -c Release
dotnet validation/DependencyObjectTypes/Host/bin/Release/net10.0/DependencyObjectTypes.Host.dll \
  /absolute/path/to/rpf-runtime \
  validation/DependencyObjectTypes/ReferenceFixture/bin/Release/net10.0-windows/DependencyObjectTypes.ReferenceFixture.dll
```

The runtime directory must contain the matching RPF `WindowsBase` facade,
`RPF.WindowsBase`, `RPF.Core` and their runtime dependencies. Reference assemblies
are compile inputs, not an executable WPF runtime.

The same caller measures 8,192 warmed operations per case. Ordinary
`DependencyObject` construction remains 120 bytes per operation. Existing
property reads and `GetMetadata(Type)` remain allocation-free in this actor.
The new descriptor lookup, instance getter and both metadata overloads also
allocate zero bytes per warmed operation. No field is added to each dependency
object. Elapsed ticks are diagnostic observations from a shared Linux host,
not evidence of a native-WPF speed comparison.

Focused tests additionally exercise concurrent descriptor creation, canonical
public inheritance rules, invalid arguments, foreign-thread metadata reads,
read-only owner metadata, and release of direct and constructed-generic
collectible types. This is a foundation feature, not certification of all
property-system behavior. Windows and macOS runtime verification remains
outstanding. [Recorded evidence](validation/dependency-object-types/README.md)
identifies the frozen caller and actual before/after runs.
