# XmlNamespaceMapping parity evidence

This record documents the independent root validation of `System.Windows.Data.XmlNamespaceMapping` on 2026-10-16. The accepted run is `records/root-v20`, using the composed v20 actor.

## Result

- The genuine managed public oracle and candidate produced 865 outcomes with exact equality in all three focused tests. The canonical typed caller covers the parameterless and two-argument constructors, constructor inputs including null and hostile prefixes and relative URIs, property assignment around `BeginInit`/`EndInit`, validation order and retry after failed `EndInit`, equality and hash behavior, operators, and a consumer path.
- Full public/protected and explicit initialization metadata comparison passed. The record includes constructor-aware signatures, member names and flags, parameters and nullable metadata, properties, and explicit `ISupportInitialize.BeginInit`/`EndInit` implementations.
- The whole new source file passed its coverage gate: 28/28 executable lines and 20/20 branches (100%, above the 98% threshold).
- The prelaunch freeze and post-run restoration verified the actor, runner, and canonical caller inputs. The 52-file restoration reports `restored: true` and `manifestUnchanged: true`.
- The focused run uses the genuine managed public reference oracle and candidate on Linux. It establishes the recorded contract for the frozen products; it does not establish Windows rendering or native integration.

The final root run consumed the frozen canonical caller DLL and PDB. A historical worker attempt found that a Git commit changed those caller artifacts through SourceLink despite unchanged product and caller source hashes. The final workflow disabled SourceLink and source-control queries and consumed the exact gzip-fixture bytes. Earlier records also retain a separate worker transport interruption; neither historical event is acceptance evidence.

## Retained evidence

All paths below are relative to this directory.

- `records/root-v20/genuine-oracle.json`, `records/root-v20/observations.json`, and `records/root-v20/observations.json.gz`: genuine reference results, candidate results, and compact candidate results.
- `records/root-v20/metadata.json` and `records/root-v20/full-metadata-comparison.txt`: selected declaration snapshot and passing public/protected plus explicit initialization metadata comparison.
- `records/root-v20/actual-manifest.json`, `records/root-v20/actual-restoration.json`, `records/root-v20/prelaunch-freeze-check.txt`, and `records/root-v20/source-freeze-check.txt`: frozen runtime identities, post-run restoration, and actor/caller freeze checks.
- `records/root-v20/focused-build.txt`, `records/root-v20/focused-test.txt`, and `records/root-v20/run.log.gz`: focused build, three-test result, and compressed run log.
- `records/root-v20/coverage-gate.txt`, `records/root-v20/coverage-receipt.json`, and `records/root-v20/coverage.cobertura.xml.gz`: line and branch gate, source-bound receipt, and compressed Cobertura report.
- `records/product-build/pf-build.log.gz` and the adjacent compressed before/after dependency and source manifests retain the product build evidence.
- `records/worker-v20/failure-scope.json` records the historical SourceLink caller drift. `records/historical-worker-v20-transport-interruption/interruption.json` records the interrupted transport attempt. These explain retained history and are not the accepted root run.

The canonical caller and genuine oracle source live under `Genuine/`. The focused tests compare the caller's candidate observations with the independently executed oracle and check runtime identity. Retained outputs document the completed run; replaying the commands is not required to reproduce the recorded binaries.
