# Shell integration: taskbar item and jump list

This page describes what `Window.TaskbarItemInfo` and `JumpList` do on each platform. WPF applies them through the Windows 7 taskbar interfaces; RPF applies them through a backend that the platform host installs.

## How it is wired

`RPF.Presentation.PresentationRuntime` has two RPF-only properties, in the `RPF.Presentation` namespace:

- `TaskbarItemBackend` (`ITaskbarItemBackend`) opens one `ITaskbarItemSession` for a window that is shown.
- `JumpListBackend` (`IJumpListBackend`) begins an `IJumpListSession` that receives the categories of a jump list, and records recent files.

The interfaces are public because the framework and the platform hosts are separate assemblies. They are additive and are not part of the WPF API surface. A platform host installs its backends when it initializes (`WindowsWpfBootstrap.Initialize`, `LinuxWpfBootstrap.Initialize`, `MacWpfBootstrap.Initialize`); a backend that is already set is kept.

### Framework behaviour (all platforms)

- `Window.TaskbarItemInfo` is applied when the window is shown, which is when its taskbar button exists. WPF applies it when the `TaskbarButtonCreated` message arrives, which also happens again after the shell restarts; a backend asks for the same with `ReapplyRequested`.
- After that, each change reaches the backend alone, as in WPF: `ProgressState` and `ProgressValue` apply the progress, `Overlay`, `Description` and `ThumbnailClipMargin` apply their part, and any change of `ThumbButtonInfos`, including a change inside one `ThumbButtonInfo`, applies the buttons. Replacing the item applies the new item; setting it to null clears what the old one applied.
- The thumbnail clip is reported in device-independent units, relative to the client area. A margin that covers the client area gives an empty rectangle, which is different from no clip. A minimized window keeps its clip.
- A click reported by the backend raises `ThumbButtonInfo.Click` and runs its command, on the thread of the window. `IsEnabled` of a button follows `CanExecute` of its command, as in WPF.
- The values are coerced as in WPF: `ProgressValue` is limited to 0 to 1 (NaN is 0), an undefined `ProgressState` is `None`, a `ThumbnailClipMargin` with a negative, NaN or infinite side is no margin, and a thumbnail button description is shortened to 259 characters.
- `JumpList` follows the logic of WPF: tasks without a title are separators and only valid in the tasks category, a `JumpPath` must name an existing file or folder, an item that the user removed earlier is rejected with `RemovedByUser`, items are grouped by `CustomCategory` and keep their order, the backend may reject items (`InvalidItem`, `NoRegisteredHandler`), `JumpItems` is replaced by the accepted items, and `JumpItemsRejected` and `JumpItemsRemovedByUser` are raised after the list was handed over. A backend that fails makes the list reject everything instead of throwing.
- With no backend installed, `Apply` rejects every item with `InvalidItem` and empties the list, which is what WPF does on a Windows version without jump lists. `AddToRecentCategory` validates its argument and does nothing else. The attached property, `BeginInit`, `EndInit` and `Apply` follow WPF, including the exceptions for nesting `BeginInit`, an unbalanced `EndInit` and applying inside an initialization block.

## Windows

The backends call `ITaskbarList3` and `ICustomDestinationList` through function pointers on the COM tables, with no runtime COM marshalling, so they are Native AOT compatible.

- Progress: `SetProgressState`, and `SetProgressValue` in thousandths for the states that show a value.
- Overlay: `SetOverlayIcon`. The image is turned into an icon with the same conversion as the window icon, which reads raster images only.
- Description: `SetThumbnailTooltip`. Thumbnail clip: `SetThumbnailClip`, in pixels with the DPI of the window.
- Thumbnail buttons: seven hidden buttons are registered with `ThumbBarAddButtons`, then `ThumbBarUpdateButtons` sets them (`THBF_*` flags as in WPF: collapsed is hidden, hidden is disabled without background and icon). Clicks arrive as `WM_COMMAND` with `THBN_CLICKED` through a window subclass (`SetWindowSubclass`), which also watches the registered `TaskbarButtonCreated` message to apply everything again. `ChangeWindowMessageFilterEx` lets both messages through for an elevated process.
- Jump list: `ICustomDestinationList.BeginList` returns the items removed by the user, tasks become `IShellLinkW` objects with `PKEY_Title` or `PKEY_AppUserModel_IsDestListSeparator`, paths become `IShellItem`, categories go through `IObjectCollection` and `AddUserTasks` or `AppendCategory`. A category that fails with `DESTS_E_NO_MATCHING_ASSOC_HANDLER` is offered again without its paths, which are rejected with `NoRegisteredHandler`. The explicit application user model ID of the process is respected. Recent files use `SHAddToRecentDocs`.
- The WPF retry timer for an unresponsive Explorer is not ported. A failed call is ignored and the next change applies the state again.

## Linux

The launcher entry specification `com.canonical.Unity.LauncherEntry` is used over the session bus (GNOME Dash to Dock, KDE Plasma and Unity read it). The bus is opened when the first value is published, without blocking the caller, and a missing bus switches the integration off.

- The entry is identified by the desktop file ID: the environment variable `RPF_DESKTOP_FILE_ID` (an RPF option), else the file name in `GIO_LAUNCHED_DESKTOP_FILE`, else the name of the program (the application ID of its Wayland windows), always with the `.desktop` extension.
- Progress: `None` hides the bar; `Normal` and `Paused` show the value; `Error` shows the value and sets `urgent`; `Indeterminate` shows the bar with no value, because the launcher has no indeterminate state. All windows share the one entry; the last change wins.
- Jump list: the desktop entry specification cannot change `Actions` at run time, so the tasks are exported as a `com.canonical.dbusmenu` object at `/com/rpf/jumplist` and its path is published in the `quicklist` property. Custom categories are shown as a disabled heading with their items, separated by lines, in the order they were declared, and the tasks come last. Choosing an item (`Event` with `clicked`) starts the task as a new process with its arguments and working directory, or opens a path with `xdg-open`.
- Recent files: `AddToRecentCategory(string)` adds the file to `recently-used.xbel` below `XDG_DATA_HOME` (or `~/.local/share`) as the desktop bookmark specification describes, with the application and a use count. The file type is recorded as `application/octet-stream`. Recent tasks have no place in that list and are ignored.
- No equivalent: overlay icon, thumbnail text, thumbnail clip, thumbnail buttons, the frequent and recent categories of the launcher, and removal of items by the user (so `JumpItemsRemovedByUser` is never raised).

## macOS

The dock backends are installed by `MacWpfBootstrap.Initialize` (`MacShellIntegration`) unless the host already set its own. They compile against the macOS binding reference like the rest of the Cocoa host and have not run on a Mac. Every rule that needs no operating system is a plain type under `Platforms/macos-keys` with tests on Linux; see also [macOS host](macos-host.md).

### Taskbar item: the dock tile

`MacTaskbarBackend` opens one `MacTaskbarSession` per window. All windows share the one `NSDockTile` of the application, so the last change wins, and a session that ends takes back only what it applied.

- Progress: a bar is drawn into the `contentView` of the dock tile (`MacDockTileView`), over the icon of the application, along the bottom edge. The mapping (`MacDockProgress`):

  | `TaskbarItemProgressState` | Bar |
  | --- | --- |
  | `None` | no bar |
  | `Normal` | the value, in the system blue (the green of Windows has no macOS counterpart) |
  | `Paused` | the value, in the system yellow |
  | `Error` | the value, in the system red, and the dock icon bounces once (`requestUserAttention:` with the critical type) until the application becomes active; the request is withdrawn when the state changes |
  | `Indeterminate` | the whole track filled with moving diagonal stripes (a timer redraws the tile 20 times per second while this state is shown) |

  `ProgressValue` is limited to 0 to 1 (NaN is 0). `MacDockGeometry` places the track and the fill, and `MacStripes` the stripes.
- Overlay: the image is read with the same conversion as the window icon (raster images only) and drawn over the application icon in the bottom right corner, above the progress bar, at 40 percent of the tile.
- Description: the description is a long tooltip on Windows, which a badge cannot show. It becomes the `badgeLabel` of the dock tile only when it is a count or other short text, at most six text elements after trimming (`MacBadgeText`); anything longer, and an empty description, removes the badge. A sentence clipped to six characters would mislead, so it is not shown.
- No equivalent: thumbnail clip and thumbnail buttons. The dock shows no thumbnail of a window, so `ThumbButtonClicked` and `ReapplyRequested` are never raised.

### Jump list: the dock menu

`MacJumpListBackend` installs an application delegate (`MacApplicationDelegate`) whose `applicationDockMenu:` returns the menu built from the last committed jump list. AppKit adds its own commands below it.

- Layout (`MacDockMenuPlan`): custom categories appear inline, each as a disabled heading row followed by its items, in the order they were declared; the tasks come last; groups are separated by lines; a task without a title is a line. Submenus were not used because every item stays one click away when the menu opens, and the Linux quicklist uses the same layout.
- A row for a task shows its title, a row for a path shows the name of the file or folder. Icons are not drawn.
- Choosing a row starts the task as a new process with its arguments and working directory, or opens the path with `/usr/bin/open`. The process start code is shared with the Linux backend (`RPF.Platform.JumpItemLauncher`, which picks `open` or `xdg-open`).
- Rejected items: a task without a title in a custom category is `InvalidItem`; a path that no application can open (`NSWorkspace` finds no application for its URL, and it is not a folder) is `NoRegisteredHandler`. Items removed by the user cannot be detected, so `JumpItemsRemovedByUser` is never raised.
- Recent files: `AddToRecentCategory(string)` and `JumpList.AddToRecentCategory` call `NSDocumentController.noteNewRecentDocumentURL:`. Where macOS shows that list (the Open Recent menu, the recent items of the Apple menu) is decided by the system. A recent task has no place in that list and is ignored. `AppendKnownCategories` adds nothing, because the dock keeps no frequent or recent category of its own.
- If the host application already set an `NSApplication` delegate, no method can be added to it: `Begin` then returns no session and `JumpList.Apply` rejects every item with `InvalidItem`.

Not verified on a Mac: the appearance of the bar and the badge, the bounce, the menu in the dock, and the notification when the delegate is set after the application started.

## Not done

- `WindowChrome` is covered by [window chrome](window-chrome.md).
- Decided on 6 December 2026: on Linux and macOS the `TaskbarItemInfo` values `Overlay`, `Description`, `ThumbnailClipMargin` and `ThumbButtonInfos` are accepted and have no effect, because the desktops have no equivalent (`com.canonical.Unity.LauncherEntry` carries progress and a count only). `JumpList` has no frequent or recent category on those platforms and does not report items the user removed. RPF adds no surface beyond WPF for these.

Verified on Linux. Not verified on Windows or macOS.
