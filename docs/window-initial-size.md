# Initial window dimensions

On Windows on 7 December 2026, the folder chooser workspace was opened from two existing .NET 11 showcase snapshots on the same display. The shared `FolderDialogWindow.cs` sets `Width = 720` and `Height = 780`; the matching portable PDBs record the same SHA-256 for that source in both binaries and the current checkout. The WPF 11 window's reported outer bounds were 720 × 780 pixels. The RPF snapshot's outer bounds were 736 × 819 pixels, an excess of 16 × 39 pixels. The screenshots are retained locally at `C:/Temp/rpf-wpf-folder-compare-1207.png` and `C:/Temp/rpf-portable-folder-compare-1207.png`.

The RPF snapshot used the locally packed framework from the `88677ac75` worktree with its then-current local overlay. The WPF snapshot was built separately. Only the folder-window source and its shutdown companion were checked against their matching PDBs; this comparison does not establish that all application or framework inputs match the current checkout. The snapshot also predates the scroll-content margin repair, so the extra content margin visible in the RPF screenshot is already addressed separately by [the scroll-viewer fix](scroll-viewer-content-margin.md).

The native creation contract takes client dimensions. The managed host now
requests explicit outer dimensions before showing when the backend can report
outer bounds, retains client dimensions for layout, and publishes normal outer
dimensions to the window properties. On Windows, the current-source native
tests cover explicit dimensions with direct `Show` and `EnsureHandle`, all
three `SizeToContent` modes, and one content-sized minimum width. Twelve WPF
11 oracle tests include the corresponding observations. The Windows and Fedora
managed host suites cover client layout and a backend without outer placement
support.

This is bounded coverage, not complete `Window` parity. Wayland compositor
decoration and initial configure behavior, native Fedora and macOS sizing,
non-normal states, DPI changes, additional constraints, custom chrome, physical
input and broader visual parity remain unverified. The performance comparison
and its limitations are recorded in the [window creation benchmark](../benchmarks/RPF.ModalTextInput.Benchmarks/README.md).

The [upstream WPF window implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs#L4218-L4246) reads the outer window bounds on a native size change and publishes logical width and height, rather than publishing the client rectangle. That source is from the upstream main branch, not a verified match for the installed WPF 11 binary. Further release-runtime comparisons should cover minimized and maximized restore bounds, DPI transitions and the remaining constraint combinations.
