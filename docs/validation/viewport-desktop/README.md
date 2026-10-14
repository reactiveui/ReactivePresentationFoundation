# Desktop viewport validation

The [stable final run](final-stable/receipt.json) passed on Linux x64 .NET 10 with Xvfb and Mesa Lavapipe/software Vulkan. It used the final Application owner guard (`af8c7b5…`), the unchanged genuine desktop probe, and the [frozen BCL C# capture fixture](csharp-capture-tool/README.md). The [capture receipt](final-stable/capture-receipt.json) reports probe exit zero and source fingerprints stable throughout the successful run. Root captured and viewed both actual X11 phases. The probe and capture-tool strict builds finished with zero warnings and errors.

The [original probe report](final-stable/report.json) records native depth/camera pixels, exact nearest-model CPU picking, real Window.Close with one Closed and one target retirement, independent held image pixels still readable after close/provider disposal, and zero active native client threads after release. Camera movement changes the frame without additional mesh upload: both samples report **304 bytes**. Its 71 native window presentations, resource samples and upload counters are correctness observations, not display FPS, memory-performance or throughput measurements. The earlier triangle fixture's 216-byte upload remains a different test.

| Phase | Actual external X11 window | Actual same-tree Skia capture |
| --- | --- | --- |
| Baseline depth/camera | [Window PNG](final-stable/x11-baseline.png) | [Tree PNG](final-stable/baseline.png) |
| Camera moved by 1.2 | [Window PNG](final-stable/x11-camera.png) | [Tree PNG](final-stable/camera.png) |

All four are original 320×320 PNG bytes. The real window is located by its exact title with xwininfo, imported by window ID, and acknowledged before the probe proceeds. [Source and deployed binary/module identities](final-stable/execution-inputs.json), [probe build footer](final-stable/probe-build-footer.log), [capture tool build footer](final-stable/capture-tool-build-footer.log), readiness, acknowledgments, stdout/stderr and command logs preserve the actual observations. Full build-log hashes remain in the receipt; DLLs/native libraries are identified by hash and are not included here.

The first C# capture attempt is [preserved as failed history](source-drift-attempt/capture-receipt.json). Its probe exited zero and captured images, but the runtime provider source changed during execution, so the capture runner rejected source stability. Root had applied a cached-provider candidate during that attempt, then restored the original provider before the stable rerun. That failure is not counted as final validation of either provider revision.

The separate [preliminary run1 receipt](preliminary-run1/receipt.json) remains unchanged. It used the earlier Application `4e5f292…`, before the owner preflight repair, and records its own 33 presentations and source/binary identities. It is historical evidence, not a validation of the final Application. The [combined managed foundation matrix](../window-shutdown/combined-final/README.md) separately records 841 presentation, 41 media, 148 Skia and 20 adapter cases across .NET 8–11 and 226 SDK cases on .NET 10/11.

This desktop evidence is limited to Linux/Xvfb/software Vulkan. Hardware GPU execution, Windows/macOS execution, physical input, automatic SDK provider/RID deployment, broad 3D rendering/input support and WPF pixel/behavior/performance parity remain unestablished.
