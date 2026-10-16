# TemplatedParent compatibility callers

`Shared/Calls.cs` is the unchanged genuine-WPF source returning TemplatedParent as DependencyObject from FrameworkElement and Control. `Shared/Probe.cs` is an ordinary nullable-result control, shared by the genuine and actual-source-SDK projects. Before repair, the former source compiles against genuine WPF but has two CS8603 diagnostics against RPF; the genuine compiled Probe also exposes the incompatible CLR getter return. The SDK Probe-only control uses `-p:ControlOnly=true` and remains healthy.

These diagnostic libraries enable nullable analysis and warnings-as-errors while disabling documentation generation and analyzers. Product and normal test builds retain the repository's strict analyzer policy. The SDK project imports the actual repository SDK and requires an explicit `ProductDirectory` containing the six canonical managed implementation DLLs; its default repository root works from this directory layout. Supply `RPFCompilerPath` pointing to the real built RPF.Xaml.Compiler.dll. It records the compiler-selected references under obj.

```sh
dotnet build validation/TemplatedParent/Genuine/Genuine.csproj -c Release
dotnet build validation/TemplatedParent/SourceSdk/SourceSdk.csproj -c Release \
  -p:ProductDirectory=/absolute/path/to/products \
  -p:RPFCompilerPath=/absolute/path/to/RPF.Xaml.Compiler.dll
```

The RPF-only Operational project preserves the original template-owner checks and adds a held-owner collection control, retained binding part, finite background-thread join, and paired allocation observations. Build it with `ProductDirectory`, stage its three output files over a guarded complete managed runtime using independent actor copies, and run through dotnet. Its public getter is obtained once as an ABI-neutral reflection delegate so the same frozen actor can run before and after the public CLR return change. It uses existing RPF Factory/SetBinding extensions and is not a genuine WPF-source fixture. Native WPF getter threading, nonvisual/FCE template origins and Windows/macOS runtime behavior remain separate validation work.
