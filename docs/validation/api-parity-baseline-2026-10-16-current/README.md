# Historical 15:01 UTC API baseline provenance

This receipt preserves the earlier 15:01 UTC observation and its original input identities. The refreshed [current baseline](../../api-parity-baseline-2026-10-16-current.md) and JSON aliases now point to the independently verified 18:51 capture; use its [dated provenance](../api-parity-baseline-2026-10-16-1851/README.md) for those measurements. The later metadata capture predates subsequent producer changes.

The final metadata snapshot was captured on 16 October 2026 at 16:01:43 BST (15:01:43 UTC). Its source/capture revision is `c14f83099546084703357d2b62371b3a96a666f9`; production source was clean and stable. This revision identifies the captured source, **not** the compilation parent of every assembly. Builds occurred across earlier revisions during validation. Their raw logs, original producer paths/timestamps and portable PDBs preserve the actual producer history.

## Frozen products

The helper selected each assembly's own-project `bin/Release/net10.0` output, rather than copy-local duplicates. It copied all six before inspection and verified copy hashes.

| Assembly | SHA-256 |
| --- | --- |
| `RPF.Core.dll` | `642749ad003db610d3442c2af36a337a149889a71e5936e89e119232de507628` |
| `RPF.WindowsBase.dll` | `58b45f3c42072a5e31ceab804e153af6cb3fd1052ea00ff0dffe7905522450f7` |
| `WindowsBase.dll` facade | `687abcc29e8d9eb08669ecb71ff996bec50e84e42bc4d9f2999bfc3cd592aea6` |
| `PresentationCore.dll` | `411536b31d1324559ee598e4058816f09573be5998682fc91ea64cb35dbbd228` |
| `PresentationFramework.dll` | `a89b46020f65d3829c207ff07824b9c8f757081196c32979203dbc020f862fb5` |
| `System.Xaml.dll` | `9ebdb8969ba4be8d025e8bba60d4cf76ff35fc1aeee3266b289fe8a89b60cf04` |

SDK: `11.0.100-rc.2.26504.105`; product target: .NET 10. Reference inputs: Microsoft.WindowsDesktop.App.Ref 10.0.13, 22 selected assemblies; dependency resolution uses Microsoft.NETCore.App.Ref 10.0.13. Every reference hash matches the historical `f71c` worklist. References and products were inspected as public metadata only; no Microsoft implementation bodies were read or executed.

## Retained local receipts

The [final snapshot](../../../artifacts/api-parity-baseline-2026-10-16-final/) contains:

- `source-provenance.json`: source/capture revision, dirty-status observation, 1,095 source/build-input fingerprints, six original-to-frozen producer mappings and 15 copied/hashed receipts.
- `products/`: six immutable scanned assemblies. The receipts include each producer's portable PDB, preserving actual SourceLink/build-parent evidence where present.
- `core-inputs.json` and `expanded-inputs.json`: exact byte lengths, absolute paths and SHA-256 guards for candidates, reference assemblies and evidence.
- `build-receipt-*`: dispatcher product/test logs and command receipt; the final PresentationCore header-follow-up build; PresentationFramework build/test receipts; facade build; SDK information; six PDBs.
- `audit/`: reference and candidate declaration rows, type comparisons, member gaps, physical/normalized metadata, and guarded execution record.
- `audit.log`, `planner.log`, and hash verification receipts: successful scanner/planner execution and unchanged frozen inputs.

The queue and totals originally published from this audit used its guarded audit manifest and source hashes. The `current` JSON aliases have since been refreshed to the 18:51 snapshot, so they no longer identify this earlier audit. The planner verified 2,428 nodes and 1,557 dependency edges; its independent self-test passed all 19 checks. Tool builds completed with zero warnings/errors.

The [earlier same-day snapshot](../../../artifacts/api-parity-baseline-2026-10-16-current/) remains unchanged at source/capture revision `08f8fb24`: its original manifests, products, raw outputs and `pre-parameter-{worklist,summary}.json` retain the 5,431 strict-row result. The final snapshot independently observes eight additional strict matches after canonical parameter-name corrections.

For fresh reproduction, follow the [baseline helper instructions](../../../validation/ApiBaseline/README.md). Exact replay of either frozen observation requires its retained guarded files; rebuilding at a later commit creates a new observation. These declaration counts do not supersede runtime, native-platform or behavior validation.
