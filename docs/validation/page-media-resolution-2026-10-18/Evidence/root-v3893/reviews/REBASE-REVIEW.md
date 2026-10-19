# PageMediaSize/PageResolution rebase review v3893

## Verdict

**READY for root G0–G9 execution at exact main
`101a6779421b6f2a785809a47fc0b2271b42883e`.** This is a static rebase finding. It does
not claim a build, test, caller, coverage, metadata, package, Windows, or final acceptance
result.

## Rebase boundary

The v3884 packet was independently accepted after correcting its Bash pipeline behavior.
Its exact seal is retained as `ACCEPTED-SHA256SUMS`. The rebase preserves byte-for-byte the
accepted PageMedia product, focused fixture, shared and official/candidate callers, both
whole-file coverage selectors, package inputs, authority files, metadata actor/package-path
templates, and the CallerMetadata, CarrierMetadata, and CoverageNegative tools. Phase-B
template changes are limited to current controller versions and repository-state/navigation
pins. The root skeleton still starts with `set -euo pipefail`.

Main changed from `c08d5b7d6a45e221535ad25fd19b6bd2573a7057` to `101a6779...83e`
by bounded acceptance of QueryContinueDrag. Three PageMedia navigation destinations changed:

| Destination | v3893 preimage SHA-256 |
| --- | --- |
| `README.md` | `9b262f329871fa638b801f0b0773f2a5d9256745fe41282e889298c2cbf39197` |
| `docs/consumer/README.md` | `a8808d578e9f57d3cd63fe3759df8ef4ff986bf0427fe84b23d2bb1c8fe1624b` |
| `docs/api-parity-worklist.md` | `f16b6b657eae7d3ad46dbb94d5be221688a2112cced12000b1503850beb76627` |

`docs/consumer/compatibility-evidence.md` retains preimage
`cc1937bcfc985f883d2da1012857e6b094e513d22b70c4d69dbc4161fa911de1`.
The four postimages add only the existing PageMedia candidate paragraphs/rows to those exact
preimages. They preserve the bounded-accepted QueryContinueDrag text and ordering. The
machine JSON worklist remains state-pinned and is not an integration destination.

Five QueryContinueDrag documentation/navigation files changed from candidate to retained
bounded-acceptance wording in addition to the three navigation destinations above. Their
current hashes are pinned in `STATE-PINS.tsv`. QueryContinueDrag product, test, selector,
resource-helper, handler, neutral and 13 satellite resource hashes remain unchanged from
v3884 and are still individually pinned.

## Integration safeguards

`INTEGRATION-MAP.tsv` remains ordinally sorted and has unique keys: twelve phase-A rows and
eight phase-B rows. Only the three drifted phase-B preimage hashes changed. PacketIntegrator
now requires exact HEAD `101a6779...83e`; it still rejects stale state pins, source or
preimage drift, destination collisions, symlinks, non-0644 sources, unordered/duplicate map
keys, and any supplied status-guard mismatch. Before and after each phase, it snapshots all
dirty paths outside the managed destinations by status, path, kind, and content identity.

The live worktree contains unrelated user changes. This packet did not alter them. Root
must capture a fresh NUL-delimited porcelain status, pass its SHA-256 to both check/apply
operations for each phase, and stop if the guard changes.

## Execution boundary

No authored script or managed program was executed during this delegated preparation.
Static shell inspection verified the new HEAD, relevant live hashes, navigation placement,
accepted-input preservation, ordinary file modes, and seal construction. Root remains the
only actor authorized to run the integrator, builds, tests, tools, pack, evidence seal, and
Git operations.
