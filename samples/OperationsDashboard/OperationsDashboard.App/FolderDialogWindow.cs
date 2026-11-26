using System.ComponentModel;
using System.Globalization;
using System.Windows.Automation;
using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Lets an operator exercise common folder chooser options.</summary>
public sealed class FolderDialogWindow : Window
{
    private readonly TextBox _title = new() { Text = "Choose a folder" };
    private readonly TextBox _initial = new();
    private readonly TextBox _fallback = new();
    private readonly TextBox _root = new();
    private readonly TextBox _name = new();
    private readonly TextBox _place = new();
    private readonly TextBox _client = new();
    private readonly TextBox _tag = new();
    private readonly TextBox _knownFolder = new();
    private readonly TextBox _additionalPlaces = new() { AcceptsReturn = true, Height = 72, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBox _orderedPlaces = new() { AcceptsReturn = true, Height = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly ComboBox _knownFolderPresets = new();
    private readonly ComboBox _dialogCulture = new();
    private readonly CheckBox _multiple = new() { Content = "Allow multiple folders" };
    private readonly CheckBox _recent = new() { Content = "Add to recent", IsChecked = true };
    private readonly CheckBox _links = new() { Content = "Follow links", IsChecked = true };
    private readonly CheckBox _hidden = new() { Content = "Show hidden items" };
    private readonly CheckBox _validate = new() { Content = "Validate names", IsChecked = true };
    private readonly CheckBox _reject = new() { Content = "Reject selection in FolderOk" };
    private readonly CheckBox _rejectFirst = new() { Content = "Reject first selection only" };
    private readonly CheckBox _implicitOwner = new() { Content = "Use the active window as owner" };
    private readonly CheckBox _nullPlaces = new() { Content = "Ignore places (null collection)" };
    private readonly Button _reopen = new() { Content = "Reopen last dialog", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0), IsEnabled = false };
    private readonly TextBlock _result = new() { Text = "No folder selected.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private readonly TextBlock _names = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private readonly TextBlock _description = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private readonly TextBlock _attempts = new() { Text = "FolderOk attempts: 0", Foreground = Brushes.Black };
    private readonly TextBlock _lastAttempt = new() { Text = "No FolderOk selection yet.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };
    private OpenFolderDialog? _lastDialog;
    private bool _lastReject;
    private bool _lastRejectFirst;

    /// <summary>Gets the instance available for another presentation.</summary>
    internal OpenFolderDialog? LastDialog => _lastDialog;

    /// <summary>Initializes the folder chooser laboratory.</summary>
    public FolderDialogWindow()
    {
        Title = "Nexus Operations · folder chooser";
        Width = 720;
        Height = 780;
        Background = Brushes.WhiteSmoke;
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Folder chooser", FontSize = 22, Foreground = Brushes.Black });
        AddField(panel, "Dialog title", _title);
        panel.Children.Add(new TextBlock { Text = "Dialog UI language", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 2) });
        foreach (var language in new[] { "Current language", "English", "French", "French (Canada)", "Japanese" })
        {
            _dialogCulture.Items.Add(language);
        }

        _dialogCulture.SelectedIndex = 0;
        AutomationProperties.SetName(_dialogCulture, "Dialog UI language");
        panel.Children.Add(_dialogCulture);
        panel.Children.Add(new TextBlock { Text = "Some native dialog text follows the operating system language.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        AddField(panel, "Initial directory", _initial);
        AddField(panel, "Default directory", _fallback);
        AddField(panel, "Root directory hint", _root);
        AddField(panel, "Initial folder name", _name);
        var homeVariable = OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME";
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(homeVariable)))
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"Try %{homeVariable}% as the folder name to choose your home folder.",
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.Black,
            });
        }

        AddField(panel, "Custom place", _place);
        AddField(panel, "Client GUID (optional)", _client);
        AddField(panel, "Tag (retained on reset)", _tag);
        AddKnownFolderPresets(panel);
        AddField(panel, "Known-folder GUID (optional)", _knownFolder);
        AddField(panel, "Additional custom places (one per line)", _additionalPlaces);
        AddField(panel, "Ordered custom places (path: or known: per line)", _orderedPlaces);
        panel.Children.Add(new TextBlock { Text = "These entries append after Custom place, Additional custom places and Known-folder GUID. Move, edit or delete lines to change their order; path: preserves all following spaces. Add buttons transfer the current path or known-folder GUID into this list, so you can interleave several of each.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        var placeActions = new WrapPanel();
        var addPath = new Button { Content = "Add path to ordered list", Padding = new Thickness(8) };
        addPath.Click += (_, _) =>
        {
            if (_place.Text.Length != 0)
            {
                AppendOrderedPlace($"path:{_place.Text}");
                _place.Text = string.Empty;
            }
        };
        placeActions.Children.Add(addPath);
        var addKnown = new Button { Content = "Add known folder to ordered list", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0) };
        addKnown.Click += (_, _) =>
        {
            if (Guid.TryParse(_knownFolder.Text, out var identifier))
            {
                AppendOrderedPlace($"known:{identifier}");
                _knownFolderPresets.SelectedIndex = 0;
                _knownFolder.Text = string.Empty;
            }
            else
            {
                _result.Text = "Select a predefined known folder or enter a valid known-folder GUID before adding it.";
            }
        };
        placeActions.Children.Add(addKnown);
        panel.Children.Add(placeActions);
        var options = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        foreach (var option in new[] { _multiple, _recent, _links, _hidden, _validate, _reject, _rejectFirst, _implicitOwner, _nullPlaces })
        {
            option.Foreground = Brushes.Black;
            option.Margin = new Thickness(0, 0, 12, 6);
            options.Children.Add(option);
        }

        panel.Children.Add(options);
        panel.Children.Add(new TextBlock { Text = "To try folder validation, allow multiple folders and enter quoted folder names in the chooser, including a name that does not exist.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        panel.Children.Add(new TextBlock { Text = "Selecting a folder does not grant permission to access its contents.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        var actions = new WrapPanel();
        var choose = new Button { Content = "Choose folder", Padding = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Left };
        choose.Click += Choose;
        actions.Children.Add(choose);
        _reopen.Click += Reopen;
        actions.Children.Add(_reopen);
        var reset = new Button { Content = "Reset dialog options", Padding = new Thickness(8), Margin = new Thickness(8, 0, 0, 0) };
        reset.Click += ResetOptions;
        actions.Children.Add(reset);
        panel.Children.Add(actions);
        panel.Children.Add(new TextBlock { Text = "Reopen uses the last dialog's retained options and selection. Reset also resets that dialog.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        panel.Children.Add(_result);
        panel.Children.Add(_names);
        panel.Children.Add(_description);
        panel.Children.Add(_attempts);
        panel.Children.Add(_lastAttempt);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private static void AddField(Panel panel, string label, TextBox field)
    {
        panel.Children.Add(new TextBlock { Text = label, Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 2) });
        AutomationProperties.SetName(field, label);
        panel.Children.Add(field);
    }

    private void AppendOrderedPlace(string entry) => _orderedPlaces.Text +=
        (_orderedPlaces.Text.Length == 0 || _orderedPlaces.Text.EndsWith('\n') ? string.Empty : Environment.NewLine) + entry;

    private void AddKnownFolderPresets(Panel panel)
    {
        var choices = new (string Name, FileDialogCustomPlace? Place)[]
        {
            ("Choose a known folder", null),
            ("Desktop", FileDialogCustomPlaces.Desktop),
            ("Documents", FileDialogCustomPlaces.Documents),
            ("Music", FileDialogCustomPlaces.Music),
            ("Pictures", FileDialogCustomPlaces.Pictures),
            ("Roaming application data", FileDialogCustomPlaces.RoamingApplicationData),
            ("Local application data", FileDialogCustomPlaces.LocalApplicationData),
            ("Contacts", FileDialogCustomPlaces.Contacts),
            ("Cookies", FileDialogCustomPlaces.Cookies),
            ("Favorites", FileDialogCustomPlaces.Favorites),
            ("Programs", FileDialogCustomPlaces.Programs),
            ("Send To", FileDialogCustomPlaces.SendTo),
            ("Start menu", FileDialogCustomPlaces.StartMenu),
            ("Startup", FileDialogCustomPlaces.Startup),
            ("System", FileDialogCustomPlaces.System),
            ("Templates", FileDialogCustomPlaces.Templates),
            ("Program files", FileDialogCustomPlaces.ProgramFiles),
            ("Common program files", FileDialogCustomPlaces.ProgramFilesCommon),
            ("Videos", new FileDialogCustomPlace(new Guid("18989B1D-99B5-455B-841C-AB7C74E4DDFC"))),
            ("User profile", new FileDialogCustomPlace(new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173"))),
            ("Downloads", new FileDialogCustomPlace(new Guid("374DE290-123F-4565-9164-39C4925E467B"))),
        };
        foreach (var (name, _) in choices)
        {
            _knownFolderPresets.Items.Add(name);
        }

        _knownFolderPresets.SelectionChanged += (_, _) =>
        {
            var index = _knownFolderPresets.SelectedIndex;
            _knownFolder.Text = index >= 0 ? choices[index].Place?.KnownFolder.ToString() ?? string.Empty : string.Empty;
        };
        _knownFolderPresets.SelectedIndex = 0;
        panel.Children.Add(new TextBlock { Text = "Predefined known folder", Foreground = Brushes.Black, Margin = new Thickness(0, 8, 0, 2) });
        AutomationProperties.SetName(_knownFolderPresets, "Predefined known folder");
        panel.Children.Add(_knownFolderPresets);
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        _attempts.Text = "FolderOk attempts: 0";
        _lastAttempt.Text = "No FolderOk selection yet.";
        if (CreateDialog() is not { } dialog)
        {
            return;
        }

        _lastDialog = dialog;
        _lastReject = _reject.IsChecked == true;
        _lastRejectFirst = _rejectFirst.IsChecked == true;
        _reopen.IsEnabled = true;
        PresentFolderDialog(dialog);
    }

    private void Reopen(object sender, RoutedEventArgs e)
    {
        if (_lastDialog is { } dialog)
        {
            PresentFolderDialog(dialog);
        }
    }

    private void PresentFolderDialog(OpenFolderDialog dialog)
    {
        _attempts.Text = "FolderOk attempts: 0";
        _lastAttempt.Text = "No FolderOk selection yet.";
        var attempts = 0;
        CancelEventHandler observe = (_, args) =>
        {
            _attempts.Text = $"FolderOk attempts: {++attempts}";
            _lastAttempt.Text = $"Last FolderOk: {(args.Cancel ? "vetoed" : "allowed")}{Environment.NewLine}{string.Join(Environment.NewLine, dialog.FolderNames)}";
        };
        dialog.FolderOk += observe;
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            var culture = _dialogCulture.SelectedIndex switch { 1 => "en-US", 2 => "fr-FR", 3 => "fr-CA", 4 => "ja-JP", _ => null };
            if (culture is not null)
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            }

            DisplayResult(_implicitOwner.IsChecked == true ? dialog.ShowDialog() : dialog.ShowDialog(this), dialog);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
            dialog.FolderOk -= observe;
        }
    }

    /// <summary>Updates the selected paths and safe names after a chooser result.</summary>
    /// <param name="result">The dialog result.</param>
    /// <param name="dialog">The dialog containing the selected folders.</param>
    internal void DisplayResult(bool? result, OpenFolderDialog dialog)
    {
        _result.Text = FolderDialogDemo.Describe(result, dialog);
        _names.Text = FolderDialogDemo.DescribeNames(result, dialog);
        _description.Text = $"Dialog description: {dialog}";
    }

    private void ResetOptions(object sender, RoutedEventArgs e)
    {
        if ((_lastDialog ?? CreateDialog(allowInvalidValues: true)) is not { } dialog)
        {
            return;
        }

        dialog.Reset();
        if (_lastDialog is not null)
        {
            _reject.IsChecked = _lastReject;
            _rejectFirst.IsChecked = _lastRejectFirst;
        }

        _title.Text = dialog.Title;
        _initial.Text = dialog.InitialDirectory;
        _fallback.Text = dialog.DefaultDirectory;
        _root.Text = dialog.RootDirectory;
        _name.Text = dialog.FolderName;
        _place.Text = string.Empty;
        _additionalPlaces.Text = string.Empty;
        _orderedPlaces.Text = string.Empty;
        _client.Text = dialog.ClientGuid?.ToString() ?? string.Empty;
        _tag.Text = dialog.Tag as string ?? string.Empty;
        _knownFolder.Text = string.Empty;
        _knownFolderPresets.SelectedIndex = 0;
        _multiple.IsChecked = dialog.Multiselect;
        _recent.IsChecked = dialog.AddToRecent;
        _links.IsChecked = dialog.DereferenceLinks;
        _hidden.IsChecked = dialog.ShowHiddenItems;
        _validate.IsChecked = dialog.ValidateNames;
        _nullPlaces.IsChecked = dialog.CustomPlaces is null;
        _result.Text = "Dialog options reset. Tag and the FolderOk rejection setting are retained.";
        _names.Text = string.Empty;
        _description.Text = $"Dialog description: {dialog}";
        _attempts.Text = "FolderOk attempts: 0";
        _lastAttempt.Text = "No FolderOk selection yet.";
    }

    internal OpenFolderDialog? CreateDialog(bool allowInvalidValues = false)
    {
        Guid? client = null;
        if (!string.IsNullOrWhiteSpace(_client.Text))
        {
            if (Guid.TryParse(_client.Text, out var parsed))
            {
                client = parsed;
            }
            else if (!allowInvalidValues)
            {
                _result.Text = "Enter a valid client GUID or leave it empty.";
                _names.Text = string.Empty;
                return null;
            }
        }

        Guid? knownFolder = null;
        if (_nullPlaces.IsChecked != true && !string.IsNullOrWhiteSpace(_knownFolder.Text))
        {
            if (Guid.TryParse(_knownFolder.Text, out var parsed))
            {
                knownFolder = parsed;
            }
            else if (!allowInvalidValues)
            {
                _result.Text = "Enter a valid known-folder GUID or leave it empty.";
                _names.Text = string.Empty;
                return null;
            }
        }

        IReadOnlyList<FileDialogCustomPlace>? orderedPlaces = null;
        if (_nullPlaces.IsChecked != true && !allowInvalidValues &&
            !FolderDialogDemo.TryParseOrderedPlaces(_orderedPlaces.Text, out orderedPlaces, out var placeError))
        {
            _result.Text = placeError;
            _names.Text = string.Empty;
            return null;
        }

        var options = new FolderDialogOptions(_title.Text, _initial.Text, _fallback.Text, _root.Text, _name.Text, _place.Text,
            client, _multiple.IsChecked == true, _recent.IsChecked == true, _links.IsChecked == true,
            _hidden.IsChecked == true, _validate.IsChecked == true, _reject.IsChecked == true, knownFolder, _rejectFirst.IsChecked == true,
            _additionalPlaces.Text, _nullPlaces.IsChecked == true, orderedPlaces);
        var dialog = FolderDialogDemo.Create(options);
        dialog.Tag = _tag.Text;
        return dialog;
    }
}
