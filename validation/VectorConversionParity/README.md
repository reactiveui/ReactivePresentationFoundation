# Vector conversion parity evidence

The independent root review on 2026-10-16 passed for the frozen `geometry-converters-composed-v15` actor. This family covers Vector parsing/formatting, `VectorConverter`, and `VectorValueSerializer`; it does not add an algebra or native rendering parity claim. The behavioral contract is described in [Vector text conversion](../../docs/vector-conversion.md).

| Check | Root v15 result |
| --- | --- |
| Focused test | 1 passed, 0 failed, 0 skipped |
| Genuine public managed observations | 1,427/1,427 exact matches |
| Canonical declaration comparison | Exact for all three types |
| Changed-scope executable lines | 48/48 (100%) |
| Changed-scope branches | 42/42 (100%) |
| Post-collection restoration | All original and copied DLL/PDB/caller hashes restored |

The independent root transcript is retained as [run.log.gz](records/root-v15/run.log.gz). The durable root packet is [records/root-v15](records/root-v15/); the earlier worker run is preserved separately in [worker-v15-20261016T2002Z](records/worker-v15-20261016T2002Z/), indexed by [worker-evidence.sha256](records/root-v15/worker-evidence.sha256). Worker success is supplementary to the independent root rerun.

`Genuine/Calls.cs` is compiled against official WindowsDesktop 10.0.13 `WindowsBase` and `System.Xaml` references. The oracle executes that unchanged typed caller against the genuine pure managed runtime from `artifacts/reference-extension-oracle`. The focused test executes the same caller against the root-built product. All rows are compared, preserving duplicates in the generated grammar matrix. Vector values are recorded as exact double bit patterns; failures record exception type, argument parameter name, and message.

The 1,427 rows exercise converter capability and fallback paths (including `InstanceDescriptor`), null and unsupported objects/destination types, invariant and localized input, malformed token sequences, Unicode whitespace, embedded NULs, special doubles, overflow, and a 625-row grammar matrix. Formatting crosses current cultures `en-US` and `fr-FR`, invariant/French/German/custom/null providers, custom decimal separators, custom formatters, and null/empty/general/fixed/round-trip/custom format strings. Descriptor lookup checks the registered converter and serializer. The full metadata comparison includes public/protected members, explicit `IFormattable.ToString`, interfaces, NRT attributes, declaration and parameter flags/names, and attribute constructor signatures as well as payloads. Reference-stub `ClassLayout.Size=1` is not compared as the real struct's managed storage size.

Coverage comes from one unfiltered actual-DLL [Cobertura report](records/root-v15/coverage.cobertura.xml.gz), retained as gzip XML, without collection filters or report merging. The [coverage manifest](records/root-v15/coverage-manifest.json) selects the complete changed executable parser/formatter region in `Vector.cs` (lines 244–363 at the frozen hash) and both whole converter/serializer files. The shared `ChangedCodeCoverage` gate requires at least 98% lines and branches; the [coverage receipt](records/root-v15/coverage-receipt.json) records 48/48 and 42/42. Whole-report percentages are broader assembly totals and are not these changed-scope denominators.

The accepted product `RPF.WindowsBase.dll` SHA-256 is `4290b8233b2a6c660e2432c55b246fdb20253b3efd5f6a2a06186f465fc56984`, MVID `cf41a246-de55-4ddc-8a78-3826862230fa`, from `artifacts/geometry-converters-composed-v15/actor`. The producer WindowsBase build completed with zero warnings and zero errors; its [build log](records/product-build/wb-build.log), [facade build log](records/product-build/facade-build.log), [actor hashes](records/product-build/actor.sha256), and source/dependency guards are retained under [product-build](records/product-build/). The [prelaunch manifest](records/root-v15/prelaunch-manifest.json) binds the original actor and runner copies plus every available actor DLL/PDB and canonical caller before collection. The child verifies the manifest hash and original files, then checks loaded assembly paths/MVIDs against those prebound copies; it does not require collector-instrumented runner files to retain pristine hashes while executing. The [runtime receipt](records/root-v15/runtime-receipt.json) confirms the loaded actor and caller and all matched rows. The [postlaunch receipt](records/root-v15/postlaunch.json) records successful restoration of every original and copied DLL/PDB/caller.

The frozen source SHA-256 values are:

| Source | SHA-256 |
| --- | --- |
| `src/RPF.WindowsBase/Vector.cs` | `596bcb1fdfffb390dbdbc1e242c7d11fe612a0301e3ea5d4f66cf967d1f1f884` |
| `src/RPF.WindowsBase/VectorConverter.cs` | `27ddccbc7e0bef9249f05a08658907faecad4df7b6fc7e9980e854fcb6bec762` |
| `src/RPF.WindowsBase/Converters/VectorValueSerializer.cs` | `eb59bc61da9e73c658c228b7966a6b33f9e4bc7145dcbe51dd386caec64b6ffc` |
| `validation/VectorConversionParity/Genuine/Calls.cs` | `42c53c58fbcf8399164377aeb5f5299e88c1445d785c7f0fcc520ba560e6e49d` |

The caller DLL SHA-256 is `ce4d90bdaff4a8bf4c18aa1e300b1f38298f9a0dfe997179012b0c6e744daa6b`, MVID `4ecf2937-426e-45f4-9c17-6fac89e7b6f5`. The caller PDB SHA-256 is `a73bd4edd5c52442bc394816c26793e02c6effbe4732bd4f347049446d85b660`. Source, caller, and validation manifests are checked before and after execution. These identities describe the accepted frozen v15 run; subsequent Rect precedence and Int32-family v16 work is outside this proof.

Root rerun command, from the repository root with the retained actor and built validation prerequisites available:

```sh
bash validation/VectorConversionParity/RunGuarded.sh \
  artifacts/geometry-converters-composed-v15/actor \
  > artifacts/root-vector-conversion-review-v15.log 2>&1
```

The launcher activates `/workspace/setup/activate.sh`, sets `DOTNET_PROCESSOR_COUNT=2` and `COMPlus_ReadyToRun=0`, builds only validation projects, and uses its own runner directory. It does not rebuild the producer actor. A rerun writes top-level `records/` outputs; the retained `records/root-v15/` packet identifies the accepted run independently of those scratch outputs. Do not run collectors concurrently in that runner.

The old v12 baseline is preserved under `records/baseline` and `records/baseline-v2`; it had 460 differing observations, chiefly tokenizer diagnostics and error precedence. It is historical failure evidence, not the accepted actor. Public MIT WPF v10.0.0 [TokenizerHelper guidance](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/TokenizerHelper.cs) clarified ordering after genuine observation. Its retained source and provenance are `records/TokenizerHelper.guidance.cs` and [guidance-provenance.txt](records/root-v15/guidance-provenance.txt), SHA-256 `e5495c4d4094146f4506e8ec697a0e686549100aea96ab8930a493dda4ac06bc`. No private Microsoft state or method bodies were inspected. Genuine public behavior remains the acceptance oracle.
