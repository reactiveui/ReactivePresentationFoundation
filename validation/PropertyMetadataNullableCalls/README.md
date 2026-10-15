# Metadata nullable-call fixture

`Genuine` and `SourceSdk` link the same physical `Shared/MetadataCalls.cs`. Both enable nullable analysis and warnings-as-errors. SourceSdk imports the actual repository RPF SDK props and targets and receives its six managed runtime products explicitly.

```sh
dotnet build validation/PropertyMetadataNullableCalls/Genuine -c Release -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build validation/PropertyMetadataNullableCalls/SourceSdk -c Release -m:1 -nr:false -p:UseSharedCompilation=false -p:CandidateRuntimeDirectory=/absolute/path/to/products -p:RpfRuntimeDirectory=/absolute/path/to/products
```

The source returns known assigned integer defaults and non-null change/coercion callbacks through PropertyMetadata, UIPropertyMetadata and FrameworkPropertyMetadata. A derived helper also tests source admission for nullable forwarding to the existing protected Merge hook; it does not invoke that helper with invalid null arguments. The caller has no null-forgiving operators or warning suppression.

Bind both explicit candidate references and SDK runtime selection to the same complete product directory. The diagnostic Observer loads the frozen genuine-compiled caller with the supplied RPF closure, avoiding the operating system's WindowsBase stub. It checks all three defaults and all six actual returned callbacks, invoking each coercer with a real DependencyObject and value:

```sh
dotnet run --project validation/PropertyMetadataNullableCalls/Observer -- /absolute/path/to/products /absolute/path/to/Genuine.dll
```

Observer is a small diagnostic tool with a separate analyzer policy. The genuine and actual SDK caller gates retain analyzers. The fixture contains no XAML and does not execute the XAML compiler; `RPFCompilerPath` may point at an existing compiler product if the default path is absent.
