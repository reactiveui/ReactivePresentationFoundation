// Test-only showcase probe. The application creates the native dialogs.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace OperationsDashboard.App;

internal static partial class FileDialogApplicationProbe
{
    private static DispatcherTimer? _startup;
    private static DispatcherTimer? _cancel;
    private static int _ticks;
    private static string _title = string.Empty;
    private static int _nativeSeen;
    private static string? _acceptPath;
    private static bool _save;
    private static bool _selectionSet;
    private static bool _veto;
    private static bool _vetoSubmitted;
    private static string? _expectedPrompt;
    private static bool _promptSubmitted;
    private static bool _promptAcknowledged;
    private static int _promptsSeen;
    private static int _promptResponse = -9;
    private static bool _vanishAfterResponse;

    [ModuleInitializer]
    internal static void Initialize()
    {
        if (Environment.GetEnvironmentVariable("RPF_FILE_LAB_REPORT") is null) return;
        if (Environment.GetEnvironmentVariable("RPF_FILE_LAB_CULTURE") is { } culture)
        {
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(culture);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        }
        _startup = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _startup.Tick += Start;
        _startup.Start();
    }

    private static void Start(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("Showcase did not become ready.");
        if (Application.Current?.MainWindow is not MainWindow main || !main.IsLoaded) return;
        _startup!.Stop();
        try
        {
            var launcher = Descendants(main).OfType<ButtonBase>().Single(button => Equals(button.Content, "File chooser"));
            launcher.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, launcher));
            var lab = main.LiveViews.OfType<FileDialogWindow>().Single();
            var controls = Descendants(lab).ToArray();
            var previousCulture = CultureInfo.CurrentUICulture;
            var frenchChoice = Environment.GetEnvironmentVariable("RPF_FILE_LAB_FRENCH_CHOICE") == "1";
            var languages = controls.OfType<ComboBox>().Single(c => c.Items.Count > 0 && Equals(c.Items[0], "Current language"));
            if (languages.Items.Count != 5) throw new InvalidOperationException("The dialog language choices are incomplete.");
            if (frenchChoice) languages.SelectedIndex = 2;
            var selected = new Microsoft.Win32.OpenFileDialog { FileName = Path.Combine("parent", "example.txt") };
            lab.DisplayResult(true, selected);
            if (!controls.OfType<TextBlock>().Any(text => text.Text.Contains($"Safe names:{Environment.NewLine}example.txt", StringComparison.Ordinal)))
                throw new InvalidOperationException("The accepted safe name was not displayed.");
            lab.DisplayResult(false, selected);
            var fields = controls.OfType<TextBox>().ToArray();
            var open = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, "Open file dialog"));
            var save = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, "Save file dialog"));
            var readFirst = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, "Read first file"));
            var readAll = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, "Read all files"));
            var write = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, "Write selected file (replaces contents)"));
            if (readFirst.IsEnabled || readAll.IsEnabled || write.IsEnabled) throw new InvalidOperationException("File actions were enabled before selection.");
            var boxes = controls.OfType<CheckBox>().ToDictionary(box => (string)box.Content);
            if (!lab.CreateDialog(false).ValidateNames || !((Microsoft.Win32.SaveFileDialog)lab.CreateDialog(true)).CreateTestFile)
                throw new InvalidOperationException("The default validation and save access options were not enabled.");
            fields[5].Text = "2";
            foreach (var label in new[] { "Allow multiple files", "Require existing file", "Confirm creation", "Show hidden items", "Force preview pane" }) boxes[label].IsChecked = true;
            foreach (var label in new[] { "Require existing directory", "Add extension", "Confirm overwrite", "Test save write access", "Validate names", "Add to recent", "Follow links" }) boxes[label].IsChecked = false;
            var configuredOpen = (Microsoft.Win32.OpenFileDialog)lab.CreateDialog(false);
            var configuredSave = (Microsoft.Win32.SaveFileDialog)lab.CreateDialog(true);
            if (!configuredOpen.Multiselect || !configuredOpen.ForcePreviewPane || !configuredOpen.CheckFileExists || configuredOpen.CheckPathExists ||
                configuredOpen.AddExtension || configuredOpen.AddToRecent || configuredOpen.DereferenceLinks || !configuredOpen.ShowHiddenItems ||
                configuredOpen.ValidateNames || configuredSave.ValidateNames || configuredSave.CreateTestFile || configuredOpen.FilterIndex != 2 || configuredSave.FilterIndex != 2 ||
                !configuredSave.CreatePrompt || configuredSave.OverwritePrompt || configuredSave.AddToRecent || !configuredSave.ShowHiddenItems)
                throw new InvalidOperationException("The file dialog options were not applied.");
            fields[5].Text = "1";
            foreach (var label in new[] { "Allow multiple files", "Require existing file", "Confirm creation", "Show hidden items", "Force preview pane" }) boxes[label].IsChecked = false;
            foreach (var label in new[] { "Require existing directory", "Add extension", "Confirm overwrite", "Test save write access", "Validate names", "Add to recent", "Follow links" }) boxes[label].IsChecked = true;
            fields[2].Text = "invalid filter";
            open.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, open));
            var filterPrefix = Environment.GetEnvironmentVariable("RPF_FILE_LAB_FILTER_PREFIX") ?? "Provided filter string is not valid.";
            if (!controls.OfType<TextBlock>().Any(text => text.Text.StartsWith(filterPrefix, StringComparison.Ordinal)))
                throw new InvalidOperationException("The invalid filter was not reported.");
            fields[2].Text = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            _cancel = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _cancel.Tick += Cancel;
            foreach (var (button, title) in new[] { (open, "Open a file"), (save, "Save a file") })
            {
                _title = title;
                _ticks = 0;
                _cancel.Start();
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                _cancel.Stop();
                if (!controls.OfType<TextBlock>().Any(text => text.Text == "Selection cancelled."))
                    throw new InvalidOperationException($"{title} did not report cancellation.");
            }
            var root = Environment.GetEnvironmentVariable("RPF_FILE_LAB_ROOT")!;
            fields[0].Text = root;
            foreach (var (button, title, name, saving) in new[] { (open, "Open a file", "source.txt", false), (save, "Save a file", "output", true) })
            {
                fields[1].Text = name;
                fields[5].Text = saving ? "1" : "2";
                _title = title;
                _acceptPath = Path.Combine(root, name);
                _save = saving;
                _selectionSet = false;
                _ticks = 0;
                _cancel.Start();
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                _cancel.Stop();
                var expected = Path.Combine(root, saving ? "output.txt" : name);
                if (!controls.OfType<TextBlock>().Any(text => text.Text.Contains($"Selected files:{Environment.NewLine}{expected}", StringComparison.Ordinal) &&
                    text.Text.Contains($"Safe names:{Environment.NewLine}{Path.GetFileName(expected)}", StringComparison.Ordinal) &&
                    text.Text.Contains($"Filter index: {(saving ? 1 : 2)}", StringComparison.Ordinal)))
                    throw new InvalidOperationException($"{title} did not display the accepted file, safe name and filter index.");
                if (saving)
                {
                    if (File.Exists(expected)) throw new InvalidOperationException("Selecting the save path created the file.");
                    fields[4].Text = "written fixture";
                    if (!write.IsEnabled) throw new InvalidOperationException("The selected save action was not enabled.");
                    write.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, write));
                    if (File.ReadAllText(expected) != "written fixture") throw new InvalidOperationException("The selected save file was not written.");
                    fields[4].Text = "replacement";
                    write.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, write));
                    if (File.ReadAllText(expected) != "replacement") throw new InvalidOperationException("The selected save file was not replaced.");
                }
                else
                {
                    foreach (var label in new[] { "Read first file", "Read all files" })
                    {
                        var read = controls.OfType<ButtonBase>().Single(button => Equals(button.Content, label));
                        if (!read.IsEnabled) throw new InvalidOperationException($"{label} was not enabled after selection.");
                        read.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, read));
                        if (!controls.OfType<TextBlock>().Any(text => text.Text == $"File text:{Environment.NewLine}source.txt:{Environment.NewLine}fixture"))
                            throw new InvalidOperationException($"{label} did not display the selected file.");
                    }
                }
            }
            fields[5].Text = "not a number";
            save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, save));
            if (write.IsEnabled || !readFirst.IsEnabled || !readAll.IsEnabled ||
                !controls.OfType<TextBlock>().Any(text => text.Text == "Filter index must be a 32-bit integer."))
                throw new InvalidOperationException("An invalid filter index was not reported or retained the old write target.");
            fields[5].Text = "1";
            fields[2].Text = "invalid filter";
            save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, save));
            if (write.IsEnabled || !readFirst.IsEnabled || !readAll.IsEnabled)
                throw new InvalidOperationException("An invalid save configuration retained the old write target or cleared the open selection.");
            open.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, open));
            if (readFirst.IsEnabled || readAll.IsEnabled)
                throw new InvalidOperationException("An invalid open configuration retained the old read selection.");
            fields[2].Text = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            foreach (var creating in new[] { true, false })
            {
                boxes["Confirm creation"].IsChecked = creating;
                boxes["Confirm overwrite"].IsChecked = !creating;
                var name = creating ? "new-prompt.txt" : "output.txt";
                fields[1].Text = name;
                _title = "Save a file";
                _acceptPath = Path.Combine(root, name);
                var french = frenchChoice || CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
                _expectedPrompt = creating
                    ? french ? $"'{_acceptPath}' n'existe pas.\nVoulez-vous le créer\u00A0?" : $"'{_acceptPath}' does not exist.\nDo you want to create it?"
                    : french ? $"'{_acceptPath}' existe déjà.\nVoulez-vous le remplacer\u00A0?" : $"'{_acceptPath}' already exists.\nDo you want to replace it?";
                _promptSubmitted = false;
                _promptAcknowledged = false;
                _selectionSet = false;
                _save = true;
                _ticks = 0;
                _cancel.Start();
                save.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, save));
                _cancel.Stop();
                if (!_promptAcknowledged || !controls.OfType<TextBlock>().Any(text => text.Text == "Selection cancelled."))
                    throw new InvalidOperationException("The save confirmation was not rejected and cancelled.");
            }
            boxes["Require existing file"].IsChecked = true;
            fields[1].Text = "vanishing.txt";
            _title = "Open a file";
            _acceptPath = Path.Combine(root, "vanishing.txt");
            _expectedPrompt = frenchChoice || CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr"
                ? $"'{_acceptPath}' n'existe pas.\nVérifiez que le nom de fichier est correct."
                : $"'{_acceptPath}' does not exist.\nVerify that the file name is correct.";
            _promptResponse = -5;
            _promptSubmitted = false;
            _promptAcknowledged = false;
            _selectionSet = false;
            _vanishAfterResponse = true;
            _save = false;
            _ticks = 0;
            _cancel.Start();
            open.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, open));
            _cancel.Stop();
            if (!_promptAcknowledged || !controls.OfType<TextBlock>().Any(text => text.Text == "Selection cancelled.") ||
                !controls.OfType<TextBlock>().Any(text => text.Text == "FileOk attempts: 0"))
                throw new InvalidOperationException("The missing-file warning was not dismissed and cancelled.");
            boxes["Require existing file"].IsChecked = false;
            _expectedPrompt = null;
            boxes["Confirm creation"].IsChecked = false;
            controls.OfType<CheckBox>().Single(box => Equals(box.Content, "Reject selection in FileOk")).IsChecked = true;
            fields[1].Text = "source.txt";
            _title = "Open a file";
            _acceptPath = Path.Combine(root, "source.txt");
            _save = false;
            _veto = true;
            _selectionSet = false;
            _ticks = 0;
            _cancel.Start();
            open.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, open));
            _cancel.Stop();
            if (!controls.OfType<TextBlock>().Any(text => text.Text == "Selection cancelled.") ||
                !controls.OfType<TextBlock>().Any(text => text.Text == "FileOk attempts: 1") || readFirst.IsEnabled || readAll.IsEnabled)
                throw new InvalidOperationException("The vetoed selection was not followed by cancellation.");
            boxes["Reject selection in FileOk"].IsChecked = false;
            boxes["Throw from FileOk"].IsChecked = true;
            _veto = false;
            _vetoSubmitted = false;
            _selectionSet = false;
            _ticks = 0;
            _cancel.Start();
            open.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, open));
            _cancel.Stop();
            if (!controls.OfType<TextBlock>().Any(text => text.Text == "FileOk handler failed; the previous selection was retained.") ||
                !controls.OfType<TextBlock>().Any(text => text.Text == "FileOk attempts: 1") || readFirst.IsEnabled || readAll.IsEnabled)
                throw new InvalidOperationException("The throwing FileOk demonstration did not report restored state safely.");
            if (CultureInfo.CurrentUICulture != previousCulture) throw new InvalidOperationException("The dialog UI culture was not restored.");
            Write($"options=True{Environment.NewLine}filter-selected=True{Environment.NewLine}invalid-filter=True{Environment.NewLine}invalid-index=True{Environment.NewLine}invalid-clears-selection=True{Environment.NewLine}native-dialogs={_nativeSeen}{Environment.NewLine}prompts={_promptsSeen}{Environment.NewLine}cancelled=True{Environment.NewLine}accepted=True{Environment.NewLine}veto=True{Environment.NewLine}handler-failure=True{Environment.NewLine}streams=True{Environment.NewLine}");
        }
        catch (Exception error)
        {
            Write(error.ToString());
        }
        finally
        {
            Application.Current.Shutdown();
        }
    }

    private static void Cancel(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("GTK file chooser did not appear.");
        var windows = NativeMethods.GtkWindows();
        try
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (_expectedPrompt is not null && NativeMethods.Visible(window) != 0 && NativeMethods.IsInstance(window, NativeMethods.MessageType()) != 0)
                {
                    if (_promptAcknowledged) continue;
                    if (!ContainsLabel(window, _expectedPrompt)) throw new InvalidOperationException("The save confirmation text did not match WPF.");
                    if (Environment.GetEnvironmentVariable("RPF_FILE_LAB_FRENCH_CHOICE") == "1" &&
                        (_promptResponse == -5 ? ReadButton(window, -5) != "_OK" : ReadButton(window, -8) != "_Oui" || ReadButton(window, -9) != "_Non"))
                        throw new InvalidOperationException("The prompt button labels did not follow the selected UI culture.");
                    _promptAcknowledged = true;
                    _promptsSeen++;
                    NativeMethods.Respond(window, _promptResponse);
                    return;
                }
                if (NativeMethods.Visible(window) == 0 || Marshal.PtrToStringUTF8(NativeMethods.Title(window)) != _title) continue;
                if (_acceptPath is not null)
                {
                    var chooser = FindChooser(window);
                    if (chooser == 0 || _ticks < 10) continue;
                    if (_expectedPrompt is not null && _promptSubmitted)
                    {
                        if (!_promptAcknowledged) continue;
                        _cancel!.Stop();
                        NativeMethods.Respond(window, -6);
                        return;
                    }
                    if (_vetoSubmitted)
                    {
                        if (!(Application.Current.MainWindow is MainWindow main && main.LiveViews.OfType<FileDialogWindow>()
                            .SelectMany(Descendants).OfType<TextBlock>().Any(text => text.Text == "FileOk attempts: 1"))) continue;
                        _cancel!.Stop();
                        NativeMethods.Respond(window, -6);
                        return;
                    }

                    if (!_selectionSet)
                    {
                        if (_save) NativeMethods.CurrentName(chooser, Path.GetFileName(_acceptPath));
                        else if (NativeMethods.SelectFilename(chooser, _acceptPath) == 0) continue;
                        _selectionSet = true;
                        continue;
                    }

                    var filename = NativeMethods.Filename(chooser);
                    try { if (Marshal.PtrToStringUTF8(filename) != _acceptPath) continue; }
                    finally { NativeMethods.Free(filename); }
                    _nativeSeen++;
                    if (_expectedPrompt is not null) _promptSubmitted = true;
                    else if (_veto) _vetoSubmitted = true;
                    else _cancel!.Stop();
                    NativeMethods.Respond(window, -3);
                    if (_vanishAfterResponse)
                    {
                        File.Delete(_acceptPath);
                        _vanishAfterResponse = false;
                    }
                    return;
                }
                _nativeSeen++;
                _cancel!.Stop();
                NativeMethods.Respond(window, -6);
                return;
            }
        }
        finally { NativeMethods.FreeList(windows); }
    }

    private static bool ContainsLabel(nint widget, string expected)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.LabelType()) != 0 && Marshal.PtrToStringUTF8(NativeMethods.LabelText(widget)) == expected) return true;
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0) return false;
        var children = NativeMethods.Children(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
                if (ContainsLabel(Marshal.ReadIntPtr(node), expected)) return true;
            return false;
        }
        finally { NativeMethods.FreeList(children); }
    }

    private static string? ReadButton(nint window, int response)
    {
        var button = NativeMethods.ResponseWidget(window, response);
        return button == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.ButtonLabel(button));
    }

    private static nint FindChooser(nint widget)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.ChooserType()) != 0) return widget;
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0) return 0;
        var children = NativeMethods.Children(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindChooser(Marshal.ReadIntPtr(node));
                if (found != 0) return found;
            }
            return 0;
        }
        finally { NativeMethods.FreeList(children); }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject item)
    {
        yield return item;
        IEnumerable<DependencyObject> children = item switch
        {
            Panel panel => panel.Children.Cast<DependencyObject>(),
            Decorator { Child: { } child } => [child],
            ContentControl { Content: DependencyObject child } => [child],
            _ => [],
        };
        foreach (var child in children)
        foreach (var descendant in Descendants(child)) yield return descendant;
    }

    private static void Write(string text) => File.WriteAllText(Environment.GetEnvironmentVariable("RPF_FILE_LAB_REPORT")!, text);

    private static partial class NativeMethods
    {
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_widget_for_response")]
        internal static partial nint ResponseWidget(nint dialog, int response);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_button_get_label")]
        internal static partial nint ButtonLabel(nint button);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        internal static partial nint GtkWindows();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        internal static partial int Visible(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        internal static partial nint Title(nint window);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        internal static partial void Respond(nint dialog, int response);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_widget_get_type")]
        internal static partial nuint ChooserType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_type")]
        internal static partial nuint ContainerType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_message_dialog_get_type")]
        internal static partial nuint MessageType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_type")]
        internal static partial nuint LabelType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_text")]
        internal static partial nint LabelText(nint label);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
        internal static partial int IsInstance(nint instance, nuint type);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
        internal static partial nint Children(nint container);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_select_filename", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SelectFilename(nint chooser, string path);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_current_name", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void CurrentName(nint chooser, string name);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filename")]
        internal static partial nint Filename(nint chooser);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        internal static partial void Free(nint pointer);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void FreeList(nint list);
    }
}
