# V134 staging plan (root-owned Git action)

No Git mutation is performed by the evidence worker.

Stage only these new scopes after root's final review:

- `docs/api-parity-baseline-2026-10-17-0009.json` and `.md`.
- `docs/api-parity-worklist-2026-10-17-0009.json` and `.md`.
- `docs/validation/api-parity-baseline-2026-10-17-0009/`.
- `validation/ApiBaselineV134/`, honoring its local `.gitignore`.
- The separately root-owned `artifacts/parity-orchestration/baseline-independent-root-v138.log` if root chooses to retain the orchestration log alongside the already retained root command/result receipts.

The V134 ignore file excludes all raw DLL/PDB, tool `bin/obj`, four uncompressed audit JSONL working files, the duplicate `root-audit/`, the byte-identical `root-worklist.json`, generated input copies and duplicate proposed-current JSON. Preserve deterministic `.gz` producer assets and audit JSONL, text manifests, pinned reference identities, provenance/build/source/dependency receipts, tool source/project files, compression receipts and restore scripts. The official copied 22 reference DLLs are not staged; restore them only from the official pack after SHA256/size checks. Capture's six raw product DLLs are restored from the 12 frozen gzip assets; no duplicate capture product gzip is needed.

Current pointer promotion remains root-owned. The proposed-current Markdown files are retained for review; the dated JSON is authoritative and byte-identical duplicate proposed JSON need not be staged. Existing historical files are outside this worker's staging scope.

Read-only staging preview from the repository root:

```sh
git status --short --untracked-files=all -- validation/ApiBaselineV134 docs/validation/api-parity-baseline-2026-10-17-0009 docs/api-parity-baseline-2026-10-17-0009.json docs/api-parity-baseline-2026-10-17-0009.md docs/api-parity-worklist-2026-10-17-0009.json docs/api-parity-worklist-2026-10-17-0009.md
```

Before committing, root should inspect its staged path list for raw DLL/PDB, `/bin/`, `/obj/`, `root-audit/`, generated input copies and raw audit JSONL. The local exclusion rules provide the intended ordinary `git add` behavior; do not force-add those files.
