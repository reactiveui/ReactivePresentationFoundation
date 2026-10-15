# Optional viewport cleanup annotations

This follow-up fixes a preexisting exception-masking path in `RustViewportActor.TryCloseScene`. A native operation can fail, then native target retirement can fail while handling that operation. The existing code attempted to attach the retirement error to `primaryError.Data["ViewportRetirementError"]` without guarding that optional annotation. A custom exception whose `Data` getter throws could replace the authoritative native operation error. The earlier forward-progress repair guarded submission diagnostics in `StampFailure`; its original 32-case suite did not exercise the additional cleanup failure.

The product change only protects the optional cleanup annotation with its own exception guard. Scene closing is still attempted before annotation. A failed close keeps its scene available for the existing later retirement attempt. Successful annotation still retains the original cleanup error under the same key. No public API, native ABI, scheduling policy or native Rust code changes.

## Controlled unchanged-before/fixed-after result

The new public-provider fixture makes a submitted native readback throw the original primary exception after a target and frame exist. Its first `ReleaseViewport` attempt also throws a distinct cleanup exception. With ordinary exception metadata, the unchanged adapter passes. With a throwing primary `Data` getter, the unchanged adapter fails the exact original-exception identity assertion. The same two cases pass after the guard is added.

Both runs use the identical compiled fixture, SHA256 `138c54892cc34fb6e9c1ef009a5af620205ec032e9dd62af46172225e0fcded3`, and identical 159-file runtime closures except `RPF.Viewport.Rust.dll`. The unchanged adapter is the original frozen forward-progress product `42045eae89130bc078359e2d934098291c446b86984f5a6ad5e6748486984092`; the guarded adapter is `213b9869a731e23bfe54a057006c94a2202a692490ff484f8e91ac4b010b4831`. The [negative log](records/negative-runtime.log) records exit 2, one pass and one failure; the [positive log](records/positive-runtime.log) records exit 0 and two passes. Both have zero skips. Only the adapter DLL is replaced in the positive closure; the fixture, dependencies and auxiliary files remain byte-identical. The unchanged auxiliary adapter PDB/XML files are not reattributed to the guarded build.

The full fixture adds four cases: native readback or camera preparation failure, each with ordinary or throwing primary exception metadata. Preparation fails through the real injected native camera boundary after target allocation, so actual target retirement is attempted. The fixed [full run](records/full-runtime.log) passes 36/36 with zero skips, including all original 32 cases. Each new case checks exact primary exception identity, at least one target cleanup attempt before provider disposal, the successful later retirement attempt, final context destruction and release of every rendered frame. Ordinary metadata additionally preserves the exact cleanup exception annotation. The preparation case with inaccessible metadata is covered by this fixed full run; the controlled negative pair specifically exercises readback.

The fixture and guarded product were strictly compiled with SDK `11.0.100-rc.2.26504.105`, targeting .NET 10, normal warnings-as-errors/analyzers and one sequential compiler. Their final build logs show zero warnings/errors. An earlier fixture-only build caught a named-constant and nesting style issue; its raw log is retained separately, and neither issue required a suppression. The product uses the same narrowly justified optional-metadata catch policy as existing submission diagnostics.

The 1,078 captured source/configuration hashes differ between before and after only at `RustViewportActor.Sessions.cs`; each source guard and both runtime guards pass after execution. The original frozen stage manifest, patch and product hashes also remain unchanged. [Receipt](receipt.json), relative runtime manifests, source manifests and raw TRX results retain exact attribution. No root-workspace files or commits were changed during this isolated test.

These are managed adapter tests over a deterministic injected native boundary. They establish error identity and cleanup attempts, not physical OS input, GPU behavior, performance, packaged SDK execution or full platform parity. The parent must admit this supplement against its final integrated source and run the appropriate combined gates.

## Replay

From the matching source tree, source `/workspace/setup/activate.sh` and use a private `TMPDIR`:

```sh
dotnet build tests/RPF.Viewport.Rust.Tests/RPF.Viewport.Rust.Tests.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet tests/RPF.Viewport.Rust.Tests/bin/Debug/net10.0/RPF.Viewport.Rust.Tests.dll --treenode-filter '/*/*/ViewportCleanupFailureTests/*'
dotnet tests/RPF.Viewport.Rust.Tests/bin/Debug/net10.0/RPF.Viewport.Rust.Tests.dll
```

The original controlled runtime bundles remain at `/dev/shm/rpf-viewport-cleanup-supplement/negative-runtime` and `positive-runtime`. Run their test DLLs using `--treenode-filter '/*/*/ViewportCleanupFailureTests/NativeReadbackFailureSurvivesRetirementFailure*'` to replay the two-case pair. Their normalized manifests in `records` can be checked from the corresponding bundle directories. Source manifests are relative to `/dev/shm/rpf-viewport-progress`.
