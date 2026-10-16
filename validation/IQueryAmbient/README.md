# IQueryAmbient compatibility fixtures

`Forwarding` preserves the exact nullable-variable caller that genuine WPF accepts. `Implementations` preserves ordinary, explicit and nullable-accepting user implementations plus an actual FrameworkElement consumer. `Operations` exercises a real derived element's local/merged resource transitions and custom implementations through the compatibility host.

Each genuine/candidate pair uses the same physical source. The candidate projects import the real RPF SDK props/targets. Supply `CandidateRuntimeDirectory` with six coherent RPF assemblies and `RPFCompilerPath` with the actual built RPF XAML compiler. Diagnostic fixtures retain nullable analysis and compiler warnings as errors; repository documentation/analyzer checks are intentionally excluded so ordinary WPF caller source is unchanged. Product and real test builds use normal strict analyzer policies. `RPFEnableWebBrowser=false` is only a fixture build option.

```sh
dotnet build validation/IQueryAmbient/Forwarding/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/IQueryAmbient/Forwarding/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -p:CandidateRuntimeDirectory=/absolute/runtime -p:RPFCompilerPath=/absolute/compiler/RPF.Xaml.Compiler.dll -warnaserror
```

Repeat for `Implementations` and `Operations`. The forwarding caller must compile without null-forgiving operators or warning suppressions. Freeze genuine caller bytes before implementation validation; `IQueryAmbientFixture.Probe.Run` returns 31 when invoked through the real `WpfCompatibilityHost` over the pinned RPF runtime. This demonstrates RPF execution of genuine-reference-compiled source, not native WPF execution. Null, thread and ambient-inheritance policies are not inferred solely from nullable metadata; existing FE behavior is retained.
