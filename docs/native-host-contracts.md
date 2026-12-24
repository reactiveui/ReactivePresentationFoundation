# Native desktop checks

The Windows x64 Release runs on .NET 11 passed 145 tests with no skips. The total includes simulated failure paths. The following checks used the operating system directly in RPF.Platform.Windows.Tests.

| Fixture | Verified behavior | Limit |
|---|---|---|
| `CursorWindowsHandleTests` | A private copy of the Windows arrow cursor stays open until disposal and the release succeeds. | The shared desktop cursor is unchanged. |
| `HostingNativeTests` | A Direct3D9Ex surface exercises D3DImage binding, dirty regions, front-buffer state, cloning and release. HwndTarget responds to a DPI message with the WPF device transforms. | The DPI transition uses a message rather than a physical monitor move. |
| `ActiveXRealControlTests` | The registered Shell.Explorer.2 control exercises OLE activation and teardown. | Control and site failures use test doubles. |
| `WindowNativeTests` | The stylus gesture status, session-ending and chrome checks compare native Windows messages with WPF. | These tests do not log off the user or exercise physical pen hardware. |
| `WindowsShellNativeTests` | The shell accepts a jump category, progress, tooltip, overlay, clipping and thumbnail toolbar updates on temporary windows. | User removal and rejection of jump items still need observation. |
| `WindowsNativeSpellingTests` | The English spelling service accepts “spelling” and suggests it for “speling”. | Retry failures are injected separately. |

The Windows automation bridge tests use controlled providers. They cannot establish independent cross-process marshaling on x86, x64 and ARM64.

The AppKit suite includes a borrowed NSCursor handle, English spelling suggestions and a modal print panel. The print check inspects the returned ticket without sending a physical print job.

## Window and AppKit results

Four additional Windows x64 Release tests passed together with no skips. A WPF 11 popup acquired native mouse capture, closed when its owner took capture and left the owner holding capture. RPF matched all three observations. A Yes/No question dialog placed Yes and the icon on the left in the default direction and reversed both under right-to-left reading with right alignment. The same tests verified RPF geometry using screen coordinates and closed only their own dialogs.

Two hidden-window checks read the Win32 system menu after maximized and normal state updates and inspected a composed region with GetWindowRgn and PtInRegion before clearing it. The tests run serially because they share the Windows backend's routing table.

The Intel and ARM64 macOS AppKit runners each passed 18 tests without skips, including borrowed NSCursor disposal, the English spelling correction, Dock update and cleanup, native keyboard source observation, logoff cancellation and both print panel cases. The accepted print ticket preserved the two requested copies in a separate ticket. These checks do not submit a job.

## Linux sessions and input

Fedora 45 passed ten LinuxSessionEndTests using private D-Bus daemons with simulated login and session services. They exercised cancellation, repeated requests and inhibitor release without ending a desktop session. Another eleven checks passed without skips, covering eight child-source helpers, two real Weston host tests and a private IBus compose sequence. These checks do not establish end-to-end child focus or GPU presentation.

On Windows and Fedora, the ink test exercised the palette notification path using an injected contrast source. It verified the actual retained stroke color, suppression and restoration of the highlighter, and preservation of the original stroke attributes. Neither desktop theme was changed.

The macOS ARM64 and Linux managed runs exercise ActiveXHost with no provider. The host rejects control construction with PlatformNotSupportedException. Windows separately exercised real OLE lifetime and simulated failures. The macOS ARM64 bitmap contract suite passed 798 tests including both exhaustive gray cubes. The three skipped system ICC comparisons are specific to the Windows color service.
