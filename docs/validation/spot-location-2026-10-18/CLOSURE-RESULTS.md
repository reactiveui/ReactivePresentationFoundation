# SpotLocation closure receipts

Date: 19 October 2026 UTC. Bounded verdict: **ACCEPT**.

The v3928 technical closure ran in an isolated clone at commit `a7262708d2810278eee6026048f3d34f028051f1`, tree `d9e0fa7d8eff5f0d163c11d76c90913bcad50da6`. V3938 preserved its 16 accepted product, fixture, caller, metadata, and whole-file-selector inputs byte-for-byte; 23 mapped postimages also remained byte-identical. It replayed the 26-path integration plus the focused build/test, selected metadata/body/layout/inventory, and caller gates at commit `46433f87b3a9acd88feabd6fee8138c9258215e6`, tree `8ad3d1583b7333a4fb05b9b9e1c0ae895bba789a`. Its sealed packet has SHA-256 `0e4ad3355b6d4973d550326c4f218e4f94427692121f1338baa1945efc6b28c4`.

Root independently repeated `APPLY.sh --check` and `--apply` from that exact clean base: 26 paths (20 additions and six replacements), 627 local links, seven fragments, every postimage, the exact changed-path set, and `git diff --check` passed. Root's strict net10 focused project build against those postimages completed with zero warnings/errors, and the corrected executable-path invocation passed 4/4 tests, zero failed, zero skipped in 781 ms with TRX. The earlier path prediction exited before test execution and is a harness-path retry, not a product failure. A disjoint upstream fast-forward then moved the integration base to `0bde4b609b79429d0d6668e0bcbf01deabcbe5fc`; its 17 changed paths did not intersect the SpotLocation map, and all 26 postimages remained exact. A second MultiBinding commit advanced the base to `63288f6f9d21ad80bbbf71a5e85560147fa1603c`; at that rebase boundary root merged its README navigation addition with the mapped SpotLocation navigation and retained the other 25 postimages exactly. The final results overlay intentionally updated six mapped documentation paths and added this file, yielding 27 staged paths while preserving the 20 technical postimages byte-for-byte.

| Closure gate | Result |
| --- | --- |
| Four strict owner builds | `net8.0`, `net9.0`, `net10.0`, `net11.0`: zero warnings/errors with analyzers enabled |
| Focused behavior | 4 passed, 0 failed, 0 skipped |
| Product coverage | 8/8 executable lines; measured 0/0 branches with null percentage; source `ebe0eb6e8f292c09998c93a7ae62abd5e06db7bbafe70f4b1a491f0f87475ec4`; deterministic line-loss negative rejected |
| Metadata/IL/layout | Exact selected shape, nullability, direct constructor/getter/setter bodies, private fields, property associations, and zero selected emitted attributes on all four TFMs |
| Owner inventory | Exactly 38 public top-level contracts: 28 enums, seven classes, three delegates |
| REF/runtime/candidate | Exact complete selected public-model equality and runtime/candidate private-field equality |
| Mutation controls | Whitespace positive, seven metadata negatives, unmodified body baseline, and seven cleanly compiling body/storage mutants produced the required results |
| Genuine caller | Warning-free unchanged caller returned marker 43 from the isolated candidate owner |
| Package | Special version `0.0.0-spotlocation-v3928`; four byte-equal DLL/XML pairs; complete package audit passed |

| Tool | Lines | Branches | Result |
| --- | ---: | ---: | --- |
| Metadata | 163/163 (100%) | 63/64 (98.4375%) | pass; leaf and aggregate negatives rejected |
| Compare | 76/76 (100%) | 20/20 (100%) | pass; leaf and aggregate negatives rejected |
| Runner | 59/60 (98.3333%) | 18/18 (100%) | pass; leaf and aggregate negatives rejected |
| Inventory | 45/45 (100%) | 32/32 (100%) | pass; leaf and aggregate negatives rejected |
| AssetAudit | 151/151 (100%) | 96/96 (100%) | pass; leaf and aggregate negatives rejected |
| Aggregate | 494/495 (99.7980%) | 229/230 (99.5652%) | pass |

| Receipt | SHA-256 |
| --- | --- |
| Product Cobertura | `2d14ae49b22a58ef19267ae6f7881e5f5cf91321dcdd70d47bc025f41deb110f` |
| Product JSON receipt | `97224c4da3f58650781c81f85aa733997c26c556ada4bd84c359e5a6f87025cc` |
| Product-negative manifest | `136f4c606b86a61d867c1babebab9213114cd8a624a44925b46e6ca40ab1bc83` |
| Tool Cobertura | `339bab287109e9fccc0ff9011cdbec025b0a97d32e5645e7586eb81b0bfa4b55` |
| Tool aggregate JSON receipt | `5d38b3284045f3a49834ed5b9b40aea4032ae92f2236b6c3cfaf218d0d8527f8` |
| Tool evidence manifest | `af14a6c16c5fc9aa256aa15faf07c55d745bcfa5522ba428de6b15758278afaa` |
| Caller receipt | `bdc0c57171f879c2289e7bb4cd0c3f94d7997db2b0d9e7f8196775d6763459b2` |
| Special package | `35db2d8e1bc0da7438d40d498a361c92579a4b8a13e61b63ce4f053608cc380c` |
| Package-audit manifest | `709102741bff7661c7f2b3c06584e05c55964529f6d218cbbf39c010b1031fdb` |

These receipts establish the passive carrier, its selected artifact shape, candidate binding, scoped coverage, and the audited special archive. No broad repository suite, XPS service, release publication, native integration, or genuine Windows runtime result is claimed.
