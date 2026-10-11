using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.ComponentModel;

namespace OperationsDashboard.App;

/// <summary>Lets an operator explore open and save file dialogs.</summary>
public sealed class FileDialogWindow : Window
{
    private readonly TextBox _initial = new();
    private readonly TextBox _name = new();
    private readonly TextBox _filter = new() { Text = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
    private readonly TextBox _extension = new() { Text = "txt" };
    private readonly TextBox _contents = new() { Text = "Nexus Operations sample file." };
    private readonly TextBox _filterIndex = new() { Text = "1" };
    private readonly ComboBox _dialogCulture = new();
    private readonly CheckBox _multiple = new() { Content = "Allow multiple files" };
    private readonly CheckBox _existing = new() { Content = "Require existing file" };
    private readonly CheckBox _existingPath = new() { Content = "Require existing directory", IsChecked = true };
    private readonly CheckBox _append = new() { Content = "Add extension", IsChecked = true };
    private readonly CheckBox _overwrite = new() { Content = "Confirm overwrite", IsChecked = true };
    private readonly CheckBox _create = new() { Content = "Confirm creation" };
    private readonly CheckBox _testWrite = new() { Content = "Test save write access", IsChecked = true };
    private readonly CheckBox _validate = new() { Content = "Validate names", IsChecked = true };
    private readonly CheckBox _recent = new() { Content = "Add to recent", IsChecked = true };
    private readonly CheckBox _links = new() { Content = "Follow links", IsChecked = true };
    private readonly CheckBox _hidden = new() { Content = "Show hidden items" };
    private readonly CheckBox _preview = new() { Content = "Force preview pane" };
    private readonly CheckBox _reject = new() { Content = "Reject selection in FileOk" };
    private readonly CheckBox _fail = new() { Content = "Throw from FileOk" };
    private readonly CheckBox _replaceFilter = new() { Content = "Experiment: veto once and shorten managed filter" };
    private readonly TextBlock _result = new() { Text = "No file selected.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private readonly TextBlock _attempts = new() { Text = "FileOk attempts: 0", Foreground = Brushes.Black };
    private readonly Button _readFirst = new() { Content = "Read first file", Padding = new Thickness(8), IsEnabled = false };
    private readonly Button _readAll = new() { Content = "Read all files", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
    private readonly Button _write = new() { Content = "Write selected file (replaces contents)", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
    private OpenFileDialog? _lastOpen;
    private SaveFileDialog? _lastSave;

    /// <summary>Initializes the file chooser laboratory.</summary>
    public FileDialogWindow()
    {
        Title = "Nexus Operations · file chooser";
        Width = 720;
        Height = 590;
        Background = Brushes.WhiteSmoke;
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "File chooser", FontSize = 22, Foreground = Brushes.Black });
        panel.Children.Add(new TextBlock { Text = "Dialog UI language", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 2) });
        foreach (var language in new[] { "Current language", "English", "French", "French (Canada)", "Japanese" })
        {
            _dialogCulture.Items.Add(language);
        }

        _dialogCulture.SelectedIndex = 0;
        panel.Children.Add(_dialogCulture);
        panel.Children.Add(new TextBlock { Text = "Some native dialog text follows the operating system language.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        AddField(panel, "Initial directory", _initial);
        AddField(panel, "Initial file name", _name);
        AddField(panel, "Filter (description|pattern)", _filter);
        AddField(panel, "Default extension", _extension);
        AddField(panel, "Text to write", _contents);
        AddField(panel, "Initial filter index (1-based)", _filterIndex);
        var options = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        foreach (var option in new[] { _multiple, _existing, _existingPath, _append, _overwrite, _create, _testWrite, _validate, _recent, _links, _hidden, _preview, _reject, _fail })
        {
            option.Foreground = Brushes.Black;
            option.Margin = new Thickness(0, 0, 12, 6);
            options.Children.Add(option);
        }

        panel.Children.Add(options);
        panel.Children.Add(_replaceFilter);
        panel.Children.Add(new TextBlock
        {
            Text = "Opt-in filter experiment: uses two inclusive filters and validation, without extension changes, prompts or recent history. Select the second filter and an existing file, confirm, then confirm again without changing filters. The first FileOk shortens the managed filter and vetoes. Reject/throw options are ignored; read/write actions stay disabled. Cancel at any time.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
        var actions = new WrapPanel();
        var open = new Button { Content = "Open file dialog", Padding = new Thickness(8) };
        open.Click += (_, _) => Choose(save: false);
        actions.Children.Add(open);
        var save = new Button { Content = "Save file dialog", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0) };
        save.Click += (_, _) => Choose(save: true);
        actions.Children.Add(save);
        panel.Children.Add(actions);
        var fileActions = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        _readFirst.Click += (_, _) => ReadFiles(all: false);
        _readAll.Click += (_, _) => ReadFiles(all: true);
        _write.Click += (_, _) => WriteFile();
        fileActions.Children.Add(_readFirst);
        fileActions.Children.Add(_readAll);
        fileActions.Children.Add(_write);
        panel.Children.Add(fileActions);
        panel.Children.Add(new TextBlock { Text = "Selecting a path does not read or write it. Reading displays up to 256 characters per file; writing replaces the selected file's contents.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        panel.Children.Add(_result);
        panel.Children.Add(_attempts);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private static void AddField(Panel panel, string label, TextBox field)
    {
        panel.Children.Add(new TextBlock { Text = label, Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 2) });
        panel.Children.Add(field);
    }

    private void Choose(bool save)
    {
        var experiment = _replaceFilter.IsChecked == true ? new FileDialogFilterReplacementExperiment() : null;
        if (experiment is not null)
        {
            _lastOpen = null;
            _lastSave = null;
            _readFirst.IsEnabled = false;
            _readAll.IsEnabled = false;
            _write.IsEnabled = false;
        }

        if (save)
        {
            _lastSave = null;
            _write.IsEnabled = false;
        }
        else
        {
            _lastOpen = null;
            _readFirst.IsEnabled = false;
            _readAll.IsEnabled = false;
        }

        FileDialog dialog;
        try
        {
            dialog = CreateDialog(save);
        }
        catch (ArgumentException error)
        {
            _result.Text = error.Message;
            return;
        }

        var reject = _reject.IsChecked == true;
        var fail = _fail.IsChecked == true;
        var handlerFailed = false;
        var attempts = 0;
        _attempts.Text = "FileOk attempts: 0";
        CancelEventHandler fileOk = (_, e) =>
        {
            _attempts.Text = $"FileOk attempts: {++attempts}";
            if (experiment is not null)
            {
                e.Cancel = experiment.HandleFileOk(dialog.FilterIndex, replacement => dialog.Filter = replacement);
                _attempts.Text = $"FileOk attempts: {attempts}. {experiment.Instruction}";
                return;
            }

            if (fail)
            {
                handlerFailed = true;
                throw new InvalidOperationException("FileOk demonstration failure.");
            }

            if (reject)
            {
                e.Cancel = true;
            }
        };
        dialog.FileOk += fileOk;

        if (experiment is not null)
        {
            _attempts.Text = experiment.Instruction;
        }

        bool? result;
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            var culture = _dialogCulture.SelectedIndex switch { 1 => "en-US", 2 => "fr-FR", 3 => "fr-CA", 4 => "ja-JP", _ => null };
            if (culture is not null)
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            }

            result = dialog.ShowDialog(this);
        }
        catch (Exception error) when (handlerFailed)
        {
            _result.Text = $"FileOk handler failed: {error.Message}";
            return;
        }
        finally
        {
            dialog.FileOk -= fileOk;
            CultureInfo.CurrentUICulture = previousCulture;
        }

        if (handlerFailed)
        {
            _result.Text = "FileOk handler failed; the previous selection was retained.";
            return;
        }

        if (experiment is not null)
        {
            _result.Text = experiment.FormatResult(result, dialog.FileNames, dialog.FilterIndex);
            return;
        }

        if (result == true && dialog is OpenFileDialog open)
        {
            _lastOpen = open;
            _readFirst.IsEnabled = true;
            _readAll.IsEnabled = true;
        }
        else if (result == true && dialog is SaveFileDialog saveDialog)
        {
            _lastSave = saveDialog;
            _write.IsEnabled = true;
        }

        DisplayResult(result, dialog);
    }

    /// <summary>Creates an open or save dialog from the current laboratory settings.</summary>
    /// <param name="save">Whether to create a save dialog.</param>
    /// <returns>The configured dialog.</returns>
    internal FileDialog CreateDialog(bool save)
    {
        var experiment = _replaceFilter.IsChecked == true;
        var filterIndex = FileDialogFilterReplacementExperiment.SecondFilter;
        if (!experiment && !int.TryParse(_filterIndex.Text, out filterIndex))
        {
            throw new ArgumentException("Filter index must be a 32-bit integer.");
        }

        FileDialog dialog = save
            ? new SaveFileDialog { Title = "Save a file", OverwritePrompt = _overwrite.IsChecked == true, CreatePrompt = _create.IsChecked == true, CreateTestFile = _testWrite.IsChecked == true }
            : new OpenFileDialog { Title = "Open a file", Multiselect = _multiple.IsChecked == true, ForcePreviewPane = _preview.IsChecked == true };
        dialog.InitialDirectory = _initial.Text;
        dialog.FileName = _name.Text;
        dialog.Filter = experiment ? FileDialogFilterReplacementExperiment.OriginalFilters : _filter.Text;
        dialog.FilterIndex = filterIndex;
        dialog.DefaultExt = _extension.Text;
        dialog.AddExtension = _append.IsChecked == true;
        dialog.CheckFileExists = _existing.IsChecked == true;
        dialog.CheckPathExists = _existingPath.IsChecked == true;
        dialog.AddToRecent = _recent.IsChecked == true;
        dialog.DereferenceLinks = _links.IsChecked == true;
        dialog.ShowHiddenItems = _hidden.IsChecked == true;
        dialog.ValidateNames = _validate.IsChecked == true;
        if (experiment)
        {
            ConfigureFilterExperiment(dialog);
        }

        return dialog;
    }

    /// <summary>Uses bounded, explicit settings for the managed-filter experiment only.</summary>
    /// <param name="dialog">The experiment's own dialog instance.</param>
    private static void ConfigureFilterExperiment(FileDialog dialog)
    {
        dialog.ValidateNames = true;
        dialog.AddExtension = false;
        dialog.CheckFileExists = false;
        dialog.AddToRecent = false;
        if (dialog is SaveFileDialog save)
        {
            save.CreatePrompt = false;
            save.OverwritePrompt = false;
            save.CreateTestFile = false;
        }
    }

    /// <summary>Displays selected paths, safe names and the selected filter.</summary>
    /// <param name="result">The native dialog result.</param>
    /// <param name="dialog">The dialog containing the selected file names.</param>
    internal void DisplayResult(bool? result, FileDialog dialog)
    {
        _result.Text = result == true
            ? FileDialogResultReport.Format(result, dialog.FileNames, dialog.SafeFileName, dialog.SafeFileNames, dialog.FilterIndex)
            : FileDialogResultReport.Format(result);
    }

    private void ReadFiles(bool all)
    {
        if (_lastOpen is null) return;
        try
        {
            var streams = all ? _lastOpen.OpenFiles() : [_lastOpen.OpenFile()];
            try
            {
                var previews = new List<string>();
                var names = _lastOpen.SafeFileNames;
                for (var index = 0; index < streams.Length; index++)
                {
                    using var reader = new StreamReader(streams[index]);
                    var buffer = new char[256];
                    var count = reader.ReadBlock(buffer, 0, buffer.Length);
                    previews.Add($"{names[index]}:{Environment.NewLine}{new string(buffer, 0, count)}");
                }

                _result.Text = $"File text:{Environment.NewLine}{string.Join(Environment.NewLine, previews)}";
            }
            finally
            {
                foreach (var stream in streams) stream.Dispose();
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _result.Text = $"Could not read the selected file: {error.Message}";
        }
    }

    private void WriteFile()
    {
        if (_lastSave is null) return;
        try
        {
            using var stream = _lastSave.OpenFile();
            using var writer = new StreamWriter(stream);
            writer.Write(_contents.Text);
            _result.Text = $"Wrote file: {_lastSave.FileName}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _result.Text = $"Could not write the selected file: {error.Message}";
        }
    }
}
