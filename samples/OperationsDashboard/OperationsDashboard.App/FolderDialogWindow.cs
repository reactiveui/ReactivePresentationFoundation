// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Automation;
using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Lets an operator exercise common folder chooser options.</summary>
public sealed partial class FolderDialogWindow : Window
{
    /// <summary>The ChooserHeight layout value.</summary>
    private const int ChooserHeight = 780;

    /// <summary>The ActionSpacing layout value.</summary>
    private const int ActionSpacing = 8;

    /// <summary>The OptionBottomSpacing layout value.</summary>
    private const int OptionBottomSpacing = 6;

    /// <summary>The ChooserWidth layout value.</summary>
    private const int ChooserWidth = 720;

    /// <summary>The OptionRightSpacing layout value.</summary>
    private const int OptionRightSpacing = 12;

    /// <summary>The PanelSpacing layout value.</summary>
    private const int PanelSpacing = 16;

    /// <summary>The HeadingSize layout value.</summary>
    private const int HeadingSize = 22;

    /// <summary>The EnglishCultureIndex choice value.</summary>
    private const int EnglishCultureIndex = 1;

    /// <summary>The CanadianFrenchCultureIndex choice value.</summary>
    private const int CanadianFrenchCultureIndex = 3;

    /// <summary>The LabelBottomSpacing choice value.</summary>
    private const int LabelBottomSpacing = 2;

    /// <summary>The JapaneseCultureIndex choice value.</summary>
    private const int JapaneseCultureIndex = 4;

    /// <summary>The FrenchCultureIndex choice value.</summary>
    private const int FrenchCultureIndex = 2;

    /// <summary>The initial attempt count.</summary>
    private const string NoAttempts = "FolderOk attempts: 0";

    /// <summary>The initial attempt description.</summary>
    private const string NoSelection = "No FolderOk selection yet.";

    /// <summary>The title state for the folder chooser.</summary>
    private readonly TextBox _title = new() { Text = "Choose a folder" };

    /// <summary>The initial state for the folder chooser.</summary>
    private readonly TextBox _initial = new();

    /// <summary>The fallback state for the folder chooser.</summary>
    private readonly TextBox _fallback = new();

    /// <summary>The root state for the folder chooser.</summary>
    private readonly TextBox _root = new();

    /// <summary>The name state for the folder chooser.</summary>
    private readonly TextBox _name = new();

    /// <summary>The place state for the folder chooser.</summary>
    private readonly TextBox _place = new();

    /// <summary>The client state for the folder chooser.</summary>
    private readonly TextBox _client = new();

    /// <summary>The tag state for the folder chooser.</summary>
    private readonly TextBox _tag = new();

    /// <summary>The known folder state for the folder chooser.</summary>
    private readonly TextBox _knownFolder = new();

    /// <summary>The additional places state for the folder chooser.</summary>
    private readonly TextBox _additionalPlaces = new() { AcceptsReturn = true, Height = 72, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    /// <summary>The ordered places state for the folder chooser.</summary>
    private readonly TextBox _orderedPlaces = new() { AcceptsReturn = true, Height = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    /// <summary>The known folder presets state for the folder chooser.</summary>
    private readonly ComboBox _knownFolderPresets = new();

    /// <summary>The dialog culture state for the folder chooser.</summary>
    private readonly ComboBox _dialogCulture = new();

    /// <summary>The multiple state for the folder chooser.</summary>
    private readonly CheckBox _multiple = new() { Content = "Allow multiple folders" };

    /// <summary>The recent state for the folder chooser.</summary>
    private readonly CheckBox _recent = new() { Content = "Add to recent", IsChecked = true };

    /// <summary>The links state for the folder chooser.</summary>
    private readonly CheckBox _links = new() { Content = "Follow links", IsChecked = true };

    /// <summary>The hidden state for the folder chooser.</summary>
    private readonly CheckBox _hidden = new() { Content = "Show hidden items" };

    /// <summary>The validate state for the folder chooser.</summary>
    private readonly CheckBox _validate = new() { Content = "Validate names", IsChecked = true };

    /// <summary>The reject state for the folder chooser.</summary>
    private readonly CheckBox _reject = new() { Content = "Reject selection in FolderOk" };

    /// <summary>The reject first state for the folder chooser.</summary>
    private readonly CheckBox _rejectFirst = new() { Content = "Reject first selection once per dialog" };

    /// <summary>The implicit owner state for the folder chooser.</summary>
    private readonly CheckBox _implicitOwner = new() { Content = "Use the active window as owner" };

    /// <summary>The null places state for the folder chooser.</summary>
    private readonly CheckBox _nullPlaces = new() { Content = "Ignore places (null collection)" };

    /// <summary>The reopen state for the folder chooser.</summary>
    private readonly Button _reopen = new() { Content = "Reopen last dialog", Padding = new(ActionSpacing), Margin = new(ActionSpacing, 0, 0, 0), IsEnabled = false };

    /// <summary>The result state for the folder chooser.</summary>
    private readonly TextBlock _result = new() { Text = "No folder selected.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };

    /// <summary>The names state for the folder chooser.</summary>
    private readonly TextBlock _names = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };

    /// <summary>The description state for the folder chooser.</summary>
    private readonly TextBlock _description = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };

    /// <summary>The attempts state for the folder chooser.</summary>
    private readonly TextBlock _attempts = new() { Text = NoAttempts, Foreground = Brushes.Black };

    /// <summary>The last attempt state for the folder chooser.</summary>
    private readonly TextBlock _lastAttempt = new() { Text = NoSelection, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black };

    /// <summary>The last dialog state for the folder chooser.</summary>
    private OpenFolderDialog? _lastDialog;

    /// <summary>The last reject state for the folder chooser.</summary>
    private bool _lastReject;

    /// <summary>The last reject first state for the folder chooser.</summary>
    private bool _lastRejectFirst;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogWindow"/> class.</summary>
    public FolderDialogWindow()
    {
        Title = "Nexus Operations · folder chooser";
        Width = ChooserWidth;
        Height = ChooserHeight;
        Background = Brushes.WhiteSmoke;
        var panel = new StackPanel { Margin = new(PanelSpacing) };
        _ = panel.Children.Add(new TextBlock { Text = "Folder chooser", FontSize = HeadingSize, Foreground = Brushes.Black });
        AddChooserFields(panel);
        AddPlaceActions(panel);
        AddChooserOptions(panel);
        AddChooserActions(panel);
        AddShutdownExperiment(panel);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    /// <summary>Gets the instance available for another presentation.</summary>
    internal OpenFolderDialog? LastDialog => _lastDialog;

    /// <summary>Updates the selected paths and safe names after a chooser result.</summary>
    /// <param name="result">The dialog result.</param>
    /// <param name="dialog">The dialog containing the selected folders.</param>
    internal void DisplayResult(bool? result, OpenFolderDialog dialog)
    {
        _result.Text = FolderDialogDemo.Describe(result, dialog);
        _names.Text = FolderDialogDemo.DescribeNames(result, dialog);
        _description.Text = $"Dialog description: {dialog}";
    }

    /// <summary>Creates a chooser from the current option fields.</summary>
    /// <param name="allowInvalidValues">Whether invalid optional values may be ignored for reset.</param>
    /// <returns>The configured chooser, or null when validation fails.</returns>
    internal OpenFolderDialog? CreateDialog(bool allowInvalidValues = false)
    {
        if (!TryGetClient(allowInvalidValues, out var client))
        {
            return null;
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

        var options = new FolderDialogOptions(
            _title.Text,
            _initial.Text,
            _fallback.Text,
            _root.Text,
            _name.Text,
            _place.Text,
            client,
            _multiple.IsChecked == true,
            _recent.IsChecked == true,
            _links.IsChecked == true,
            _hidden.IsChecked == true,
            _validate.IsChecked == true,
            _reject.IsChecked == true,
            knownFolder,
            _rejectFirst.IsChecked == true,
            _additionalPlaces.Text,
            _nullPlaces.IsChecked == true,
            orderedPlaces);
        var dialog = FolderDialogDemo.Create(options);
        dialog.Tag = _tag.Text;
        return dialog;
    }

    /// <summary>Adds a labeled and accessible text field.</summary>
    /// <param name="panel">The containing panel.</param>
    /// <param name="label">The field label.</param>
    /// <param name="field">The input field.</param>
    private static void AddField(Panel panel, string label, TextBox field)
    {
        _ = panel.Children.Add(new TextBlock { Text = label, Foreground = Brushes.Black, Margin = new(0, ActionSpacing, 0, LabelBottomSpacing) });
        AutomationProperties.SetName(field, label);
        _ = panel.Children.Add(field);
    }

    /// <summary>Adds the chooser option fields.</summary>
    /// <param name="panel">The containing panel.</param>
    private void AddChooserFields(Panel panel)
    {
        AddField(panel, "Dialog title", _title);
        _ = panel.Children.Add(new TextBlock { Text = "Dialog UI language", Foreground = Brushes.Black, Margin = new(0, ActionSpacing, 0, LabelBottomSpacing) });
        foreach (var language in new[] { "Current language", "English", "French", "French (Canada)", "Japanese" })
        {
            _ = _dialogCulture.Items.Add(language);
        }

        _dialogCulture.SelectedIndex = 0;
        AutomationProperties.SetName(_dialogCulture, "Dialog UI language");
        _ = panel.Children.Add(_dialogCulture);
        _ = panel.Children.Add(new TextBlock { Text = "Some native dialog text follows the operating system language.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
        AddField(panel, "Initial directory", _initial);
        AddField(panel, "Default directory", _fallback);
        AddField(panel, "Root directory hint", _root);
        AddField(panel, "Initial folder name", _name);
        var homeVariable = OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME";
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(homeVariable)))
        {
            _ = panel.Children.Add(new TextBlock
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
        _ = panel.Children.Add(new TextBlock
        {
            Text = "These entries append after Custom place, Additional custom places and Known-folder GUID. Move, edit or delete " +
                "lines to change their order; path: preserves all following spaces. Add buttons transfer the current path or " +
                "known-folder GUID into this list, so you can interleave several of each.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
    }

    /// <summary>Adds the ordered-place actions.</summary>
    /// <param name="panel">The containing panel.</param>
    private void AddPlaceActions(Panel panel)
    {
        var placeActions = new WrapPanel();
        var addPath = new Button { Content = "Add path to ordered list", Padding = new(ActionSpacing) };
        addPath.Click += (_, _) =>
        {
            if (_place.Text.Length == 0)
            {
                return;
            }

            AppendOrderedPlace($"path:{_place.Text}");
            _place.Text = string.Empty;
        };
        _ = placeActions.Children.Add(addPath);
        var addKnown = new Button { Content = "Add known folder to ordered list", Padding = new(ActionSpacing), Margin = new(ActionSpacing, 0, 0, 0) };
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
        _ = placeActions.Children.Add(addKnown);
        _ = panel.Children.Add(placeActions);
    }

    /// <summary>Adds the chooser flags and their explanations.</summary>
    /// <param name="panel">The containing panel.</param>
    private void AddChooserOptions(Panel panel)
    {
        var options = new WrapPanel { Margin = new(0, ActionSpacing, 0, ActionSpacing) };
        foreach (var option in new[] { _multiple, _recent, _links, _hidden, _validate, _reject, _rejectFirst, _implicitOwner, _nullPlaces })
        {
            option.Foreground = Brushes.Black;
            option.Margin = new(0, 0, OptionRightSpacing, OptionBottomSpacing);
            _ = options.Children.Add(option);
        }

        _ = panel.Children.Add(options);
        _ = panel.Children.Add(new TextBlock
        {
            Text = "The first-selection rejection is used once for each dialog. Reopening or resetting that dialog keeps the " +
                "handler and its used state; Choose folder creates a new dialog.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
        _ = panel.Children.Add(new TextBlock
        {
            Text = "To try folder validation, allow multiple folders and enter quoted folder names in the chooser, including a " +
                "name that does not exist.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
        _ = panel.Children.Add(new TextBlock { Text = "Selecting a folder does not grant permission to access its contents.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black });
    }

    /// <summary>Adds chooser actions and result fields.</summary>
    /// <param name="panel">The containing panel.</param>
    private void AddChooserActions(Panel panel)
    {
        var actions = new WrapPanel();
        var choose = new Button { Content = "Choose folder", Padding = new(ActionSpacing), HorizontalAlignment = HorizontalAlignment.Left };
        choose.Click += Choose;
        _ = actions.Children.Add(choose);
        _reopen.Click += Reopen;
        _ = actions.Children.Add(_reopen);
        var reset = new Button { Content = "Reset dialog options", Padding = new(ActionSpacing), Margin = new(ActionSpacing, 0, 0, 0) };
        reset.Click += ResetOptions;
        _ = actions.Children.Add(reset);
        _ = panel.Children.Add(actions);
        _ = panel.Children.Add(new TextBlock
        {
            Text = "Reopen uses the last dialog's retained options and selection. Reset also resets that dialog.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Black,
        });
        _ = panel.Children.Add(_result);
        _ = panel.Children.Add(_names);
        _ = panel.Children.Add(_description);
        _ = panel.Children.Add(_attempts);
        _ = panel.Children.Add(_lastAttempt);
    }

    /// <summary>Validates the optional client identifier.</summary>
    /// <param name="allowInvalidValues">Whether invalid values may be ignored.</param>
    /// <param name="client">The parsed identifier.</param>
    /// <returns>Whether dialog creation can continue.</returns>
    private bool TryGetClient(bool allowInvalidValues, out Guid? client)
    {
        client = null;
        if (string.IsNullOrWhiteSpace(_client.Text))
        {
            return true;
        }

        if (Guid.TryParse(_client.Text, out var parsed))
        {
            client = parsed;
            return true;
        }

        if (allowInvalidValues)
        {
            return true;
        }

        _result.Text = "Enter a valid client GUID or leave it empty.";
        _names.Text = string.Empty;
        return false;
    }

    /// <summary>Appends a place while retaining its exact path text.</summary>
    /// <param name="entry">The place entry.</param>
    private void AppendOrderedPlace(string entry) => _orderedPlaces.Text +=
        (_orderedPlaces.Text.Length == 0 || _orderedPlaces.Text.EndsWith('\n') ? string.Empty : Environment.NewLine) + entry;

    /// <summary>Adds the predefined known-folder choices.</summary>
    /// <param name="panel">The containing panel.</param>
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
            _ = _knownFolderPresets.Items.Add(name);
        }

        _knownFolderPresets.SelectionChanged += (_, _) =>
        {
            var index = _knownFolderPresets.SelectedIndex;
            _knownFolder.Text = index >= 0 ? choices[index].Place?.KnownFolder.ToString() ?? string.Empty : string.Empty;
        };
        _knownFolderPresets.SelectedIndex = 0;
        _ = panel.Children.Add(new TextBlock { Text = "Predefined known folder", Foreground = Brushes.Black, Margin = new(0, ActionSpacing, 0, LabelBottomSpacing) });
        AutomationProperties.SetName(_knownFolderPresets, "Predefined known folder");
        _ = panel.Children.Add(_knownFolderPresets);
    }

    /// <summary>Creates and presents a new chooser.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="e">The routed action.</param>
    private void Choose(object sender, RoutedEventArgs e)
    {
        _attempts.Text = NoAttempts;
        _lastAttempt.Text = NoSelection;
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

    /// <summary>Presents the retained chooser.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="e">The routed action.</param>
    private void Reopen(object sender, RoutedEventArgs e)
    {
        if (_lastDialog is not { } dialog)
        {
            return;
        }

        PresentFolderDialog(dialog);
    }

    /// <summary>Observes a presentation using the selected interface language.</summary>
    /// <param name="dialog">The chooser to present.</param>
    private void PresentFolderDialog(OpenFolderDialog dialog)
    {
        _attempts.Text = NoAttempts;
        _lastAttempt.Text = NoSelection;
        var attempts = 0;
        CancelEventHandler observe = (_, args) =>
        {
            attempts++;
            _attempts.Text = $"FolderOk attempts: {attempts}";
            _lastAttempt.Text = FolderDialogDemo.DescribeAttempt(dialog, args.Cancel);
        };
        dialog.FolderOk += observe;
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            var culture = _dialogCulture.SelectedIndex switch
            {
                EnglishCultureIndex => "en-US",
                FrenchCultureIndex => "fr-FR",
                CanadianFrenchCultureIndex => "fr-CA",
                JapaneseCultureIndex => "ja-JP",
                _ => null,
            };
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

    /// <summary>Resets chooser options while preserving retained handler state.</summary>
    /// <param name="sender">The action button.</param>
    /// <param name="e">The routed action.</param>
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
        _attempts.Text = NoAttempts;
        _lastAttempt.Text = NoSelection;
    }
}
