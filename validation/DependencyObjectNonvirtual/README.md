# Nonvirtual dependency-property call fixtures

`Shared/Caller.cs` is copied unchanged from the earlier frozen slot audit. `Shared/Probe.cs` adds actual ordinary and authorized-key operations, checks preserved local/current values, clears to defaults, and returns 31. `NegativeShared/Forbidden.cs` attempts four public overrides rejected by WPF. The same physical sources are built by genuine-WPF and actual-RPF-SDK projects.

The frozen genuine DLL SHA256 is `45db512604188cf3cc47a4e817d47c969e1a10cf70c7cbc289ced789214d3c11`. Its bytes are retained in ignored evidence and replayed against RPF. This proves binary admission and actual RPF behavior on Linux, not execution of native WPF.

These diagnostic fixtures reproduce the original standalone compilation policy: nullable analysis enabled, compiler warnings as errors, documentation generation and repository analyzers disabled. The product and fresh real test projects use their normal complete strict analyzer policy. This explicit fixture policy preserves the original caller source and binary. No null-forgiving operators or warning suppressions are added to the caller. Raw failed attempts caused by inheriting repository documentation/style requirements are retained in the evidence.

From the repository root, provide a coherent directory containing the six runtime assemblies and a built RPF XAML compiler:

```sh
dotnet build validation/DependencyObjectNonvirtual/Genuine/Genuine.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -warnaserror
dotnet build validation/DependencyObjectNonvirtual/SourceSdk/SourceSdk.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false -p:CandidateRuntimeDirectory=/absolute/runtime -p:RPFCompilerPath=/absolute/compiler/RPF.Xaml.Compiler.dll -warnaserror
```

Build `NegativeGenuine` and `NegativeSdk` with the same arguments; both must reject exactly four CS0506 errors after the repair. The SDK projects import the real RPF SDK props/targets; they do not use generated substitutes. Preserve a genuine DLL before testing product changes, then build and invoke `Observer`:

```sh
dotnet validation/DependencyObjectNonvirtual/Observer/bin/Release/net10.0/Observer.dll /absolute/runtime /absolute/frozen/Genuine.dll
```

Build `Measurements` with `CandidateRuntimeDirectory`, preserve its DLL/deps/runtimeconfig files, and replay the same binary over complete before/after runtime directories. The actor warms identical loops and measures constructor, ordinary/current writes, direct/resource reads, and 256-owner read batches, with preboxed values and an allocating positive control. Compare actual allocation amounts per case; an existing allocating write is not required to allocate zero. Shared-host timings are diagnostics only.

The focused real tests exercise optional hook routing, actual values, direct-base/key bypass, null/access order, frozen/clone reads, and statically typed FE/FCE/TextElement/control calls. The existing 11 migrated extension helpers and five validation helpers keep their original assertions and callback timing, including deliberately stale getter returns. Guide: [property-call extensibility](../../docs/dependency-object-call-extensibility.md).
