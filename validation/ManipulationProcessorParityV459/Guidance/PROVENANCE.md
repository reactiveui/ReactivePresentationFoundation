# Reused source and canonical inputs

V439's complete unchanged MIT guidance source is reused in place at `validation/ManipulationProcessorScopeV439/Guidance`. Its `source-provenance.tsv` is retained here unchanged; `local_file` paths are relative to the V439 capsule. `LICENSE.TXT` is the unchanged upstream .NET Foundation MIT license. The archive is `validation/TextBufferParityV341/Guidance/wpf-v10.0.0.tar.gz`, SHA256 `6eaf366fa852f131b55e5efeea3731c2e4f6c8dbfa688431e8203b955f694b5d`.

`reference-declarations.jsonl`, `exact-contract.txt` and `frozen-owner-reference.json` are unchanged V439 files covering the processor and five shared types. Input identities also pin V453's real eight-file processor adaptation and V451's five shared definitions. These inputs guide case design only and are never compiled by this capsule or executed as an oracle. The caller, host and capture lifecycle adapt V413's existing genuine-public-oracle design.

`input-identities.sha256` paths are relative to repository root except the explicitly absolute installed reference-cache paths. `PREPARED.sha256` at capsule root likewise uses repository-relative paths. Captures retain these inputs, source checksums, canonical reference bytes and package-extracted runtime owner proof; the reused upstream archive and source locations remain pinned in the manifest without copying large duplicate source trees.
