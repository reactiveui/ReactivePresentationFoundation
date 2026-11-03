# File and folder dialogs

`OpenFolderDialog` has a partial implementation using GTK on Linux, a Windows Shell picker, and an initial Cocoa panel on macOS. It exposes folder names, multiple selection and the cancellable `FolderOk` event. On Linux, `DereferenceLinks` resolves a selected directory symbolic link to its final target before `FolderOk`; when disabled, the selected link path is retained. GTK and Cocoa use `RootDirectory` as a fallback initial directory but do not reproduce the Windows navigation tree; folder name-validation options also need further parity work. Windows folder dialogs forward the owner HWND when the host exposes it; a native Windows test verifies Shell ownership. The inventory entry remains open until the missing platform behavior and verification are complete.

The Cocoa implementation is cross-compiled but has not been run on macOS. `MacWpfBootstrap.Initialize()` registers the additive `RPF.Presentation.IFolderDialogService` through `PresentationRuntime.FolderDialogService`. A custom platform service receives the managed owner and a callback to submit each complete tentative selection; it must call that callback before returning success. Services can use `PresentationRuntime.PumpApplicationWindows()` while running a nested native loop. The Cocoa panel attempts a sheet for an owned window and reopens after a rejected selection. An ownerless panel is currently modeless with respect to other native windows. Sheet behavior, selection retention, and dispatcher integration need native verification. With `DereferenceLinks` enabled, selected paths that remain directory symbolic links are resolved to their final targets before `FolderOk`; Cocoa's treatment of selected symbolic links and Finder aliases in both modes still needs native verification. An explicit `ClientGuid` remembers the first accepted folder within the current process; an existing `InitialDirectory` takes precedence, and an existing `FolderName` currently takes precedence over remembered state. WPF handles `FolderName` as a separate name hint, so its exact interaction still needs native comparison. Cocoa's client state is not durable and does not include the full Windows dialog state. `RootDirectory` does not restrict navigation or selection and is not a filesystem security boundary. Custom places, the Windows navigation tree, recent-history control and name validation do not yet match WPF. macOS file-open and save dialogs do not use this folder service.

`RPF.Presentation.IWin32WindowHost` is an additive optional host capability exposing a borrowed `WindowHandle`. It returns the current Windows HWND, or zero when unavailable or closed. `PlatformWpfWindow` resolves its opaque backend identity through the Windows backend rather than casting the identity to a pointer. Common dialogs capture the handle before modal-entry callbacks, matching WPF's ordering. Custom hosts can implement the capability; existing hosts continue to pass zero. Read the handle on the host thread immediately before use and never retain it across callbacks or destroy it.

The Windows folder picker follows WPF's result contract: a failed native `IFileDialog.Show` result yields `false`, while a successful HRESULT yields `true`. Managed failures captured during dialog callbacks are rethrown after native cleanup.

RPF supplies `Microsoft.Win32.OpenFileDialog` and `SaveFileDialog` in the canonical `PresentationFramework` assembly, together with their `FileDialog`, `CommonItemDialog` and `CommonDialog` bases. Existing C# and XAML can retain their WPF namespaces. Use `RPF.Sdk`, `UseWPF=true` and `RPFBackend=Portable`; the [SDK migration fixture](../validation/FileDialogs/README.md) keeps application C# and XAML unchanged.

On Fedora, install the GTK 3 runtime (`sudo dnf install gtk3`). The backend uses the system GTK file chooser through C# interop; it requires an accessible X11 or Wayland display. GTK was already installed on the Fedora 45 validation machine. No external dialog executable is required.

```csharp
var dialog = new Microsoft.Win32.OpenFileDialog
{
    Filter = "Text documents|*.txt;*.md|All files|*.*",
    Multiselect = true
};
if (dialog.ShowDialog() == true)
{
    foreach (var file in dialog.FileNames)
        Console.WriteLine(file);
}
```

Open supports multiple selection, safe names, read streams, filters, extension handling and file/path validation. Save supports create/overwrite confirmation and write-access probing. Merely accepting a save dialog does not create or truncate the selected destination; `OpenFile()` performs the write operation. `FileOk` can veto a selection; cancellation or an exception restores the previous filenames and filter index. File arrays are defensive copies. Filters accept semicolon-separated patterns and match without case sensitivity, including extensionless names for `*.*`.

Dialog calls enforce construction-thread affinity. The first GTK dialog also establishes the process's GTK thread. A nested dispatcher loop keeps the application responsive. A managed owner is disabled during the dialog and restored afterward, including changes to its enabled-state binding. Hidden explicit owners are rejected. Native window-manager transient parenting to the Rust-hosted owner, Windows HWND/COM hooks and equivalent native z-order behavior are not implemented or certified.

`InitialDirectory`, `DefaultDirectory`, initial filenames, hidden-file visibility and existing-folder custom places are supported. Known-folder shortcuts resolve where a corresponding Linux special folder exists; unsupported locations are omitted. `ClientGuid` remembers a directory within the current process, without durable shell-state persistence. For `OpenFolderDialog`, an existing `RootDirectory` is an initial-directory fallback, not a navigation restriction. The Windows Shell roots its navigation tree, but WPF still permits navigating to and selecting the parent; GTK does not reproduce that tree. GTK file-open and save dialogs still constrain navigation lexically; those constraints are not a filesystem security boundary. The chooser leaves the process current directory unchanged.

Linux filesystem and symlink semantics apply. GTK may restrict navigation and selection even when managed validation is disabled. Multiple nonexistent filenames cannot be selected. `ForcePreviewPane`, `ShowReadOnly` and `ReadOnlyChecked` retain their API values without providing a Windows shell preview host or read-only checkbox. Reset follows the pinned WPF reference behavior, including retained read-only flags and `CreatePrompt`. RPF confirmation/error text is currently English. Windows and macOS execution was not verified by this Linux change.

GTK's chooser may add a selected item to recent history before `FileOk` or `FolderOk` runs, even when `AddToRecent` is `false` or a handler rejects the selection. RPF does not change GTK's global recent-files preference: disabling that setting can erase existing history. Per-dialog recent-history control remains unimplemented on GTK.

The focused suite exercises actual GTK dialogs on Fedora 45 under Xvfb/X11 and the desktop Wayland session, plus public API contracts, stream behavior, validation, ownership and failures. A caller compiled against official WPF 10.0.13 references runs unchanged against RPF. See [validation instructions](../validation/FileDialogs/README.md) for the isolated package consumer and coverage gates. These checks cover this dialog slice; they do not establish full WPF application compatibility.

The managed contract is pinned to the [WPF 10.0.13 file-dialog source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialog.cs); the Linux UI uses [GTK 3 FileChooserDialog](https://docs.gtk.org/gtk3/class.FileChooserDialog.html). Matching declarations and selected behaviors does not certify every Windows shell interaction.
