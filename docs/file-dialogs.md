# OpenFileDialog and SaveFileDialog on Linux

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

`InitialDirectory`, `DefaultDirectory`, initial filenames, hidden-file visibility and existing-folder custom places are supported. Known-folder shortcuts resolve where a corresponding Linux special folder exists; unsupported locations are omitted. `ClientGuid` remembers a directory within the current process, without durable shell-state persistence. `RootDirectory` is an initial-directory fallback, not a navigation restriction. The chooser leaves the process current directory unchanged.

Linux filesystem and symlink semantics apply. GTK may restrict navigation and selection even when managed validation is disabled. Multiple nonexistent filenames cannot be selected. `ForcePreviewPane`, `ShowReadOnly` and `ReadOnlyChecked` retain their API values without providing a Windows shell preview host or read-only checkbox. Reset follows the pinned WPF reference behavior, including retained read-only flags and `CreatePrompt`. RPF confirmation/error text is currently English. Windows and macOS execution was not verified by this Linux change.

The focused suite exercises actual GTK dialogs on Fedora 45 under Xvfb/X11 and the desktop Wayland session, plus public API contracts, stream behavior, validation, ownership and failures. A caller compiled against official WPF 10.0.13 references runs unchanged against RPF. See [validation instructions](../validation/FileDialogs/README.md) for the isolated package consumer and coverage gates. These checks cover this dialog slice; they do not establish full WPF application compatibility.

The managed contract is pinned to the [WPF 10.0.13 file-dialog source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialog.cs); the Linux UI uses [GTK 3 FileChooserDialog](https://docs.gtk.org/gtk3/class.FileChooserDialog.html). Matching declarations and selected behaviors does not certify every Windows shell interaction.
