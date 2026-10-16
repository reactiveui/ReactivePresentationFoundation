# Point conversion public-oracle validation

This focused section compares `PointConverter`, `PointValueSerializer`, associated `Point` text behavior and consumer discovery through public typed calls. The caller is compiled against official WindowsBase/System.Xaml 10.0.13 reference assemblies, then runs unchanged against genuine managed assemblies and RPF's canonical WindowsBase facade. It does not inspect private Microsoft implementation state or certify the whole Point algebra surface.

## Accepted snapshot: 2026-10-16, root v15

The independent root review is [root-point-conversion-review-v15.log](../../artifacts/root-point-conversion-review-v15.log). Its immutable product actor is `artifacts/geometry-converters-composed-v15/actor`; its separate collector copy is `artifacts/geometry-converters-composed-v15/point-root-runner`. Later actors built for other geometry work do not replace this dated observation.

| Check | Result and retained evidence |
| --- | --- |
| Public behavior | All 312 genuine rows matched exactly; [genuine.json](records/genuine.json), [root runtime](records/root/final-runtime.json) |
| Full converter/serializer declarations | Two declarations matched, with no differences; [root metadata comparison](records/root/final-metadata-compare.json), [raw public metadata](records/root/final-public-metadata.json) |
| Point discovery attributes | TypeConverter and ValueSerializer attributes matched, including their constructor overloads |
| Whole two-file coverage | 9/9 executable lines and 12/12 branches, both 100%, from one unfiltered actual-DLL Cobertura collection; [root receipt](records/root/final-coverage-receipt.json) |
| Source preflight | Full repository analyzer/documentation configuration, zero warnings and errors; `records/preflight-build.log.gz` |
| Collection identity/restoration | Independent frozen originals and runner copies pinned before launch; [root manifest](records/root/final-prelaunch.json), [root restore receipt](records/root/final-restore.json) |

Coverage covers whole `src/RPF.WindowsBase/PointConverter.cs` and `src/RPF.WindowsBase/Converters/PointValueSerializer.cs`, with no source/member/module collection filters, report merging or line ranges. The receipt's 100% applies to those two files, not all Point methods or the assemblies. The raw root report is retained as `records/root/final.cobertura.xml` (or its lossless `.gz` archival copy). No Point product file changed for this section; the final actor includes shared tokenizer diagnostic corrections. Earlier baseline differences and the failed simple-name-remapping attempt remain separate records rather than being discarded or counted as successes.

## Calls and metadata

[Caller/Calls.cs](Caller/Calls.cs) records results or exception type, parameter name and message. Its cases include capability queries; null and unsupported values; `InstanceDescriptor`; invariant, French, German, custom and null cultures; malformed token sequences; NaN/infinity/overflow/signed-zero input; and current-culture changes. Parsing stays invariant while converter output follows culture and serializer output stays invariant. Serializer capability checks are not input validation, including for null strings.

The caller also exercises a throwing context, nullable named arguments, `TypeDescriptor` and `ValueSerializer` discovery, a typed `Point` property round trip, a property converter override supplied by `TypeDescriptionProvider`, and direct Point formatting with a custom `IFormatProvider`/`ICustomFormatter`. [FocusedTests/Tests.cs](FocusedTests/Tests.cs) compares every row to the genuine fixture, preserving diagnostic text. The earlier 42 parser diagnostic differences were corrected by the shared tokenizer owner and all rows pass in the final root snapshot.

[Metadata](Metadata/Program.cs) reads public metadata from official reference, genuine managed WindowsBase and the product. [MetadataCompare](MetadataCompare/Program.cs) compares complete declared public/protected converter and serializer surfaces, including constructors, parameter names, nullable attributes, interface and method/type flags. Attribute decoding includes constructor signatures, distinguishing `Type` and string overloads. For Point itself this gate compares the two discovery attributes only; it does not claim complete Point declaration parity.

The caller references canonical WindowsBase and System.Xaml, not product implementation references. The product WindowsBase facade forwards the three Point types to RPF.WindowsBase. [Shared/ActorCalls.cs](Shared/ActorCalls.cs) uses a separate load context and contextual reflection for public discovery. Genuine runs use frozen managed WindowsBase/System.Xaml copies under `artifacts/point-conversion-v15/genuine-frozen`, independent of `genuine-runner`, with `COMPlus_ReadyToRun=0`; their [prelaunch manifest](records/genuine-verified-prelaunch.json), [runtime rows](records/genuine-verified-runtime.json) and [restore receipt](records/genuine-verified-restore.json) establish their own identities.

## Identity and reproduction

[Prelaunch/Program.cs](Prelaunch/Program.cs) compares original actor and canonical caller DLL/PDB hashes to runner copies, pins paths and MVIDs before collection, and passes an immutable manifest to the child. Runtime assertions compare loaded Point, ValueSerializer and caller paths/MVIDs with that manifest. Collector instrumentation may rewrite runner files, so pristine runner hashes are not asserted during collection. Frozen originals and all captured files must match their prelaunch hashes after collection; the root receipt reports exit code zero and exact restoration.

For the accepted root snapshot, RPF.WindowsBase has MVID `cf41a246-de55-4ddc-8a78-3826862230fa` and SHA-256 `4290b8233b2a6c660e2432c55b246fdb20253b3efd5f6a2a06186f465fc56984`. The canonical caller has MVID `478a806c-2376-4919-87b4-0bdb42a5a89d` and SHA-256 `aa4d96549954fffcdb68e87d86149d7670a3400e9844771c68a0195294fb8185`. Complete DLL/PDB identities are in the manifests. [frozen-source-caller.sha256](records/frozen-source-caller.sha256) records source/caller hashes, including converter `0967024953da89c5fcd800575e7ce09b9cd0cc18719fa078d7950d78809fe8c0` and serializer `3866d3907aa54fd7110cd7f9cfc8cc34753dbdeee5624df75be532535da2a0dc`.

The root rerun command, with the frozen actor and already-built validation tools present, is:

```bash
bash validation/PointConversionParity/rerun.sh \
  "$PWD/artifacts/geometry-converters-composed-v15/actor" \
  "$PWD/validation/PointConversionParity/records/root/final" \
  "$PWD/artifacts/geometry-converters-composed-v15/point-root-runner"
```

Run from the repository root. [rerun.sh](rerun.sh) activates the configured toolchain, uses an independent runner, collects coverage, applies the shared ChangedCodeCoverage gate and compares metadata. For a new run, choose a fresh evidence prefix and runner directory; do not overwrite accepted records or collect concurrently in a shared runner. Producer builds are separately controlled by the root owner. Worker evidence under `records/worker/` supports development; the acceptance claims above refer to independent `records/root/final*` evidence. Retain compact raw XML/logs as gzip and JSON receipts rather than generated HTML or build directories.
