# Frozen original caller replay

Use the absolute .NET host `/workspace/toolchains/dotnet/dotnet` and the private fixture host
`/dev/shm/rpf-content-control-admission/fixtures/Host/bin/Release/net10.0/Host.dll`.

Baseline runtime: `/dev/shm/rpf-headered-items-implementation/current499/runtime`.
Pass a NEW after runtime later; never rebuild these caller outputs or old producer directories.

Host arguments (same for every entry):

```
<dotnet> <Host.dll> <runtime-directory> <absolute-actor.dll> unused <type> <method>
```

- Genuine: `callers/Genuine/bin/Release/net10.0-windows/HeaderedContentLayout.Genuine.dll`
- Actual repository SDK: `callers/SourceSdk/bin/Release/net10.0/HeaderedContentLayout.SourceSdk.dll`
- Both type `HeaderedContentLayoutCalls`, methods `Control`, `ContentForward`, `HeaderedOverrides`, `HeaderedWithoutHeader`, `HeaderedForward`, `EmptyTemplateOverride`, `PortableGeometry`, `Observe`.
- Original finite journal: `callers/Journal/bin/Release/net10.0/HeaderedContentLayout.Journal.dll`, type `HeaderedContentBeforeCalls`, method `Run`.
- Stage-only supplement: `callers/Journal002/bin/Release/net10.0/HeaderedContentLayout.Journal002.dll`, type `HeaderedContentBeforeSupplementCalls`, method `Run`.
- Fixed allocation actor: `callers/Measure/bin/Release/net10.0/HeaderedContentLayout.Measure.dll`, type `HeaderedContentMeasureCalls`, method `Run`.

All relative paths above use `/dev/shm/rpf-headered-content-before`. `records/actors-final.sha256` pins all15 DLL/PDB/deps files. Marker31→exit0; marker0→exit1; actual exception→exit2. Journal001 currently returns0 because its one uncaught row is explicitly classified in the report. Journal002 catches/records the existing errors and returns31; that is diagnostic completion, not repaired product behavior.

Tiny build commands used the normal CLI, lane2 `flock --close`, Release, `-m:1 -nr:false -p:UseSharedCompilation=false`; no product/project-reference/native build. Genuine uses public UseWPF/EnableWindowsTargeting/net10-windows. The actual SDK project uses unchanged imports with `RpfRepositoryRoot=/dev/shm/rpf-headered-content-before/repo`, `RpfRuntimeDirectory=/dev/shm/rpf-headered-items-implementation/current499/products`, and explicit `RPFCompilerPath=/dev/shm/rpf-resources-initialization-final/repository/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll` (25dc); SDK002 forced `--no-incremental`. The SDK compiler is .NET11RC while the fixed compatibility execution host chooses .NET10.0.12; both qualifications are explicit.

Inspect the existing own-PE base-call reader using:
`<dotnet> /workspace/rpf-api-workers/control-layout-dispatch/artifacts/control-layout-dispatch-admission/Host/bin/Release/net11.0/Host.dll metadata <actor.dll>`.
It reads only the caller MemberRef table, not Microsoft implementation IL.

The independent baseline classifier is `proof/check-before.sh`, which verifies the expected three real failures, five controls, paired raw observations, private owner flags, exact runtime/Corelib, own base-call owners, existing journal error,32 cost rows and foreign controls. It has no claim to native default geometry/selection ordering or a future after classifier.
