# Narrow strict verifier repair

Only `GateRunner.cs` changes. The frozen parent stage is untouched; its exact 9c9c3c953c670345ecc2cd01390ae9635d8925c53ba046dfce0cfcb9119f8644 baseline is preserved under `originals`.

The caller directly awaits an extracted `WaitAndDrainAsync` before disposing its child, stdout/stderr streams and cancellation sources. The helper starts both drains inside its guarded try and explicitly awaits each separately in finally. Consequently, a failure while starting the second drain, waiting for process exit, timing out, killing/reaping, or observing Task.WhenAll still reaches both individually observed drain completions before the ownership scope can unwind. On failure it cancels pending IO before kill/reap. Existing per-stream bounds, first observed failure, raw streams, argv/environment, UTC boundaries, exit/timeout checks and all unit-test assertions remain in place.

The private `CaptureNativeInputs` stdout parameter now uses the actual `Dictionary<string, string>` type. No analyzer suppression or severity change is introduced.

Apply only the proposed file to the root's execution project after checking its original hash. `strict-repair.patch` is the narrow diff; `shaManifest.json` guards original/proposed bytes and the frozen parent manifest. Root alone compiles and executes. No build/run/test or live/gate/git mutation was performed here, so the compiler result remains pending.
