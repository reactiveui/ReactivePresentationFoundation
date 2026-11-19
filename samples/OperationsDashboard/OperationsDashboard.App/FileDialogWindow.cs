using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Lets an operator explore open and save file dialogs.</summary>
public sealed class FileDialogWindow : Window
{
    private readonly TextBox _initial = new();
    private readonly TextBox _name = new();
    private readonly TextBox _filter = new() { Text = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
    private readonly TextBox _extension = new() { Text = "txt" };
    private readonly CheckBox _multiple = new() { Content = "Allow multiple files" };
    private readonly CheckBox _existing = new() { Content = "Require existing file" };
    private readonly CheckBox _existingPath = new() { Content = "Require existing directory", IsChecked = true };
    private readonly CheckBox _append = new() { Content = "Add extension", IsChecked = true };
    private readonly CheckBox _overwrite = new() { Content = "Confirm overwrite", IsChecked = true };
    private readonly CheckBox _create = new() { Content = "Confirm creation" };
    private readonly CheckBox _recent = new() { Content = "Add to recent", IsChecked = true };
    private readonly CheckBox _links = new() { Content = "Follow links", IsChecked = true };
    private readonly CheckBox _hidden = new() { Content = "Show hidden items" };
    private readonly CheckBox _preview = new() { Content = "Force preview pane" };
    private readonly CheckBox _reject = new() { Content = "Reject selection in FileOk" };
    private readonly TextBlock _result = new() { Text = "No file selected.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private readonly TextBlock _attempts = new() { Text = "FileOk attempts: 0", Foreground = Brushes.Black };

    /// <summary>Initializes the file chooser laboratory.</summary>
    public FileDialogWindow()
    {
        Title = "Nexus Operations · file chooser";
        Width = 720;
        Height = 590;
        Background = Brushes.WhiteSmoke;
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "File chooser", FontSize = 22, Foreground = Brushes.Black });
        AddField(panel, "Initial directory", _initial);
        AddField(panel, "Initial file name", _name);
        AddField(panel, "Filter (description|pattern)", _filter);
        AddField(panel, "Default extension", _extension);
        var options = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        foreach (var option in new[] { _multiple, _existing, _existingPath, _append, _overwrite, _create, _recent, _links, _hidden, _preview, _reject })
        {
            option.Foreground = Brushes.Black;
            option.Margin = new Thickness(0, 0, 12, 6);
            options.Children.Add(option);
        }

        panel.Children.Add(options);
        var actions = new WrapPanel();
        var open = new Button { Content = "Open file dialog", Padding = new Thickness(8) };
        open.Click += (_, _) => Choose(save: false);
        actions.Children.Add(open);
        var save = new Button { Content = "Save file dialog", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0) };
        save.Click += (_, _) => Choose(save: true);
        actions.Children.Add(save);
        panel.Children.Add(actions);
        panel.Children.Add(new TextBlock { Text = "The dialogs select paths; this lab does not read or write the selected files.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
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
        FileDialog dialog;
        try
        {
            dialog = CreateDialog(save);
        }
        catch (ArgumentException)
        {
            _result.Text = "Enter a valid filter with description and pattern pairs.";
            return;
        }

        var reject = _reject.IsChecked == true;
        var attempts = 0;
        _attempts.Text = "FileOk attempts: 0";
        dialog.FileOk += (_, e) =>
        {
            _attempts.Text = $"FileOk attempts: {++attempts}";
            if (reject)
            {
                e.Cancel = true;
            }
        };

        DisplayResult(dialog.ShowDialog(this), dialog);
    }

    /// <summary>Creates an open or save dialog from the current laboratory settings.</summary>
    /// <param name="save">Whether to create a save dialog.</param>
    /// <returns>The configured dialog.</returns>
    internal FileDialog CreateDialog(bool save)
    {
        FileDialog dialog = save
            ? new SaveFileDialog { Title = "Save a file", OverwritePrompt = _overwrite.IsChecked == true, CreatePrompt = _create.IsChecked == true }
            : new OpenFileDialog { Title = "Open a file", Multiselect = _multiple.IsChecked == true, ForcePreviewPane = _preview.IsChecked == true };
        dialog.InitialDirectory = _initial.Text;
        dialog.FileName = _name.Text;
        dialog.Filter = _filter.Text;
        dialog.DefaultExt = _extension.Text;
        dialog.AddExtension = _append.IsChecked == true;
        dialog.CheckFileExists = _existing.IsChecked == true;
        dialog.CheckPathExists = _existingPath.IsChecked == true;
        dialog.AddToRecent = _recent.IsChecked == true;
        dialog.DereferenceLinks = _links.IsChecked == true;
        dialog.ShowHiddenItems = _hidden.IsChecked == true;
        return dialog;
    }

    /// <summary>Displays selected paths, safe names and the selected filter.</summary>
    /// <param name="result">The native dialog result.</param>
    /// <param name="dialog">The dialog containing the selected file names.</param>
    internal void DisplayResult(bool? result, FileDialog dialog)
    {
        _result.Text = result == true
            ? $"Selected files:{Environment.NewLine}{string.Join(Environment.NewLine, dialog.FileNames)}{Environment.NewLine}Safe names:{Environment.NewLine}{string.Join(Environment.NewLine, dialog.SafeFileNames)}{Environment.NewLine}Filter index: {dialog.FilterIndex}"
            : "Selection cancelled.";
    }
}
