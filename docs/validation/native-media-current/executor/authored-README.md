# Current native-media guard, runner and receipt verifier

This standalone .NET 10 tool uses only the BCL. It checks the actual frozen `artifacts/media-current-dependency-gate` manifest and 21 original/staged files, its metadata and 145 direct native inputs. `run` captures actual sequential cargo/rustc/dotnet child processes; `verify` checks captured command evidence and selected observations. Nothing was compiled or run while preparing this stage, and no execution receipt or predicted passing result is included.

Root's initial seven cargo gates, release, C# native correctness, media-clock and raster observations remain separate evidence under `artifacts/media-current-dependency-execution`. Their absent per-command timestamps are not reconstructed from file dates. The current release fingerprint reported by root is `9944b4d6a0ceac0f0b0bb6c56e827fef02b8d59b47339505669c738b2476f9eb`, 697,080 bytes; this tool does not turn that report into a captured command receipt. Old 7.1.0 library evidence remains attributed to its original source/binary.

## Ready CLI

From the repository root, the executor can compile this small project, then capture a warm rerun of the seven source gates plus two actual toolchain version commands:

```sh
dotnet build artifacts/media-current-dependency-verifier-stage/source/MediaDependencyVerifier.csproj -c Release --nologo
media_verifier=artifacts/media-current-dependency-verifier-stage/source/bin/Release/net10.0/MediaDependencyVerifier.dll
dotnet "$media_verifier" run "$PWD" artifacts/media-current-dependency-gate artifacts/media-current-dependency-verifier-stage/warm-source-plan.json artifacts/media-current-dependency-execution/warm-runner-receipt.json
dotnet "$media_verifier" verify "$PWD" artifacts/media-current-dependency-gate artifacts/media-current-dependency-execution/warm-runner-receipt.json artifacts/media-current-dependency-execution/warm-verification.json
```

Optional read-only guard mode writes only its new observation report:

```sh
dotnet "$media_verifier" guard "$PWD" artifacts/media-current-dependency-gate artifacts/media-current-dependency-execution/verifier-guard.json
```

Every output/stream directory must be new. The runner refuses to overwrite a receipt or its log directory. It preserves initial logs and copies no libraries, targets, fixtures or toolchains. It reuses the existing isolated Cargo target and bounded debug/incremental settings in the plan. It invokes direct executables with `ProcessStartInfo.ArgumentList`, never through a shell, and prepends the selected cargo/rustc binary directory to child PATH so Cargo finds its installed plugins. Recorded PATH is the actual resulting child startup value.

`warm-source-plan.json` is an input plan, not a result. It clears profiling/delay hooks, Rust compiler wrappers and Rust flag overrides; selects the exact frozen real finite video-only fixture; runs fmt/check/clippy/test for default and instrumentation branches; and observes cargo/rustc versions. Per-command outer timeout is 600 seconds, which is a process safety bound rather than a test-assertion timeout. It does not alter Rust's six test bodies, their bounded 128-decode replay observation, or native probe deadlines. Compiled/observed Rust 1.99 and declared minimum 1.85 remain separate. The verifier never converts a newer-compiler pass into an MSRV claim.

## Captured evidence contract

The runner records each actually launched command with its ID, executable path/bytes/SHA256, unmodified resolved argument vector, working directory, guarded source-manifest SHA256, actual UTC launch/drain bounds, OS exit code, timeout/failure, relevant startup environment, and separate raw stdout/stderr path/bytes/SHA256. Launch/drain bounds include wrapper/process/stream overhead; they are not native performance measurements. Source/native inputs are guarded before and after each child. A child failure stops the sequence and returns one, preserving actual failure/partial stream evidence. Streams are drained concurrently and each is bounded at 16 MiB; overflow cancels the drains and kills/reaps the process tree. The command's outer timeout is recorded separately from output/drain failure. A failed run is not accepted by verify.

Receipts have schema version one, `status`, `gateManifestSha256`, explicit boolean `requirements`, actual `commands`, `libraries` and `integrations`. Requirements are `testInstrumentation`, `productionRelease`, `correctness`, `budgets`, `latePreview`, and `requireAudio`. The warm plan selects only source/instrumentation compilation and Rust unit-test gates. Unselected native gates are not reported as passed.

The source verifier requires real cargo/rustc version commands, `fmt`, `check`, `clippy`, `test`, and, if selected, `check-instrumented`, `clippy-instrumented`, `test-instrumented`. It checks zero exit, no timeout/capture failure, exact file fingerprints, completion/warning observations, frozen fixture selection, all six fully qualified passing Rust test names and an unfiltered `6 passed; 0 failed; 0 ignored; 0 measured; 0 filtered out` summary. Cargo option ordering may vary; option/value bindings and forwarded clippy arguments remain checked. Only `--offline` and explicit `--color never` are optional additions. Native output parsing uses actual separate JSON stdout, not synthesized summaries.

For a future captured native extension, add real commands to an independently reviewed plan:

- `release-production`: cargo build of the frozen manifest with `--locked --release`.
- `release-instrumented`: the same plus `--features test-instrumentation`, in a separate target directory so both artifact hashes remain verifiable.
- `correctness-production`: already-built `NativeMediaProbe.dll correctness LIBRARY FIXTURE_DIRECTORY --identity-output NEW_IDENTITY.json`; add `--require-audio` exactly when that requirement is selected.
- `custom-budget-production`: the real `budget` command with `--mode custom --expect error --identity-output NEW_IDENTITY.json` and genuine UHD input.
- `default-budget-production`: the real `budget` command with `--mode default --expect progress --default-source ABSOLUTE_ACTUAL_MediaResourceBudget.cs --identity-output NEW_IDENTITY.json`.
- `late-preview-instrumented`: direct fresh `late-preview` child with its actual startup delay variable set to `80`, profile absent, and `--identity-output NEW_IDENTITY.json`. Verification requires the native-visible startup diagnostic plus real preview/pixel sample counts.

Each plan `libraries.production` or `.instrumented` contains string `path` and `builtArtifact` fields. The runner fingerprints the supplied library and the actual release artifact; verify requires equal hashes, current source attribution, and an artifact at the actual release command's captured `CARGO_TARGET_DIR/release/librpf_media.so`. It cannot accept an unrelated old module by filename alone. Each plan `integrations.ID` contains string `probeAssembly`, `identity`, `resultCommandId` equal to that ID, and `defaultSource` for the default-budget case. The runner fingerprints the real probe assembly, native-generated identity, corresponding child's stdout, and optional actual default-source input. All files are referenced, never copied. Integration verification checks loaded module hash, public FFmpeg capability majors, every actual fixture hash, independent retained-lease UHD progress/budget bounds, and selected actual audio/preview observations.

The receipt checker tests consistency of recorded evidence. Manual receipts still depend on truthful executor attribution and cannot cryptographically prove that commands ran. The runner provides direct observations for its own children. Neither mode signs evidence, authenticates prior logs, establishes audibility, validates clock/raster output formats, claims WPF parity, or measures throughput. Existing initial clock/raster receipts must retain their own actual source, native module and managed-input fingerprints and assertions.
