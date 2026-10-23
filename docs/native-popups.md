# Portable native popup windows

`PlatformWpfWindow` implements the portable `IPopupWindowHost` contract using independent owned windows. `Popup` and `ToolTip` can use this host for placement, presentation, dismissal and keyboard delivery. The owner remains responsible for the dispatcher and closes its registered popups during teardown.

The native bridge supports owner-relative placement, monitor work-area constraints, logical-to-physical pixel conversion, nonactivating help windows and activating popup content. Repositioning retains the managed host identity. Registered popup keyboard recipients receive input only while eligible; ordinary owned windows do not become popup recipients.

Pointer handling preserves capture across a pointer exit, cancels on deactivation and rejects packets for closed hosts. Button release dispatches the control's click once. Managed tests inject packets directly and establish dispatch behavior; they do not demonstrate physical operating-system input.

## Platform validation

| Platform | Implementation | Local evidence | Remaining checks |
| --- | --- | --- | --- |
| Linux X11 | Owned borderless X11 window, work-area/DPI queries, image presentation, input and capture | Native popup tests under Xvfb, real shared-library lab presentation and six scene captures | Desktop window-manager variations, physical input, accessibility |
| Windows | Owned Win32 popup, monitor DPI, pixel presentation and UTF-16 committed text | Strict Rust cross-target checking for Windows GNU; managed protocol/input fixtures on Linux | Windows execution, native message ordering and supported MSVC builds |
| macOS | Owned Cocoa panel/view, text input protocol and Retina presentation | Rust type/lint checking for both Apple architectures with foreign Objective-C compilation bypassed in an isolated dependency copy | Apple SDK compilation, Objective-C ABI/linking and macOS execution |

Managed host fixtures pass on Linux under .NET 8, 9, 10 and 11: 116 passed and two Windows-only message-ordering checks skipped per runtime. These results establish the tested portable contracts, not complete WPF compatibility.

The macOS Rust-only check is deliberately narrower than a native build. It cannot validate Objective-C method signatures, linkage, window behavior or text input on macOS. Linux popup support currently requires X11; a native Wayland popup path remains pending.

## Compatibility limits

Standalone ownerless popups, transformed placement, transparency, animation, complete IME composition, system styling, accessibility and automation remain incomplete. The framebuffer presentation path also requires further performance measurement and integration with future GPU composition.

The interop packets use fixed-width fields and explicit size/version validation. Popup configuration and geometry packets are checked before allocation or state mutation. Invalid handles, invalid dimensions and foreign-thread access fail without treating the request as successful.

GitHub Actions credits are exhausted as of October 2026. Current validation is local; required checks on unavailable operating systems remain pending. Development commits use `[skip ci]` while hosted execution is unavailable.
