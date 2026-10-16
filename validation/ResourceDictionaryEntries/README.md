# ResourceDictionary collection callers

`Shared/PublicCalls.cs` and `NullableShared/NullableCalls.cs` are identical to the frozen historical caller sources and to the current admission sources. Genuine projects use pinned public WPF reference assemblies; SourceSdk projects import the actual portable RPF SDK. These are ordinary caller compilations with nullable warnings as errors, without the repository's product analyzers.

Run genuine compilation with `dotnet build Genuine/Genuine.csproj -c Release`, and likewise `NullableGenuine`. For the actual SDK, bind both `RpfRuntimeDirectory` and `CandidateRuntimeDirectory` to a frozen coherent 18-product directory and `RPFCompilerPath` to the full tested compiler DLL. For example:

```sh
dotnet build SourceSdk/SourceSdk.csproj -c Release \
  -p:RpfRuntimeDirectory=/absolute/frozen/products \
  -p:CandidateRuntimeDirectory=/absolute/frozen/products \
  -p:RPFCompilerPath=/absolute/repository/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll
```

Use the same command for `NullableSourceSdk`. Projects record resolved references and backend/runtime/compiler selection under `obj`. No Browser flag is needed: these callers are libraries.

Execute the genuine binary beside the exact frozen products through the existing `validation/DecoratorRecovery/PortableHost` with entry type `ResourceDictionaryEntryCalls`. `BaseLookup` is a healthy control; `CanonicalDictionary`, `CanonicalRemove`, `CanonicalEnumeration` and `RawHooksAndRemovalRefresh` exercise the repaired contracts. Record loaded private owners and hashes, not just returned markers. Nullable forwarding methods include invalid runtime inputs and are compile-only.

`Measure(string)` supports construction, lookup, keys, values, enumeration, typed copy, contains, removal and an escaping allocation control. Unsupported before signatures must be recorded as unavailable, not zero allocation. Preserve identical actor bytes for later before/after runs; no native WPF performance claim follows from RPF-only measurements.

The current implementation has a strict library build, fresh strict Presentation actor and 2,215 passing tests over the published layout foundation. Twelve selected callable contracts match; the pre-existing `Item` property-index reflection nullability discrepancy remains explicit in the [guide](../../docs/resource-dictionary-entry-contracts.md).

`Metadata` reads only public reference metadata and own product metadata. It retains raw nullable compiler carriers separately from effective NRT and semantic attributes, and reports the six selected properties without filtering the known mismatch. Supply public WPF references, .NET references, frozen candidate products and a new output path. `RuntimeNullability` builds a plain diagnostic library with `-p:RpfRuntimeDirectory=/absolute/frozen/products`; run its `ReflectionObservation` entry through `Observer` to check actual runtime property/accessor views and private owner hashes. It is not an actual SDK admission fixture.

`Observer` accepts runtime directory, fixture DLL, method, new JSON output and either a measurement name or `-`. It returns distinct nonzero exits for exceptions, missing private ownership or a failed integer marker. `Proof` parses a complete TRX and every UnitTestResult outcome; pass triples of TRX path, expected count and persisted exit-file path. These are C# tools. The current evidence preserves the original observed actor identities separately from portable reproduction projects and historical receipt epochs.
