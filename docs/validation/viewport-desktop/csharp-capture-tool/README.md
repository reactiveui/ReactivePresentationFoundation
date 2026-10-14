# Frozen C# capture fixture

These four C# files and the standalone project are the exact sources used by the successful capture tool build. This is a fixed validation fixture, with an intentionally fixed Application source guard (`af8c7b5391237cb44a922980192a8ea424bd3ad6cde6db987231c28ee59bd63f`), rather than a general future runtime tool. The [original execution inputs](../final-stable/execution-inputs.json) retain the exact six probe source hashes, runtime/shared source hashes, binary/module identities and build-log identity. No Python is required for reproduction.

Prepare the complete matching native/managed deployment with the [real probe's build instructions](../../../../tools/ViewportDesktopProbe/README.md). Use a distinct isolated runtime source directory, as in the recorded gate; this frozen capturer inventories both repository-root and runtime-root build inputs and expects those paths to remain distinct. Build the real probe with `-p:RPFViewportSourceRoot=/absolute/path/to/frozen-runtime-source` and preserve the actual completed probe build log. Select a source checkout matching the recorded input hashes for reproduction of this frozen phase; preserve its runtime sources and deployed binaries unchanged for the whole capture. Subsequent revisions produce separate evidence and do not revise this receipt.

An example, from that repository root, with an already working X11 display and installed Lavapipe driver:

```sh
dotnet run --project docs/validation/viewport-desktop/csharp-capture-tool/ViewportDesktopCapture.csproj -c Release -- --root "$PWD" --output artifacts/viewport-desktop-frozen-reproduction --probe-source "$PWD/tools/ViewportDesktopProbe" --runtime-source /absolute/path/to/frozen-runtime-source --probe-binary "$PWD/artifacts/viewport-desktop-probe/linux-x64/ViewportDesktopProbe.dll" --probe-build-log "$PWD/artifacts/viewport-desktop-probe/build.log" --display :99 --driver /absolute/path/to/lvp_icd.json --runtime-directory /absolute/path/to/writable-runtime-directory
```

Use actual local paths, a fresh output directory and your display number. The Linux sysroot library-path prefix is retained from the recorded environment; the existing `LD_LIBRARY_PATH` follows it. No display server, driver, packages or native libraries are installed by this fixture. It has no external NuGet package references and does not reference the product projects.

The guard compares first-party DLLs beside the probe with completed `.NET 10` runtime outputs under `src/RPF.Platform.Rust/bin/Release/net10.0`, except `RPF.Viewport.Rust.dll`, which comes from `src/RPF.Viewport.Rust/bin/Release/net10.0`. Refresh those deployed dependencies before launching; preserve complete native and third-party runtime payloads. The recorded final build used genuine ProjectReferences against the isolated gate and already performed that deployment refresh. Hashes are checked again before launch.

Readiness is bounded to 30 seconds. Each actual X11 title lookup and image import shares eight seconds, probe exit has 30 seconds, and forced process-tree cleanup/drain has five seconds. Acknowledgments are written only after real PNG capture. Known-pixel, camera, picking, held-lease and actor-drain assertions belong to the unchanged probe; the capturer retains its original report without rewriting it. The output includes source/binary/module/build identities, process stdout/stderr and exits, readiness, acknowledgments, four actual PNGs and success/failure receipts.

The [failed first C# attempt](../source-drift-attempt/capture-receipt.json) demonstrates that a successful probe exit and captured images do not bypass the source-stability guard. Only [the stable final receipt](../final-stable/capture-receipt.json) reports successful immutable inputs.
