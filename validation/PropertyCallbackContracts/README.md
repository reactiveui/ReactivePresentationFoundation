# Property callback source compatibility

Both projects compile the same physical `Shared/Caller.cs` file with nullable
warnings treated as errors. It uses ordinary WPF method groups, callback-result
unboxing, canonical named arguments and an oblivious dependency-object argument.
There are no adapters, null-forgiving operators or disabled application warnings.

```sh
dotnet build validation/PropertyCallbackContracts/Genuine/PropertyCallbacks.Genuine.csproj -c Release -warnaserror
dotnet build validation/PropertyCallbackContracts/SourceSdk/PropertyCallbacks.SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/coherent-products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

The genuine project uses Microsoft's public WPF reference pack for compilation
only. The second project imports the actual portable RPF SDK. Its explicit local
product references isolate this API contract from package delivery; they must be
one coherent six-family build.

On the frozen baseline, the genuine project builds and the RPF SDK reports six
callback-related errors: canonical parameter-name rejection, a method-group
nullable mismatch, two nullable-result unboxing errors, and a nullable input
error. The corrected SDK builds the same source with zero warnings or errors.
The genuine binary returns marker `31` on both RPF runtimes. This repair changes
source contracts, not an existing callback execution failure.

Runtime replay uses the repository's portable compatibility host to resolve WPF
assembly identities to actual private RPF products. Microsoft reference
assemblies are never executed. Existing WindowsBase and presentation regression
suites separately exercise coercion, change callbacks, inheritance and failure
handling. No microbenchmark is needed for delegate annotation/name changes that
add no execution logic or state.
