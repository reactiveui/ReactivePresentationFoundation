# Validation receipts

Each subfolder is one dated validation run. Its `README.md` is the status record: what was validated, the result, and what remains unclaimed. Raw logs, archives, binaries and hash manifests were removed; they remain in git history.

The only other files kept are those that code or documentation reads: `media-controls.json` (read by the declaration input capture tool), the report files referenced by [wpf-control-compatibility.json](../wpf-control-compatibility.json), and the two feature notes at this level.

Receipts for native media, native viewport, native window, Viewport3D desktop and dashboard native runs describe the earlier Rust engines (`rpf-media`, `rpf-viewport-native`, `rpf-window`, `rpf-native`). Those engines and the tools that drove them were replaced by managed C# code. The receipts are history. They say nothing about the current media engine, Viewport3D rasterizer or window host. For current behavior see [media](../native-media.md), [Viewport3D](../native-viewport.md) and the test projects under `tests/`.
