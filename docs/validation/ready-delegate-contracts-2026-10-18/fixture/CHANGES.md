# v3505 source handoff

Source-only edits in this private directory. No build/managed run/test/syntax check/seal/Git/live write.

- `host/Program.cs`: one verified private byte snapshot per manifest/source/PE path; same captures supply manifest parsing, PE metadata and caller/candidate/support stream execution. Full path-component reparse rejection; honest empty stream Assembly.Location plus separate pinned source path, runtime MVID/full key. Retained-path postchecks remain separate evidence. Exact trusted runtime catalog and global baseline/AssemblyLoad/final inventory ledger reject unknown Default/other ALC/LoadFile/dynamic and non-snapshot guarded loads; events detach in finally.
- `host/Metadata.cs`: PE identity/signatures derive from supplied captured stream. Existing selected ABI/20-member/callsite/NoInlining admission retained.
- `caller/Caller.cs`: only the two observation projections changed (actual Location, MVID, full key). The 16+12 matrix, 34 entered callbacks and all NoInlining attributes remain source-identical.
- `prepare/Program.cs`: hash/identity/MVID from one byte read; printed manifest SHA from exact serialized bytes written.
- `negative/`: root-only metadata fixture tool (manifest SHA, file SHA, MVID, identity, extra file/directory, unused/missing real support, actual wrong caller MemberRef) and source-injected managed-load/native-scope probe. Commands and required gate-specific failure evidence in NEGATIVES.md.

Native metric is explicitly `guardedAlcNativeRequestsObserved`; direct P/Invoke and NativeLibrary.Load are not asserted covered. Product source/PE native guards, real typed product bodies, delegate Runtime+Managed/no-body proof, full metadata/layout and process native observation remain independent unevaluated root gates. Already-running host/runtime bootstrap provenance remains external; runtime snapshots are admission evidence, not reconstructed pre-process execution bytes. Root must compile/review/run; no acceptance or coverage result supplied.
