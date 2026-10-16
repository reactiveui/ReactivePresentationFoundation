# Dispatcher.BeginInvokeShutdown validation

This validation covers the committed `cc135c37` addition of `Dispatcher.BeginInvokeShutdown(DispatcherPriority)` in `src/RPF.WindowsBase/Dispatcher.BeginInvokeShutdown.cs`. Public metadata and XML come from the exact `Microsoft.WindowsDesktop.App.Ref` 10.0.13 reference pack. No Microsoft implementation bodies were inspected, and Linux execution does not establish native Windows `user32` equivalence.

The method returns `void` and takes one nonnullable value-type enum parameter named `priority`. There are no reference-type nullable positions. The metadata tool normalizes explicit oblivious `NullableContextAttribute(0)` against the reference's implicit context. See `records/reference-metadata.txt` and `records/reference-inputs.sha256`.

## Actual product proof

The actual strict WindowsBase build succeeded with **0 warnings, 0 errors, 19.83 seconds** (`records/actual-strict-build.txt`). The frozen actor and execution dependencies are identified in `records/actual-product-inputs.sha256` and `records/actual-runtime-inputs.sha256`:

| Binary | SHA-256 |
| --- | --- |
| Actual RPF.WindowsBase.dll | `c690b8e77e1d7705557f324497dfd1dfae98a9b05eb819ad9911132cc82c5001` |
| Compiled System.Xaml.dll dependency | `b6509d046a6b5a8c97a07905d230691cc5f19aa8a69b320791c58744d854fb20` |
| Actual WindowsBase.dll facade | `a4a1cf2b5abeda25f41115cecf96533dbda17d68d410e96ad739fd7e58777b3c` |
| Unchanged official-reference Genuine.dll caller | `d0116e2ff988791e496cd3c345e78031fd658c0cf120d424d46776b5c2878c0e` |

`records/binary-caller-receipt.json` records the actual facade and product assembly identities, caller references, unchanged fixture hash, one callback, and successful queued shutdown. `Genuine` compiles the shared caller against official references; `BinaryCaller` loads that unchanged binary through the retained actual facade and actual product dependencies.

`records/focused-tests.txt` and `records/coverage/` record **10 passed, 0 failed, 0 skipped** against the dedicated actual focused binary. The ten tests cover every active priority; priority/FIFO ordering and pending cancellation; Inactive; invalid values and validation before shutdown rejection; foreign-thread enqueue with owner execution; DisableProcessing; execution-time lifetime protection and retry; duplicate requests and event-time rejection; cleanup after shutdown handler failure; and queued shutdown exiting Run.

The independent root rerun is retained under `artifacts/root-dispatcher-shutdown-review-v3/`. Its ten-test report and `receipt.json` establish **3/3 executable lines**, **0/0 branches (N/A)**, and a passing 98% changed-code gate. The manifest selects the entire new handwritten product file. Overall assembly coverage is not the changed-code metric.

## Isolated evidence and corrected actor binding

`Module` is an isolated strict source module with the actual generated dispatcher ownership segment, not the full product producer output. `records/isolated-*` receipts remain useful isolated evidence only; their ten-test results do not establish execution of the actual product.

An initial focused reference resolved to a nested `Module/bin` candidate despite the requested actual actor HintPath. The focused project now disables default None globs and limits `AssemblySearchPaths` to exclude candidate assembly search, then uses dedicated actual bin/obj directories. `records/actual-resolved-test-reference.txt` records resolution through `{HintPathFromItem}` to the frozen actual actor. Pre-run DLL/PDB hashes in `records/actual-runtime-inputs.sha256` identify the actual copied execution actor. Final metadata, binary-caller, focused tests, and root rerun evidence use the corrected actual actor.

## Reproduce against retained actual artifacts

Run from the repository root after activating the workspace toolchain. These commands execute the dedicated actual binaries directly; the focused project's default output selects the isolated module, so a default `dotnet run` is not the actual-product reproduction path.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
sha256sum -c validation/DispatcherBeginInvokeShutdown/records/actual-product-inputs.sha256
sha256sum -c validation/DispatcherBeginInvokeShutdown/records/actual-runtime-inputs.sha256

dotnet artifacts/dispatcher-begin-invoke-shutdown/actual-focused-bin/DispatcherBeginInvokeShutdown.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/dispatcher-shutdown-reproduction

RPF_SHUTDOWN_ACTOR=/workspace/ReactivePresentationFoundation/artifacts/dispatcher-begin-invoke-shutdown/actual-actor dotnet validation/DispatcherBeginInvokeShutdown/Metadata/bin/Release/net11.0/Metadata.dll

dotnet validation/DispatcherBeginInvokeShutdown/BinaryCaller/bin/Release/net10.0/BinaryCaller.dll artifacts/dispatcher-begin-invoke-shutdown/actual-runtime validation/DispatcherBeginInvokeShutdown/Genuine/bin/Release/net10.0-windows/Genuine.dll
sha256sum -c validation/DispatcherBeginInvokeShutdown/records/frozen-genuine.sha256

dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root /workspace/ReactivePresentationFoundation --report artifacts/dispatcher-shutdown-reproduction/coverage.cobertura.xml --receipt artifacts/dispatcher-shutdown-reproduction/receipt.json --manifest validation/DispatcherBeginInvokeShutdown/records/changed-lines.json
```

`records/invocations.txt` retains the historical build commands, including isolated work. Actual producer build commands there are historical evidence, not a prerequisite for rerunning the frozen actors. Source/dependency and runtime unchanged checks are retained alongside the receipts.
