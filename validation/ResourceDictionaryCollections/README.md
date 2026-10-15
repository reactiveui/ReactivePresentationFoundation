# Canonical merged collection caller

`Shared/PublicCalls.cs` uses ordinary WPF source with an explicit `Collection<ResourceDictionary>` getter, generic/non-generic collection mutations, lookup precedence and dynamic-resource invalidation. It has no reflective adapter, optional RPF API or platform-specific source condition.

Build the genuine WPF-reference actor on Linux with Windows targeting enabled:

```sh
dotnet build validation/ResourceDictionaryCollections/ReferenceFixture/ResourceDictionaryCollections.ReferenceFixture.csproj -c Release -warnaserror
```

Build exactly the same source against a frozen tested RPF runtime:

```sh
dotnet build validation/ResourceDictionaryCollections/PortableFixture/ResourceDictionaryCollections.PortableFixture.csproj -c Release -p:RpfRuntimeDirectory=/absolute/path/to/frozen/runtime -warnaserror
```

Run each public entry through the existing genuine compatibility host staged with its actual runtime dependencies:

```sh
dotnet /path/to/runtime/DecoratorRecovery.PortableHost.dll /path/to/runtime/ResourceDictionaryCollections.ReferenceFixture.dll ResourceDictionaryCollections.PublicCalls BaseDictionary /new/output/base
dotnet /path/to/runtime/DecoratorRecovery.PortableHost.dll /path/to/runtime/ResourceDictionaryCollections.ReferenceFixture.dll ResourceDictionaryCollections.PublicCalls CanonicalCollection /new/output/collection
dotnet /path/to/runtime/DecoratorRecovery.PortableHost.dll /path/to/runtime/ResourceDictionaryCollections.ReferenceFixture.dll ResourceDictionaryCollections.PublicCalls DynamicResourceMutation /new/output/dynamic
```

Success requires marker `31`, unchanged actor SHA256, the expected private-context RPF framework assembly and a passed observation. A process exit alone is insufficient. Genuine-reference compilation is not native Microsoft WPF runtime execution.

The preserved pre-fix RPF runtime passes `BaseDictionary` but rejects both collection entries with `MissingMethodException` for the canonical getter. An actor compiled from the same source against the old RPF getter represents the earlier RPF binary ABI and must be rebuilt after the correction; keep that historical actor distinct from the unchanged genuine WPF-reference actor.
