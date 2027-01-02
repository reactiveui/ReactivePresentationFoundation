// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace OperationsDashboard.App;

/// <summary>Shows auto-generated text, Boolean and enum columns.</summary>
internal sealed class DataGridWindow : Window
{
    private readonly DataGrid _grid;
    private readonly TextBlock _status = new() { Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock _optionalFlagStatus = new() { Text = "Optional flag: unset", Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

    /// <summary>Creates the data-grid workspace.</summary>
    internal DataGridWindow()
    {
        Title = "Data grid";
        Width = 700;
        Height = 455;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Data grid", FontSize = 24 });
        panel.Children.Add(new TextBlock { Text = "Select an asset to edit its name, status and online flag. Try cancelling a status edit or committing a grouped online edit.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) });
        _grid = new DataGrid { AutoGenerateColumns = true, CanUserAddRows = false, Height = 230 };
        _grid.SelectionChanged += (_, _) => UpdateStatus();
        var assets = new[]
        {
            new GridAsset { Name = "North pump", State = GridAssetState.Running, Online = true },
            new GridAsset { Name = "South pump", State = GridAssetState.Standby, Online = false },
        };
        foreach (var asset in assets)
        {
            asset.PropertyChanged += (_, _) => UpdateStatus();
        }

        _grid.ItemsSource = assets;
        _grid.Columns.Add(new DataGridComboBoxColumn
        {
            Header = "State (value)",
            ItemsSource = new[]
            {
                new GridStateChoice { Value = GridAssetState.Running, Label = "Running" },
                new GridStateChoice { Value = GridAssetState.Standby, Label = "Standby" },
            },
            DisplayMemberPath = nameof(GridStateChoice.Label),
            SelectedValuePath = nameof(GridStateChoice.Value),
            SelectedValueBinding = new System.Windows.Data.Binding(nameof(GridAsset.State)),
        });
        panel.Children.Add(_grid);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var select = new Button { Content = "Select first asset", Padding = new Thickness(12, 4, 12, 4) };
        select.Click += (_, _) => _grid.SelectedIndex = 0;
        actions.Children.Add(select);
        var accent = new Style(typeof(ComboBox), DataGridComboBoxColumn.DefaultElementStyle);
        accent.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.DarkBlue));
        var toggleStyle = new Button { Content = "Toggle status style", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        toggleStyle.Click += (_, _) =>
        {
            foreach (var column in _grid.Columns)
            {
                if (column is DataGridComboBoxColumn status && Equals(status.Header, nameof(GridAsset.State)))
                {
                    status.ElementStyle = ReferenceEquals(status.ElementStyle, accent) ? DataGridComboBoxColumn.DefaultElementStyle : accent;

                    // Microsoft WPF does not rebuild existing combo box cells when their column style changes.
                    _ = _grid.CommitEdit(DataGridEditingUnit.Row, true);
                    _grid.Items.Refresh();
                    _grid.UpdateLayout();
                    break;
                }
            }
        };
        actions.Children.Add(toggleStyle);
        var editStatus = new Button { Content = "Edit status", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        editStatus.Click += (_, _) =>
        {
            if (_grid.SelectedItem is not GridAsset item)
            {
                return;
            }

            foreach (var column in _grid.Columns)
            {
                if (column is DataGridComboBoxColumn status && Equals(status.Header, "State (value)"))
                {
                    _grid.CurrentCell = new DataGridCellInfo(item, status);
                    if (_grid.BeginEdit() && status.GetCellContent(item) is ComboBox editor)
                    {
                        editor.BindingGroup ??= new System.Windows.Data.BindingGroup();
                    }

                    break;
                }
            }
        };
        actions.Children.Add(editStatus);
        var cancel = new Button { Content = "Cancel edit", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        cancel.Click += (_, _) => _grid.CancelEdit(DataGridEditingUnit.Cell);
        actions.Children.Add(cancel);
        panel.Children.Add(actions);
        var rowActions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var editOnline = new Button { Content = "Edit online as row", Padding = new Thickness(12, 4, 12, 4) };
        editOnline.Click += (_, _) =>
        {
            if (_grid.SelectedItem is not GridAsset item || _grid.ItemContainerGenerator.ContainerFromItem(item) is not DataGridRow row)
            {
                return;
            }

            row.BindingGroup ??= new System.Windows.Data.BindingGroup();
            row.BindingGroup.SharesProposedValues = true;
            foreach (var column in _grid.Columns)
            {
                if (column is DataGridCheckBoxColumn)
                {
                    _grid.CurrentCell = new DataGridCellInfo(item, column);
                    _ = _grid.BeginEdit();
                    break;
                }
            }
        };
        rowActions.Children.Add(editOnline);
        var commitRow = new Button { Content = "Commit row", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        commitRow.Click += (_, _) => _ = _grid.CommitEdit(DataGridEditingUnit.Row, true);
        rowActions.Children.Add(commitRow);
        var convertFlag = new Button { Content = "Convert optional flag", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        var converter = new NullableBoolConverter();
        string[] flagInputs = ["true", "false", string.Empty];
        var nextFlag = 0;
        convertFlag.Click += (_, _) =>
        {
            var value = converter.ConvertFromInvariantString(flagInputs[nextFlag]);
            nextFlag = (nextFlag + 1) % flagInputs.Length;
            _optionalFlagStatus.Text = value switch { true => "Optional flag: true", false => "Optional flag: false", _ => "Optional flag: unset" };
        };
        rowActions.Children.Add(convertFlag);
        rowActions.Children.Add(_optionalFlagStatus);
        panel.Children.Add(rowActions);
        panel.Children.Add(_status);
        Content = panel;
        UpdateStatus();
    }

    /// <summary>Gets the grid used by the showcase probe.</summary>
    internal DataGrid Grid => _grid;

    /// <summary>Gets the latest selection message.</summary>
    internal string Status => _status.Text;

    /// <summary>Gets the latest nullable Boolean conversion result.</summary>
    internal string OptionalFlagStatus => _optionalFlagStatus.Text;

    /// <summary>Displays the selected asset.</summary>
    private void UpdateStatus() => _status.Text = _grid.SelectedItem is GridAsset asset ? $"Selected: {asset.Name}" : "No asset selected.";
}

/// <summary>Identifies an asset's operating state.</summary>
public enum GridAssetState
{
    /// <summary>The asset is running.</summary>
    Running,
    /// <summary>The asset is standing by.</summary>
    Standby,
}

/// <summary>A display label and value for the value-bound status column.</summary>
public sealed class GridStateChoice
{
    /// <summary>Gets or sets the status value.</summary>
    public GridAssetState Value { get; set; }

    /// <summary>Gets or sets the label.</summary>
    public string Label { get; set; } = string.Empty;
}

/// <summary>A row in the data-grid workspace.</summary>
public sealed class GridAsset : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private GridAssetState _state;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the asset name.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
            {
                return;
            }

            _name = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    /// <summary>Gets or sets the operating state.</summary>
    public GridAssetState State
    {
        get => _state;
        set
        {
            if (_state == value)
            {
                return;
            }

            _state = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(State)));
        }
    }

    /// <summary>Gets or sets whether the asset is online.</summary>
    public bool Online { get; set; }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the data-grid workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The routed click event.</param>
    private void OpenDataGrid(object sender, RoutedEventArgs e)
    {
        var window = new DataGridWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
