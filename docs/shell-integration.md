# Shell integration: taskbar item and jump list

This page describes what `Window.TaskbarItemInfo` and `JumpList` do on each platform. WPF applies them through the Windows 7 taskbar interfaces; RPF applies them through a backend that the platform host installs.

## How it is wired

`RPF.Presentation.PresentationRuntime` has two RPF-only properties, in the `RPF.Presentation` namespace:

- `TaskbarItemBackend` (`ITaskbarItemBackend`) opens one `ITaskbarItemSession` for a window that is shown.
- `JumpListBackend` (`IJumpListBackend`) begins an `IJumpListSession` that receives the categories of a jump list, and records recent files.

The interfaces are public because the framework and the platform hosts are separate assemblies. They are additive and are not part of the WPF API surface. A platform host installs its backends when it initializes (`WindowsWpfBootstrap.Initialize`, `LinuxWpfBootstrap.Initialize`); a backend that is already set is kept.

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

Not implemented. The macOS bindings (`Microsoft.macOS`) are not available on the machine this work was done on, so `NSDockTile`, the dock menu and the recent documents list could not be compiled, and code that was never compiled is not delivered. On macOS no backend is installed: `Window.TaskbarItemInfo` keeps its value and does nothing, and `JumpList.Apply` rejects every item.

## Not done

- `WindowChrome`: `GlassFrameThickness`, `NonClientFrameEdges`, `UseAeroCaptionButtons` and `SacrificialEdge` still do not reach any window host. The caption height, resize border, corner radius and non-client hit testing are as before.

Verified on Linux. Not verified on Windows or macOS.
