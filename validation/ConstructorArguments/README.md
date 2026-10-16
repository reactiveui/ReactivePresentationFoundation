# Constructor argument compatibility fixtures

`Admission` preserves a nullable-variable call using the exact WPF constructor parameter name and read-only getter. `Operations` uses property metadata to match a real constructor parameter, reconstructs the value through reflection, and queries TypeDescriptor and attribute inheritance. Each genuine/actual-SDK pair compiles the same physical source. `Negative` verifies compiler rejection of class targets and duplicate property metadata.

```sh
dotnet build validation/ConstructorArguments/Admission/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/ConstructorArguments/Admission/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -p:CandidateRuntimeDirectory=/absolute/products -p:RPFCompilerPath=/absolute/compiler/RPF.Xaml.Compiler.dll -warnaserror
```

Repeat for `Operations`. `Negative` must fail with CS0592 and CS0579 against both genuine WPF and the corrected SDK. These diagnostic projects retain nullable analysis and compiler warnings as errors while excluding repository documentation/analyzer rules. Product and real test builds use normal strict analyzer policy. `RPFEnableWebBrowser=false` is only a fixture build option.

Place the frozen genuine operations caller in a complete guarded RPF runtime, then use the existing real compatibility-host observer:

```sh
dotnet /absolute/DecoratorRecovery.PortableHost.dll /absolute/runtime/Operations.dll ConstructorArgumentFixture.Probe Run /absolute/new-evidence System.Xaml
```

The observer source is `validation/DecoratorRecovery/PortableHost`. Its optional final argument selects the required private implementation owner; a pure attribute consumer loads System.Xaml without loading the UI framework. The expected result is 31. Verify the recorded private System.Xaml path/hash/nondefault context. This proves RPF execution of genuine-reference-compiled source; native WPF execution is not available here.

`Measure` performs warmed getter/constructor allocation observations with escaping positive controls. Supply the candidate System.Xaml implementation directory with `CandidateRuntimeDirectory`. It records the actual loaded implementation path/hash and makes no CPU comparison. Null, empty and whitespace names are preserved by the approved RPF policy; native WPF edge-case agreement remains unverified.
