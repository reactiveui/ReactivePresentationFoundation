# Logical tree and document resource parity

This evidence records one shared WPF source tree running as native Microsoft WPF and Portable RPF on Windows, then as pure Portable RPF through WSL2 Linux. The sample exercises a real `FlowDocument -> Section -> Paragraph -> Span -> Run` hierarchy rather than a synthetic tree.

## Scenario

The initial receipt verifies logical traversal, the `Run` string child, named lookup, the public parent chain, and a live resource resolved from the Window through the RichTextBox formatting owner. The full receipt then verifies nearer resource precedence, live replacement, removal from the original inline collection, reparenting to a second document, retirement from the old root, and resolution from the new document.

| Host | Rendering path | Initial | Full scenario | Evidence |
| --- | --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS | PASS | [initial](windows-wpf-initial.png), [full](windows-wpf-full.png) |
| Windows | Portable RPF | PASS | PASS | [initial](windows-rpf-initial.png), [full](windows-rpf-full.png) |
| WSL2 Linux | Portable RPF, X11 forced | PASS | PASS | [initial](linux-x11-initial.png), [full](linux-x11-full.png) |
| WSL2 Linux | Portable RPF, native Wayland forced | PASS | PASS | [initial](linux-wayland-initial.png), [full](linux-wayland-full.png) |

Every full receipt reports `stage=3`, `named=True`, and `inactive-clear=True`, with the expected purple resource identity and foreground after reparenting.

## Build provenance

- SDK: .NET `11.0.100-rc.2.26504.105`.
- Linux host: Ubuntu 24.04 under WSL2 kernel `6.6.87.2-microsoft-standard-WSL2`.
- Windows native WPF: packaged sample with `RPFBackend=WindowsWpf`.
- Windows Portable RPF: source-backed validation wrapper with `RPFBackend=Portable`.
- Linux Portable RPF: the same source-backed wrapper and an isolated source compiler under `/tmp/rpf-logical-tree`.
- Compiler and sample validation: analyzers enabled on native WPF, Windows Portable RPF, the isolated WSL compiler, and the WSL Portable RPF application, all with zero warnings and errors.
- Portable lifecycle: generated `Task<int>` entry points await compatibility-host execution and provider retirement before returning the process exit code.
- X11 selection: `DISPLAY=:0` with `WAYLAND_DISPLAY` unset.
- Wayland selection: `WAYLAND_DISPLAY=wayland-0` with `DISPLAY` unset.
- Linux native host: the output copy matched `native/rpf-window/target/x86_64-unknown-linux-gnu/release/librpf_window.so` by SHA-256.

The Linux build used one MSBuild node and isolated `obj`, `bin`, and generator cache roots. This avoids sharing generated source or NuGet restore state between Windows and WSL2.

## Issues resolved during validation

- `FrameworkContentElement.SetResourceReference` now bridges resource lookup through the RichTextBox formatting owner while retaining WPF-compatible public logical ancestry.
- source-SDK builds now copy the RID-specific native window host through normal build and publish item pipelines.
- generated template `#line` mappings are relative to the actual output location, so relocating `BaseIntermediateOutputPath` no longer breaks compilation.
- generated portable entry points now await dispatcher shutdown and provider retirement, preserving the first application failure while still completing cleanup.
- custom CLR literals infer their value type from an assignment-shaped expression, preserving write-only property compatibility without reflection or an accidental getter read.
- the WSL wrapper imports each project's nearest repository properties while keeping Linux state out of the Windows checkout's `obj` and `bin` trees.

## Scope boundary

The receipts prove behavioral parity for the tested logical-tree and resource operations; they do not assert pixel-identical rasterization. WSLg X11 and native Wayland selection are covered, but other Linux compositors are not represented here. COM/OLE activation, HWND hosting, registry integration, and Windows shell integration require Windows and are intentionally documented as Windows-only rather than emulated by this portable sample.

Use [SHA256SUMS](SHA256SUMS) to verify the captured images. The analyzer-enabled build results, environment details, and matching native-host hashes are recorded in [BUILD-RECEIPTS.md](BUILD-RECEIPTS.md).
