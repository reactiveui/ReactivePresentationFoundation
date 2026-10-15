# Current main-branch integration

Parent: `b4a7c07f4d38c0ba2547a74a67a43179566e292f`. This epoch preserves the canonical resource collection getter, shared binding transfers, namescope APIs/dashboard, user dispatcher-lifetime feature and AngleSharp 1.8.5. It supersedes the historical worker runtime as the publication gate.

All five affected product projects build with warnings treated as errors, zero warnings/errors. Core is unchanged. `products.sha256` identifies the coherent six DLL/PDB/XML families actually used below; the integration PresentationFramework SHA256 is `684aa2b1434bbed402e86ec7f56d970e0f419aeac8df8429a9a431d7ebb2b58d`. The 516 product C#/project source inputs and all 18 products retain their recorded hashes after execution.

Both original nullable fixtures compile unchanged with zero warnings/errors against this exact closure. The independent review in the adjacent `root-independent` directory checks the 17 selected metadata rows, 268 source body/initializer entries and all 464 current accessible CLR type projections, including the four types added since the historical 460-type worker snapshot.

| Linux test actor | Compilation | Passed | Failed / skipped |
| --- | --- | ---: | ---: |
| WindowsBase | Retained current namescope actor | 152 | 0 / 0 |
| Presentation | Retained current namescope actor | 1,484 | 0 / 0 |
| Skia | Fresh strict compilation against current products | 159 | 0 / 0 |
| **Total** | | **1,795** | **0 / 0** |

Runtime closures are copied recursively, then overlaid with the same 18 frozen product files. Native Linux Skia/HarfBuzz assets are included for rendering. Complete before/after runtime guards pass; their manifest hashes and actor identities are retained. Logs, TRX counters and raw TRX hashes identify the executions without duplicating multi-megabyte reports in Git.

The first Skia execution passed all 159 cases and wrote process exit 0, but its enclosing shell was reported as exit 1 despite subsequent guard output. The raw log/hash is retained under ignored artifacts. To remove that wrapper ambiguity, the identical actor and runtime were run again in an explicit process-only wrapper: all 159 pass, process and wrapper exit 0, followed by successful independent runtime/product/source guards. The repeat is not an additional 159 unique tests.

This is an annotation-only compatibility repair. No runtime optimization, native Windows/macOS execution or native Microsoft WPF behavior/performance comparison is claimed.
