# Viewport admission on the published menu foundation

This record composes the immutable 48-path managed forward-progress stage and its 25-path cleanup-annotation supplement on published parent `cb8a52c2999372ba3924f997b80928fead7bf341`. All 48 original root guards match this parent: seven existing originals and 41 required absences. All 25 intermediate supplement guards also match the original stage's proposed content or required absence. The two stages overlap at four paths and produce 69 unique paths. The four product and five fixture source paths exactly match their final frozen source hashes; no source reconciliation or additional product change was needed.

The parent includes published Header, resources, metadata, Name, alignment and Menu work. Its resource, header, alignment, menu and inventory documentation remains intact. Only a new viewport paragraph is inserted in the current root README; the native viewport guide's progress paragraph is updated to distinguish the historical 32-case evidence, four cleanup cases and this current 36-case gate. No compatibility inventory or ledger row changes. The [publication mapping](publication-mapping.json) archives fourteen attributes/TRX evidence files with `.txt` suffixes and byte-identical hashes; original embedded paths retain their historical meaning. No active attributes policy is added. Including this mapping and the current receipt, the prepared publication contains 92 root candidate paths.

## Fresh coherent dependency gate

The old isolated runtime cannot establish this parent gate. Five build inputs differ from the old source tree: the current event schema, `Animatable`, `UIPropertyMetadata`, `DependencyProperty` and `PropertyMetadata`. The latter changes include the genuine `UnsetValue` field contract. The sparse admission clone rebuilds its entire managed project-reference chain from the current source: Core, WindowsBase, System.Xaml, PresentationCore, Viewport adapter and test fixture. No older product assembly, native module or runtime bundle is copied or linked into this gate.

The fresh Release build uses SDK `11.0.100-rc.2.26504.105`, targets .NET 10, retains the normal warnings-as-errors/analyzers, and passes with zero warnings/errors. One sequential compiler slot uses a 512 MiB heap cap. The actual adapter SHA256 is `9b6ae2afb071634872b8094d8655b5bfdd6af513a9d8029e69fe9e49aa3ba023`; the fixture SHA256 is `1276e220cbf5b229f9722f318d3b5355f5ee486e758d3f9d384da2f564c1cd8c`. The [coherent-dependency ledger](records/coherent-dependencies.json) verifies that each of the five own project outputs is byte-identical to its copy in the test runtime closure.

The [fresh full run](records/current-full-runtime.log) passes 36/36 with zero failures/skips, covering all original 32 adapter cases plus the four combined operation/retirement/diagnostic-access cases. Its 328 captured source/configuration inputs and 158 recursive runtime files remain unchanged after the run. A reused, hash-guarded metadata-only reader audits 31 runtime assemblies: the actual `UnsetValue` declaration is a public static readonly field and no obsolete getter reference remains. The reader does not load or execute those target assemblies. [Receipt](receipt.json), strict build log, TRX, source/runtime hashes, exact immutable-stage guards and the metadata report retain the current execution's paths and attribution.

## Historical evidence and scope

The [forward-progress controlled pair](../viewport-forward-progress/README.md) and [cleanup-annotation pair](../viewport-cleanup-annotation/README.md) retain their original source, fixture and module hashes. In particular, historical adapters `42045eae…` and `213b9869…` are not relabeled as this fresh current-parent product. Both immutable stage manifests and patches remain unchanged.

The feature fixes managed compatible-submission progress, causal failure identity and optional cleanup annotation. It does not change the native dashboard harness, the native target's frame-slot capacity or any backpressure policy. Earlier dashboard timeouts that held three independent leases retain their separate attribution. This managed suite uses a deterministic injected native boundary; it does not establish actual GPU/OS behavior, physical input, current native SDK payloads, performance, Windows/macOS execution or full WPF parity.

## Replay

The owned sparse clone is `/dev/shm/rpf-viewport-admission-cb8a52c`. Source `/workspace/setup/activate.sh` and use a private `TMPDIR` before building:

```sh
DOTNET_GCHeapHardLimit=0x20000000 dotnet build tests/RPF.Viewport.Rust.Tests/RPF.Viewport.Rust.Tests.csproj -c Release -f net10.0 -p:RPFRuntimeTargetFrameworks=net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet tests/RPF.Viewport.Rust.Tests/bin/Release/net10.0/RPF.Viewport.Rust.Tests.dll
sha256sum -c --quiet docs/validation/viewport-current-cb8a52c/records/current-source-before.sha256
sha256sum -c --quiet docs/validation/viewport-current-cb8a52c/records/current-runtime-before.sha256
```

The parent can replay the already-built 36 cases after validating both manifests from this same clone. A different source tree must rebuild its own coherent dependency chain. No root-workspace file or commit was changed by this admission preparation.
