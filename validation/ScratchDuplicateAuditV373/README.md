# Failed Ribbon consumer package-cache audit V373

Read-only bounded audit of only `/workspace/scratch/ribbon-consumer-v350-run02/packages` and `run03/packages`, on 2026-10-17. No scratch, build, package, source, or evidence files were changed or deleted. This report proposes no cleanup action.

## Inventory and duplicate proof

| Path | Files | Bytes |
| --- | ---: | ---: |
| `/workspace/scratch/ribbon-consumer-v350-run02/packages` | 1,026 | 184,447,309 |
| `/workspace/scratch/ribbon-consumer-v350-run03/packages` | 1,026 | 184,447,309 |
| Combined possible recovery | 2,052 | 368,894,618 |

The sorted relative file inventories match, and SHA-256 hashes match for every corresponding regular file (1,026/1,026). Each tree has the same package IDs and versions. The package archives (`*.nupkg`) in run02 were compared byte-for-byte with the corresponding retained source archives: all matched in `/workspace/ReactivePresentationFoundation/artifacts/packages` or `/workspace/toolchains/nuget`. This establishes archive identity and run02/run03 tree identity; it does not prove that expanded cache entries are disposable or that the source archives are a complete replay substitute.

## References and process state

Run02 and run03 artifacts, including `project.assets.json`, package hash probes, and positive-run logs, name the respective package roots. These are historical path claims associated with each run and will cease to resolve if the package directories are removed. The retained source archives can repopulate package content, but cannot preserve the original run-specific cache paths or their exact on-disk extraction state. Preserve the run receipts and manifests if the roots are retired.

A narrow process-list inspection found no process argument naming run02 or run03 package roots. At inspection, the run04 positive driver was active and named only `/workspace/scratch/ribbon-consumer-v350-run04`; its distinct 2,998-file, 468,835,419-byte package tree was excluded. No broad process-access workaround was used. A point-in-time process check cannot rule out later consumers.

## Recommendation and remaining gate

Run02 and run03 are byte-identical local extraction caches with retained byte-identical source archives, so both are plausible candidates to retire together, subject to root's complete-reference/process review. This audit does **not** mark them safe to retire: run-bound manifests and logs retain explicit package-root references, and this inspection cannot determine whether preservation policy requires those historical paths or whether any dynamically configured consumer depends on them.

Before any later retirement decision, root should review every retained run02/run03 reference and its evidence requirements, confirm no live or scheduled consumer can use either root, and decide whether replaying from the retained source archives satisfies the required preservation standard. Until those checks are complete, keep both directories. No cleanup was performed.

## Scope and method

Inspection was limited to the two named package directories, their run04 comparison, the matching retained package-archive locations, their nearby run artifacts, and a narrow process-argument check. Used `find`, `du`, `cmp`, SHA-256 inventory, and targeted reference searches. No deletion, build, test, Git operation, Python/Node, SDK registry crawl, or broad process-permission workaround was used. No other scratch area was reviewed. Do not extend this proposal to accepted actors, frozen/hourly evidence, V9 DLLs, compiler state, package caches outside these two roots, or current producer outputs.

## Retirement completion follow-up — V378

The V378 root-reviewed retirement completed on 2026-10-17 at `2026-10-17T05:48:38.7964992Z`, removing only the run02 and run03 package caches described above. The completion record, preserved inventory and logs are in [the durable V378 evidence bundle](../../docs/validation/consumer-cache-retirement-2026-10-17/README.md). This later completion resolves the earlier proposal's cleanup gate for those two exact cache paths. The full run04 keeper remains intact; direct replay through the retired cache paths is retired, and retained source archives support only a separately prepared restore. See the completion record for exact counts and process-visibility limits.
