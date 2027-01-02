# File dialogs

[Docs](../README.md) > [Controls](README.md) > File dialogs

**In one line:** file dialogs let the user pick a file or folder with the system's own window.

RPF has `OpenFileDialog`, `SaveFileDialog` and `OpenFolderDialog` in the `Microsoft.Win32` namespace.

## Open a file

```csharp
var dialog = new OpenFileDialog
{
    Title = "Open a note",
    Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
};

if (dialog.ShowDialog(this) == true)
{
    editor.Text = await File.ReadAllTextAsync(dialog.FileName);
}
```

`ShowDialog` returns `true` when the user accepts. Use `await` to read the file, so the window stays responsive.

![An open-file dialog titled "Open a note", with its folder list, file list, file name box, filter list, Open button and Cancel button labeled.](../images/controls/file-dialogs-open-parts.jpg)

## Save a file

```csharp
var dialog = new SaveFileDialog
{
    FileName = "note",
    DefaultExt = ".txt",
    Filter = "Text files (*.txt)|*.txt",
};

if (dialog.ShowDialog(this) == true)
{
    await File.WriteAllTextAsync(dialog.FileName, editor.Text);
}
```

`SaveFileDialog` asks before it replaces a file, because `OverwritePrompt` is `true`.

## Pick a folder

Use `OpenFolderDialog`. Older WPF apps borrowed the Windows Forms `FolderBrowserDialog`, or tricked a file dialog into choosing a folder. You do not need either.

```csharp
var dialog = new OpenFolderDialog { Title = "Choose a backup folder", Multiselect = false };

if (dialog.ShowDialog(this) == true)
{
    backupPath.Text = dialog.FolderName;
}
```

## Choose file types

A filter is pairs of text separated by `|`: a label, then a pattern. Separate several patterns with `;`.

```csharp
dialog.Filter = "Pictures|*.png;*.jpg|All files|*.*";
```

## Pick several files

```csharp
dialog.Multiselect = true;
if (dialog.ShowDialog(this) == true)
{
    foreach (var path in dialog.FileNames)
    {
        Import(path);
    }
}
```

## Most used members

| Member | What it does |
| --- | --- |
| `FileName`, `FileNames` | The chosen files. |
| `FolderName`, `FolderNames` | The chosen folders. |
| `SafeFileName` | The file name without its folder. |
| `InitialDirectory` | The folder shown first. |
| `Title` | The dialog title. |
| `Filter`, `FilterIndex` | The file type choices. |
| `DefaultExt`, `AddExtension` | The extension added to a typed name. |
| `CheckFileExists`, `CheckPathExists` | Reject names that do not exist. |
| `OverwritePrompt`, `CreatePrompt` | Questions before saving. |
| `Multiselect` | Allow several choices. |

## Observe it reactively

This example keeps the dialog open if the chosen file is empty.

```csharp
using ReactiveUI.Primitives;

var dialog = new OpenFileDialog();
using var check = dialog.ObserveFileOk()
    .Subscribe(e => e.Cancel = new FileInfo(dialog.FileName).Length == 0);

var accepted = dialog.ShowDialog(this) == true;
```

`ObserveFileOk()` and `ObserveFolderOk()` report each time the user accepts, before the dialog closes. Set `Cancel` to keep it open.

## Dialogs on each platform

With the `Portable` backend:

| Platform | Open and save | Folder |
| --- | --- | --- |
| Windows | Windows dialog | Windows dialog |
| Linux | GTK 3 dialog | GTK 3 dialog |
| macOS | Open and Save panels | macOS panel |

> [!WARNING]
> **Watch out: GTK 3 on Linux.** Linux needs the [GTK](../platform/linux.md) 3 library. Without it, showing a dialog throws `PlatformNotSupportedException`.

## Check which options differ by system

These apply to the `Portable` backend.

| Property | What it does | Where it differs |
| --- | --- | --- |
| `ClientGuid` | Remembers the last folder for this ID. Use one ID for each purpose. | On Linux, RPF stores the folder itself. |
| `AddToRecent` | Adds the choice to the system's recent list. The default is `true`. | On macOS, the panels register accepted files and folders with AppKit after selection succeeds. For a folder panel, disabling this option leaves private `ClientGuid` history enabled. |
| `ForcePreviewPane` | Shows the preview pane. | It works only on Windows. |
| `ShowReadOnly`, `ReadOnlyChecked` | Show a checkbox and report the choice. Both default to `false`. | Only the macOS Open panel shows the checkbox. Your app decides how to use the choice. |

## Know the limits

- On GTK 3, RPF uses the sidebar's registration indexes to keep application shortcuts in order even when folder details arrive asynchronously. This depends on the GTK 3 sidebar widget and its row metadata. Choosers without that widget retain their native order.
- GTK captures the title, selection mode, link handling, hidden-item visibility, client identifier and recent-history preference when the dialog opens. Changes to these settings during the modal wait apply the next time you show the dialog.
- GTK snapshots `CustomPlaces` arrays, lists (`List<FileDialogCustomPlace>`) and observable collections when showing the dialog. Edits during lookup apply to the next showing. Custom list implementations still run callbacks lazily on the caller thread. Avoid changing those collections during enumeration.
- Closing a GTK dialog stops shortcut resolution between known-folder, environment, home directory and filesystem lookups. A synchronous call already in progress may run until the operating system returns. GTK discards its result. If both shortcut workers are still busy with closed dialogs, GTK can omit pending shortcuts for this showing so the chooser stays usable.
- In the GTK folder chooser, press Enter on an existing folder to navigate into it. Choose **Select** to accept. With the default link handling, the returned folder path omits trailing separators except at the filesystem root.
- On Windows and GTK, setting `OpenFolderDialog.ValidateNames` to `false` still requires an existing folder. An ordinary file or a missing path will not trigger `FolderOk`. For an absolute path whose last component contains `*` or `?`, GTK first checks the literal Unix name. If it is absent, GTK selects the existing parent folder as Windows does. Relative names stay literal. An existing file, dangling link or lookup error will not cause GTK to select the parent.
- Keyboard shortcuts and recent-folder integration depend on the desktop.
- On Unix, give custom places and starting folders as absolute paths.

## Go deeper

The [dialog types](../reference/presentation-framework-other-namespaces.md) are `OpenFileDialog`, `SaveFileDialog` and `OpenFolderDialog`.

### How it works

`ShowDialog` blocks until the dialog closes. The owner window takes no input meanwhile. RPF then uses one of these:

| Platform | Open and save | Folder |
| --- | --- | --- |
| Windows | `IFileDialog` shell dialog | `IFileDialog` shell dialog |
| Linux | GTK 3 chooser | GTK 3 chooser in an RPF dialog |
| macOS | `NSOpenPanel` and `NSSavePanel` | `NSOpenPanel` |

Without an owner, Windows uses the active window. Linux and macOS use the active or main window of the app.

On Wayland, RPF uses [xdg-foreign](https://wayland.app/protocols/xdg-foreign-unstable-v2) to tell the compositor which window owns the GTK chooser. If the compositor lacks this protocol, RPF still blocks input to the owner and restores it when the chooser closes. The compositor can place the chooser independently of its owner.

### What happens on accept

1. `AddExtension` adds an extension to a name that has none.
2. The path is checked.
3. The save dialog asks the `CreatePrompt` or `OverwritePrompt` question.
4. `FileOk` or `FolderOk` is raised.

On Linux, step 1 also turns the name into a full path and follows links. Set `ValidateNames` to `false` on Linux and steps 1 to 3 are skipped. No overwrite question appears then.

`DefaultExt` is tried before the patterns of the selected filter. With `CheckFileExists`, the first extension that names a real file wins.

> [!WARNING]
> **Watch out: errors in `FileOk` are swallowed.** An exception from a `FileOk` or `FolderOk` handler does not reach your code. The dialog closes and the earlier names are kept.

### Every option

| Property | Default | Notes |
| --- | --- | --- |
| `CheckFileExists` | `true` to open, `false` to save | |
| `CheckPathExists`, `AddExtension`, `ValidateNames` | `true` | |
| `DereferenceLinks` | `true` | Returns the link target. |
| `AddToRecent` | `true` | |
| `ShowHiddenItems` | `false` | All systems use it. |
| `FilterIndex` | 1 | Counts from 1. |
| `OverwritePrompt`, `CreateTestFile` | `true` | Save only. The test checks that you can write. |
| `CreatePrompt` | `false` | Save only. |
| `RestoreDirectory` | `false` | Passed to the Windows dialog. |
| `Multiselect` | `false` | Open and folder. |

`InitialDirectory`, `DefaultDirectory`, `RootDirectory`, `CustomPlaces` and `ClientGuid` set where the user starts and can go.

`Reset()` does not clear `CreatePrompt`, `ShowReadOnly` or `ReadOnlyChecked`.

### macOS details

Call `ShowDialog` on the main thread. RPF shows a sheet on the owner or an application-modal panel without one. The dispatcher keeps running. RPF displays `Title` as the panel message. The existing parent of an absolute `FileName` takes priority over `InitialDirectory`, then `DefaultDirectory`. Otherwise AppKit picks the folder. Save fills in the name field. Open may ignore a suggested name.

The filter menu counts from 1. An out-of-range index selects the first row. The menu maps patterns such as `*.png;*.jpg` to macOS content types. Select `*.*` to show all files. The places menu lists available `CustomPlaces` folders. RPF resolves shortcuts and checks files synchronously. Open returns the selected paths in panel order. `FileName` is the first path, and the safe names omit the folder.

RPF checks names, paths, links and save prompts before `FileOk`. Setting `ValidateNames` to `false` skips those managed checks and extension insertion. Canceling the event restores the previous names, filter index and visible read-only choice and reopens the panel. Canceling the panel returns `false`. Hosts can replace `PresentationRuntime.FileDialogService` before showing a dialog.

> [!IMPORTANT]
> **Limit on macOS.** Open selects existing files even with `CheckFileExists` off. Both panels require a real folder even with `CheckPathExists` off. AppKit can still validate names and ask before replacing a file with `OverwritePrompt` off. Open follows Finder aliases according to `DereferenceLinks`. Save has no alias switch. AppKit can resolve links during navigation.
>
> Content types can include related extensions. Complex wildcards and compound suffixes allow all types. Save also allows all types when a native suffix could override the managed extension rules. File panels ignore `RootDirectory` and `ClientGuid`.

### Linux details

- The dialog shows local files only.
- An open dialog with `CheckFileExists` and `Multiselect` both `false` looks like a save dialog, so the user can type a new name.
- Filters ignore letter case.
- `ClientGuid` folders are saved under `$XDG_STATE_HOME/RPF/dialog-state`, or `~/.local/state` when that is not set.

### Exceptions

| Exception | Condition |
| --- | --- |
| `ArgumentException` | `Filter` does not have label and pattern pairs. |
| `InvalidOperationException` | Managed extension processing encounters a filter index past the last pair. The macOS menu falls back to the first pair. |
| `InvalidOperationException` | The dialog was created on another thread, or the session is not interactive. |
| `InvalidOperationException` | The owner window has no native window, or Linux has no display. |
| `InvalidOperationException` | macOS has no registered file dialog service, the owner belongs to another backend, or the caller is off the main thread. |
| `InvalidOperationException` | `OpenFile()` is called with no file name. |
| `PlatformNotSupportedException` | GTK 3 cannot be loaded. |

On Linux, all file dialogs in an app must use the same UI thread.

### Source

- `src/RPF.PresentationFramework/Microsoft/Win32/FileDialog.cs` and `FileDialog.Selection.cs`
- `src/RPF.PresentationFramework/Microsoft/Win32/GtkFileDialog.cs`
- `src/RPF.PresentationFramework/Microsoft/Win32/WindowsFolderDialog.cs`
- `src/RPF.Platform/Platforms/macos/MacFolderDialog.cs`
- `src/RPF.Platform/Platforms/macos/MacFileDialogService.cs` and `MacFileDialogAccessory.cs`
- `src/RPF.Platform/Platforms/macos-keys/MacFileFilter.cs`

## See also

- [MessageBox](message-box.md)
- [Platform notes](../platform/README.md)
