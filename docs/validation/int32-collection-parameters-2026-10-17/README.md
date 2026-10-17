# Int32Collection parameter names — actual evidence, 2026-10-17

## Result

The ten canonical parameter renames are validated in a fresh actual build. The repository's strict PresentationCore net10 build passed with 0 warnings and 0 errors in 35.04 seconds. Before and after assemblies came from independent actual actors; the after `PresentationCore.dll` SHA256 is `5901e3d98e029db5639987449fe47c01ec0afaa9ebee4da3425fbd1a295c955e`. The before actor is `/workspace/scratch/int32-conversion-v302/actor`; the after actor is `/workspace/scratch/int32-parameters-v322/actor`. Build and actor records are retained in [evidence](evidence/).

`BodyIdentity` passed across all 52 parent and nested methods: 52/52 semantic bodies identical, 52/52 raw code bytes identical, exactly ten approved parameter-name changes, and no other differences. Its executable negative control was created and the comparison correctly exited 1 on the Enumerator constructor's changed initial index. Six canonical named-argument forms compiled against the actual after assembly and their basic runtime assertions passed. These checks establish the narrow rename and caller compatibility result. They do not establish collection-wide behavioral coverage; because IL was identical, coverage is not applicable to this change.

Strict V309 metadata acceptance remains **FAIL / HOLD**. Both `--compare` and `--compare-source` reported 182 differences, with no owner exemption. The parameter names are canonical in the after metadata, but parent metadata still differs in attributes/nullability and the physical Freezable owner (`RPF.WindowsBase` versus canonical `WindowsBase`); other differences remain in the complete receipts. Before renames the corresponding comparisons had 198 differences. The reduction does not waive the remaining metadata debt and is not a strict metadata pass. Genuine collection runtime parity remains blocked by the native DirectWrite dependency on this Linux environment.

## Scope and change

Only the ten declarations in `src/RPF.PresentationCore/Media3D/Int32Collection.cs` were renamed: `Add`, `Contains`, `IndexOf`, and `Remove` (`item` to `value`); `Insert`'s second parameter (`item` to `value`); `CopyTo`'s second parameter (`arrayIndex` to `index`); and the four Freezable clone/frozen-copy hooks (`sourceFreezable` to `source`). Associated identifier uses and XML parameter names were updated, with narrow CA1725/SST1318 suppressions. No executable code was added or changed. The exact before and after source files are retained as [Int32Collection.before.cs](evidence/Int32Collection.before.cs) and [Int32Collection.after.cs](evidence/Int32Collection.after.cs). Their SHA256 values are `14a6cd8f20f5d01c2140e16091f99542909524f704be9e7d469bad7acaf34022` and `4eb25583c4ee2111d40e34f67c28bfbd0d1495ac2ef7e68581ea5c2508aa74c5` respectively.

## Evidence index

- `build.log`, `sources-before.sha256`, and `sources-after-check.txt`: strict net10 build and source integrity records for actor v319.
- `body-identity.json` and `body-identity.log`: actual before/after semantic and raw IL proof.
- `control-create.log`, `executable-control.json`, and `control-compare.log`: executable negative-control creation and expected failing comparison.
- `named-build.log` and `named-run.log`: canonical named-argument caller build and run against the actual after assembly.
- `actual-after.json` and `extraction.stderr`: actual V309 metadata extraction.
- `comparison.json`, `comparison.stderr`, `comparison-source.json`, and `comparison-source.stderr`: both strict metadata comparison modes and their complete differences.

The V309 helper's V315 declaring-type-context repair and 89 negative controls passed in both modes in the retained preparation evidence under `artifacts/int32-collection-metadata-v309` and `/workspace/scratch/int32-collection-metadata-v315-preparation`. That validates the helper, not the product's complete canonical metadata. Existing converter acceptance is unchanged.
