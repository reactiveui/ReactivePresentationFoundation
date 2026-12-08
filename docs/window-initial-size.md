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

On 8 December, a scripted compositor test on Fedora 45 with .NET 11 exposed an
additional Wayland issue. After a toplevel size proposal of 80 × 80 was applied,
raising and then relaxing the minimum size left the window at 100 × 100. A
subsequent surface-only configure incorrectly restored the old 80-pixel width.
The [xdg-shell protocol](https://wayland.app/protocols/xdg-shell) permits a
configure sequence containing only `xdg_surface.configure`. The Wayland
handler acknowledges surface-only sequences without replaying the previous
role proposal and marks popup proposals as pending. Four focused Fedora .NET 11
scripted configure tests passed before the subsequent maximized-state changes,
including the regression and a popup size proposal. Wider verification remains
open.

Source review also found that the toplevel configure handler previously updated
`IsMaximized` as soon as the role event arrives, before the corresponding surface
configure commits the batch. The handler now retains that state
until the surface configure. After the upstream update, the Fedora Wayland suite
passed 262 tests with six compositor-dependent skips on each of .NET 10 and
.NET 11; Windows .NET 10 and .NET 11 each passed 239 with 31 skips. Some Fedora
environment-dependent tests return early. Broader behavior and
performance verification remains open.

A separate source review identified a potential stale restore-size request
when a pending maximize proposal is replaced by a normal proposal and the
application changes the requested size between them. A regression
test initially failed on Fedora .NET 11, returning the earlier width of 120
instead of the later width of 140. The corrected handler now passes it.
Review also identified a subsequent maximize followed by an unspecified-size
restore as an additional case: clearing the stale request alone would not retain
the latest requested width. A second regression initially returned 120 instead
of 140 and now passes with the corrected handler. It also passes scripted
zero-size and mixed-axis restore, activation, fullscreen and constraint cases.
On Fedora 45, headless Weston runs on .NET 10 and .NET 11 also maximized a
mapped window, presented a frame at its maximized dimensions and restored its
original normal dimensions; the test then presented the restored frame. The
full Wayland suite passed 269 tests with one keyboard-dependent skip on each
runtime under headless Weston. An earlier run crashed Weston when the popup
tests created popups before presenting their owners; mapping the owners first
made the isolated popup and subsequent full runs pass. Production handling of
an unmapped owner remains unverified. Other compositors and WPF comparison
remain unverified.

The [upstream WPF window implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs#L4218-L4246) reads the outer window bounds on a native size change and publishes logical width and height, rather than publishing the client rectangle. That source is from the upstream main branch, not a verified match for the installed WPF 11 binary. Further release-runtime comparisons should cover minimized and maximized restore bounds, DPI transitions and the remaining constraint combinations.
