# DependencyObject nullable call fixture

`Genuine` and `SourceSdk` compile the same physical `Shared/NullableCalls.cs` with nullable analysis and warnings-as-errors. The source includes an ordinary integer dependency-property wrapper, object-return forwarding, nullable identifiers/keys, nullable assigned values, a literal-null compile-only call, and statically bound calls through DependencyObject, FrameworkElement, FrameworkContentElement, Freezable, TextElement, Button, TextBlock and Run. Descriptor, IsSealed, local enumeration and the protected serialization hook are unchanged controls.

```sh
dotnet build validation/DependencyObjectNullableCalls/Genuine -c Release -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build validation/DependencyObjectNullableCalls/SourceSdk -c Release -m:1 -nr:false -p:UseSharedCompilation=false -p:CandidateRuntimeDirectory=/absolute/path/to/products
```

`SourceSdk` imports the repository's actual RPF SDK props and targets and supplies its six managed products explicitly. It does not replace the SDK with plain framework references. Set `RPFCompilerPath` if the repository compiler is not built; this fixture contains no XAML and does not execute the XAML compiler.

`Observe()` uses valid non-null identifiers with real runtime targets. The nullable-forwarding and literal-null methods are admission probes, not assertions that null identifiers are valid runtime inputs. `Observer` loads the frozen genuine-compiled caller into a private assembly-load context with the supplied RPF closure, avoiding the operating system's WindowsBase stub:

```sh
dotnet run --project validation/DependencyObjectNullableCalls/Observer -- /absolute/path/to/products /absolute/path/to/Genuine.dll
```

The caller remains strict. Observer and metadata/source-inspection utilities are diagnostic tools; their analyzer policy is separate from the caller gate. The receipt records exact source/product identities, resolved genuine reference paths and the bounded Linux runtime results.
