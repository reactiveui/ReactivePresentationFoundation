# Managed viewport forward progress

The managed adapter now finishes a compatible submitted snapshot before staging newer scene or camera data. The session keeps one latest desired immutable request while one native frame is in flight; incoming requests overwrite that desired slot. The actor continues zero-wait polling and admits the latest desired request on a subsequent turn after completion. A source retirement, lifetime change, target revision change or pixel dimension change can still cancel obsolete work.

Publication compares the actual submitted source/target identity, lifetime and request sequence with the live session. A newer camera or scene request does not discard a completed compatible frame. Target replacement clears the session's old current owner; independently acquired leases retain their existing pixels. Native image validation still uses the exact submitted snapshot, and the device generation, native owner thread, weak source/notification and safe frame release paths remain in place. The public provider/lease API and native ABI are unchanged.

Native submission/readback failures retain the actual submitted source, target revision, request epoch, lifetime generation and frame identity before cleanup. An error from a live compatible target remains observable while newer work is pending. A successful newer queued request clears that recoverable error without requiring another scene mutation. Retired lifetimes and replaced targets reject the old failure; preparation errors retain strict matching to their own request. Submission diagnostic annotation preserves the original exception identity even when its `Data` accessor throws, and the diagnostic identity contains no scene resource arrays. The separate [cleanup-annotation supplement](../viewport-cleanup-annotation/README.md) covers the additional case where native retirement itself also fails.

## Controlled failure and repair

The original main source is `cfd3ae7ed258e726a9b6d7392c5bf5d79a77493d`. All forty adapter source files were byte-equal to the independently exercised dashboard checkout before this repair. A strictly compiled fixture pauses the native call boundary at each image acquire. The owner submits a newer same-target camera snapshot before releasing every poll, and every third poll reports completion. Twelve continuing updates retain no external image backlog. The original adapter produces zero observable images before the producer stops; its assertion fails with actual count zero. The repaired adapter publishes multiple changing images under the identical schedule.

The final controlled pair uses the same compiled fixture and the same 34-file runtime closure. Only `RPF.Viewport.Rust.dll` changes: baseline SHA256 `4f8d3d6406ad95506b9b5bf301347d7a45e057a8b7dd78661e0134963b418da6`, repaired SHA256 `42045eae89130bc078359e2d934098291c446b86984f5a6ad5e6748486984092`. The negative exits 2 with one failed test and no skips; the positive exits 0 with one passed test and no skips. The `causal-controlled-pair-after.json` receipt records the sole changed input and both unchanged runtime guards. The original controlled fixture sources remain under `records/controlled-fixture`; the final fixture extends them with additional assertions and cases.

The earlier candidate `15362f4e34b2dfd7460499eb3c9b724bbffc65d6fd8db8d40a75e170b703eac5` and its 26-case pass remain historical. Independent review found that a pending native error inherited a newer deferred work epoch. The final causal failure repair supersedes that candidate without relabeling its earlier records.

The source has two relevant rejection paths: preparing any newer request cancels pending work, and completion formerly required the latest request epoch. The bounded actor schedule avoids compatible cancellation and uses a separate lifetime fence while accepting forward progress in request order.

## Original final scoped checks

Strict product and final fixture builds passed with zero warnings/errors on SDK `11.0.100-rc.2.26504.105`, targeting .NET 10. The complete adapter suite passes 32/32 with zero skips: twenty existing tests and twelve new cases. The focused new fixture separately passes 12/12. Cases cover progress while updates continue, latest desired camera transfer with at most five submissions for twelve updates, no more than three live allocations, target resize/retirement during readback, identical-snapshot reattachment across lifetime retirement, current-image resize invalidation with held old pixels, and delayed malformed-image failure followed by recovery. Error cases assert the actual failed epoch/frame and original exception identity, queued compatible recovery without another mutation, obsolete target/lifetime rejection, and superseded preparation failure attribution. Native allocations are released exactly once through the actual adapter release path. All 655 captured source/configuration inputs and 34 final runtime inputs remain unchanged through the focused/full runs. `final-source-inputs.json` explicitly records its capture phase.

These are real managed adapter tests over an injected deterministic native boundary. They do not establish GPU/OS timing, hardware rendering, physical input, performance or a packaged SDK result. Separate dashboard native runs with the original adapter did produce changing animation pixels. Earlier dashboard timeouts held three independent frame leases and exhausted the native target's three-slot pool; those timeouts are not evidence of this source-policy defect. Forward progress assumes native work eventually completes and clients release sufficient output capacity.

## Cleanup annotation follow-up

Post-review tests found a preexisting second annotation path: after a native operation and target retirement both failed, `TryCloseScene` accessed the primary exception's `Data` without protection. The original 32-case suite did not cover this combined failure. The [unchanged-before/fixed-after supplement](../viewport-cleanup-annotation/README.md) adds a narrow guard around that optional annotation and four public-provider cases. Its full suite passes 36/36 with zero skips, including the original 32 cases; both native preparation and readback retain the exact original exception when cleanup and diagnostic access also fail. Historical modules, results and the frozen original stage remain unchanged.

## Replay

Source the workspace activation script and build dependencies before focused replays in a fresh checkout:

```sh
dotnet build tests/RPF.Viewport.Rust.Tests/RPF.Viewport.Rust.Tests.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet tests/RPF.Viewport.Rust.Tests/bin/Debug/net10.0/RPF.Viewport.Rust.Tests.dll --treenode-filter '/*/*/ViewportProgressTests/*'
dotnet tests/RPF.Viewport.Rust.Tests/bin/Debug/net10.0/RPF.Viewport.Rust.Tests.dll
```

The controlled pair's original runtime manifests record absolute local evidence paths. The parent must admit the four product paths and fixtures against its current tree and rerun combined gates. No native Rust source, browser, Servo, Menu or Header stage is changed by this repair.
