# Layout entrypoint compatibility probes

These C# callers compile the same physical sources against the public Microsoft reference API or the RPF SDK. They exercise ordinary FrameworkElement protected overrides, named public arguments, resource refresh/cache/collapse, exception recovery and dispatcher rejection. Reflection over RPF resource fields is explicitly diagnostic; it does not infer native WPF behavior.

Build `Genuine/Calls.csproj` with a Windows Desktop reference pack available. Build the portable counterpart against a coherent RPF runtime directory and the real RPF XAML compiler:

```sh
dotnet build validation/LayoutFoundation/SourceSdk/Calls.csproj -c Release \
  -p:RpfRepositoryRoot=/absolute/repository \
  -p:RpfRuntimeDirectory=/absolute/runtime \
  -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

`LayoutAdmission.Caller` exposes nine parameterless methods returning marker 31: `Control`, `MeasureArrange`, `CachedResourceMeasure`, `CollapsedResourceMeasure`, `ValidArrangeOnly`, `InvalidArrange`, `FailureRecovery`, `ForeignThreadFresh` and `ForeignThreadDirty`. Use the existing `validation/DecoratorRecovery/PortableHost` with the fixture staged inside its private runtime directory. The SourceSdk project disables the browser package explicitly.

`NegativeGenuine` and `NegativeSourceSdk` include the same `Negative/Calls.cs`. They must reject both public method overrides with CS0506. An older RPF build accepted the SDK caller; its retained binary remains loadable on the tested CLR after correction. This is an observation of an unsupported WPF extension, not a guarantee that invalid override binaries must fail loading.

`Supplement` adds six cold/warm allocation workloads, canonical Control override counters, the causal public foreign-subscription observation and optional retained-invalid-binary classification. Use the existing C# `validation/ValueSerialization/Observer` against an isolated runtime; its arguments are runtime directory, fixture path, method and optional string argument. `Measure` accepts `element-construction`, `cached-measure`, `invalid-measure`, `cached-arrange`, `invalid-arrange` and `allocation-control`. `ForeignSubscriptionEffect` must record zero resource reads on the unrelated owner-thread resource event after a rejected foreign request, then successful owner recovery. `ControlOverrides` deliberately records the separately deferred Control/Core dispatch issue.

`Metadata` reads declarations only with MetadataLoadContext. Arguments are public WPF reference directory, .NET reference directory, candidate runtime directory and new output JSON path. It reports every selected position, including the protected Core differences deferred from this feature. No Microsoft implementation bodies are inspected.

The published evidence summary pins the original binaries, source/product epochs, actual exits and ignored raw reports. The complete normal Presentation test suite includes thirteen new permanent cases, including live idle-thread collection with a held-root positive control. Native WPF ordering and Windows/macOS execution remain unverified in this Linux run.
