# ValueSerializer compatibility fixtures

`Shared` is the unchanged revision006 C# fixture frozen before implementation. `Genuine` compiles it against the Microsoft WPF reference API. `SourceSdk` compiles the same physical files with the actual RPF SDK. These are executable CLR-value/context contracts; they do not stand in for a XAML reader, writer, schema engine, or native Windows run.

The direct examples are [`validation/ValueSerializerExamples/Direct`](../../validation/ValueSerializerExamples/Direct) and [`validation/ValueSerializerExamples/Context`](../../validation/ValueSerializerExamples/Context). Run each with `dotnet run --project <directory>`.

The genuine fixture needs the public Windows desktop targeting pack. The other standalone validation projects target .NET 10. `Plugin` and `Measure` accept `WpfReferenceDirectory` pointing to that targeting pack's reference directory. The SDK fixture accepts `RpfRuntimeDirectory` containing the six actual managed RPF family assemblies and `RPFCompilerPath` pointing to the real RPF XAML compiler. No Microsoft WPF implementation assembly is executed.

- `Plugin` supplies real collectible values, type/string serializer attributes, a declared converter, and an unresolved-name case.
- `Lifetime` exercises those APIs with positive held-instance roots and a still-live idle worker. Serializer/adapter instance collection is distinct from type/assembly unloading.
- `BclPlugin` references BCL assemblies only. `BclLifetime` compares plain/reflection metadata access with the public `TypeDescriptor` paths, including refresh controls.
- `Observer` enters contextual reflection for its private load context before running `Measure`. Every expected successful discovery in the measured fixture rejects null. Allocation and CPU observations include first operation and warmed batches.
- `MetadataPe` records declaration/header/parameter/constant/custom-attribute tables only. `Checks metadata-exact` compares every property of the pinned public declaration projection without exclusions.
- `AssemblyReferences` records actual fixture assembly-reference tables and the three named markup serializer type definitions, without inspecting implementation bodies. The genuine fixture uses the WindowsBase facade; the SDK fixture resolves its dependency-object members directly to RPF.WindowsBase.
- `Evidence bcl-lifetime` compares the paired BCL control observations. Its earlier metadata mode is historical and unnecessarily excluded a return flag; use `Checks metadata-exact` for the final contract.
- `Proof` checks actual managed owner hashes, caller outcomes, test counters, allocations, examples, and scoped lifetime observations. Historical epoch counts are recorded separately when main changes.

See the [guide](../../docs/guides/value-serializers.md) and [validation record](../../docs/validation/value-serializer-foundation/README.md) for approved policies, exact inputs, results, and native-unverified limitations. Custom serializers/converters and application load contexts remain responsible for their own callback/thread/assembly-resolution policies.
