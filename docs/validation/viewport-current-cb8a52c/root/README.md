# Independent orchestrator viewport replay

The orchestrator reviewed the four product-file forward-progress change and the cleanup-annotation supplement, then ran the full rebuilt adapter suite against current `cb8a52c2999372ba3924f997b80928fead7bf341` dependencies: 36 passed, zero failed or skipped, exit zero. All 328 source/configuration inputs and 158 runtime files passed SHA256 guards before and after execution. The rebuilt adapter and its test-runtime copy share SHA256 `9b6ae2afb071634872b8094d8655b5bfdd6af513a9d8029e69fe9e49aa3ba023`.

The deterministic tests exercise the actual managed actor through an injected native boundary. They establish forward progress under continuing compatible requests, target/lifetime fences, queued recovery, and original-error preservation through cleanup failures. They do not establish hardware rendering, GPU timing, physical input, Windows/macOS execution, packaged SDK behavior, or a universal performance ranking. Historical negative pairs retain their own source/runtime attribution.

The accepted replay command, from `/dev/shm/rpf-viewport-admission-cb8a52c` after environment activation, was:

```sh
dotnet tests/RPF.Viewport.Rust.Tests/bin/Release/net10.0/RPF.Viewport.Rust.Tests.dll --results-directory /workspace/ReactivePresentationFoundation/artifacts/viewport-cb8a-root-verification/results --report-trx
```

The raw TRX is archived unchanged with a `.txt` suffix. The generated HTML runner report remains local and is not a product artifact.
