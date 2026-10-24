# TextEffect nullable API contract

RPF TextEffect exposed nullable reference annotations where WPF's public contract is nullable-oblivious. That difference introduced compiler diagnostics into otherwise unchanged consumers using nullable analysis with warnings treated as errors.

The same [consumer source](../AnnotationConsumer.cs) was compiled three ways on this Linux machine, targeting net10.0 with Nullable enabled and TreatWarningsAsErrors enabled:

- Actual WPF 10.0.13 reference assemblies: zero warnings/errors.
- Previous RPF: three CS8603 errors, one for each reference-property return.
- Corrected RPF: zero warnings/errors.

The WPF consumer used PresentationCore, WindowsBase and System.Xaml directly from the installed Microsoft.WindowsDesktop.App.Ref 10.0.13 package. The RPF consumer used the local PresentationCore output and its dependencies. These are compile-only API checks, not Windows runtime execution or proof of whole-application migration.

## Reference evidence and correction

The [reference metadata dump](effect238-reference-attributes.json) records no NullableAttribute/NullableContextAttribute on TextEffect's type, dependency-property fields, properties, reference accessors, constructors, clone methods or protected factory. Its PresentationCore reference SHA-256 is `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`. The [C# metadata reader](ReferenceAnnotationAudit.cs) reads the installed reference without loading Windows code.

TextEffect now declares reference types in the legacy annotation context. The directive disables annotations only; nullable warnings remain enabled. No diagnostic suppression was added. The constructor and property accessors preserve the same runtime operations and null defaults.

The new TUnit regression checks the five dependency-property fields, three properties' read/write states, three constructor reference parameters, Clone/CloneCurrentValue returns and CreateInstanceCore's return through NullabilityInfoContext. The initial test failed at Clip (`Nullable` versus expected `Unknown`); the final expanded test passes.

## Final validation

- Strict Debug net10.0 Core, PresentationFramework, Skia and affected test builds: zero warnings/errors.
- Selected PresentationFramework cases: 1971 + 331 + 19 isolated = 2321. Media: 66, including the new annotation regression. Skia: 143. **2530 passed**, zero failures/skips. Exact filters are in [test-filters.json](test-filters.json).
- Both the unchanged consumer compiled against actual WPF references and the unchanged consumer compiled against corrected RPF have zero warnings/errors; their logs and the three-error previous-RPF log are retained here.
- The text-effect C# probe passed JIT and linux-x64 Native AOT again. Publication retains three IL2104 assembly warnings. Probe source is [EffectProbe.cs](../EffectProbe.cs), SHA-256 `f86f01a0546431b3981d983792cf8161cfeca364daae78a901cce0b8e9751040`; this run's native executable SHA-256 is `5afd13d2c51dfd3f240474f7f0b8cfc3be6cc6f1cdb59f4744f12e6fe9e0a60f`.

This corrects TextEffect's compiler-facing annotation contract. Other types' nullable annotations, arbitrary custom attributes and full WPF/Native AOT parity remain subject to separate verification.
