// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/MS/Internal/Documents/FindToolBar.xaml.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using ShapePath = System.Windows.Shapes.Path;

namespace MS.Internal.Documents;

/// <summary>The tool bar that the document viewers show to search the text of their document: a search box, buttons for the previous and the next match and a menu of options.</summary>
internal sealed class FindToolBar : ToolBar
{
    /// <summary>The maximum length of the search text.</summary>
    private const int MaxSearchLength = 255;

    /// <summary>The prompt that the search box shows while it is empty.</summary>
    private const string PromptText = "Type text to find...";

    /// <summary>The margin of the border around the search controls.</summary>
    private const string BorderMargin = "5,1,0,1";

    /// <summary>The path of the arrow of the button to the previous match.</summary>
    private const string PreviousArrow = "F1 M 4,0 L 4,7 L -2,3.818359";

    /// <summary>The path of the arrow of the button to the next match.</summary>
    private const string NextArrow = "F1 M -1,0 L -1,7 L 5,3.818359";

    /// <summary>The width of the canvas of an arrow.</summary>
    private const double ArrowWidth = 6;

    /// <summary>The height of the canvas of an arrow.</summary>
    private const double ArrowHeight = 7;

    /// <summary>The search box.</summary>
    private readonly TextBox _findTextBox = new() { MaxLength = MaxSearchLength };

    /// <summary>The prompt that is visible while the search box is empty.</summary>
    private readonly Label _findTextLabel = new() { Content = PromptText, FontStyle = FontStyles.Italic };

    /// <summary>The button to the previous match.</summary>
    private readonly Button _findPreviousButton = new() { IsEnabled = false, ToolTip = "Find Previous" };

    /// <summary>The button to the next match.</summary>
    private readonly Button _findNextButton = new() { IsEnabled = false, ToolTip = "Find Next" };

    /// <summary>The option to match whole words only.</summary>
    private readonly MenuItem _wholeWordItem = new() { IsCheckable = true, Header = "Match _whole word only" };

    /// <summary>The option to match the case.</summary>
    private readonly MenuItem _caseItem = new() { IsCheckable = true, Header = "Match _case" };

    /// <summary>The option to match the diacritics.</summary>
    private readonly MenuItem _diacriticItem = new() { IsCheckable = true, Header = "Match _diacritic" };

    /// <summary>The option to match the kashida.</summary>
    private readonly MenuItem _kashidaItem = new() { IsCheckable = true, Header = "Match _kashida" };

    /// <summary>The option to match the hamza of the alef.</summary>
    private readonly MenuItem _alefHamzaItem = new() { IsCheckable = true, Header = "Match _alef hamza" };

    /// <summary>Whether the search goes up the document.</summary>
    private bool _searchUp;

    /// <summary>Whether a document is available to search.</summary>
    private bool _documentLoaded;

    /// <summary>Initializes a new instance of the <see cref="FindToolBar"/> class.</summary>
    internal FindToolBar()
    {
        Language = XmlLanguage.GetLanguage("en-US");
        SetValue(ToolBarTray.IsLockedProperty, true);
        SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Continue);
        SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Continue);
        SetValue(FocusManager.IsFocusScopeProperty, false);
        var styles = PresentationUIResources.CreateFindToolBarStyles();
        var arrows = PresentationUIResources.CreateFindArrowBrush();
        _findTextLabel.Style = styles.Label;
        _findTextBox.Style = styles.TextBox;
        _findTextBox.ToolTip = "Search for a word or phrase in this document.";
        ToolTipService.SetShowOnDisabled(_findTextBox, true);
        _findTextBox.TextChanged += OnFindTextBoxChanged;
        _findTextBox.PreviewKeyDown += OnFindTextBoxPreviewKeyDown;
        ConfigureButton(_findPreviousButton, styles.Button, CreateArrow(PreviousArrow, arrows), OnFindPreviousClick);
        ConfigureButton(_findNextButton, styles.Button, CreateArrow(NextArrow, arrows), OnFindNextClick);
        _ = Items.Add(CreateContent(styles));
    }

    /// <summary>Occurs when the find next or the find previous button is clicked, or the Enter key is pressed in the search box.</summary>
    internal event EventHandler? FindClicked;

    /// <summary>Gets the text to search for, which is the text of the search box.</summary>
    internal string SearchText => _findTextBox.Text;

    /// <summary>Gets or sets a value indicating whether the search goes up from the current position instead of down.</summary>
    internal bool SearchUp { get => _searchUp; set => _searchUp = value; }

    /// <summary>Gets a value indicating whether the search is case sensitive.</summary>
    internal bool MatchCase => _caseItem.IsChecked;

    /// <summary>Gets a value indicating whether the search finds whole words only.</summary>
    internal bool MatchWholeWord => _wholeWordItem.IsChecked;

    /// <summary>Gets a value indicating whether the search matches diacritics.</summary>
    internal bool MatchDiacritic => _diacriticItem.IsChecked;

    /// <summary>Gets a value indicating whether the search matches kashida.</summary>
    internal bool MatchKashida => _kashidaItem.IsChecked;

    /// <summary>Gets a value indicating whether the search matches the hamza of the alef.</summary>
    internal bool MatchAlefHamza => _alefHamzaItem.IsChecked;

    /// <summary>Gets a value indicating whether a document is loaded, which enables the search.</summary>
    internal bool FindEnabled => _documentLoaded;

    /// <summary>Gets or sets a value indicating whether a document is available to search.</summary>
    internal bool DocumentLoaded
    {
        get => _documentLoaded;
        set
        {
            if (_documentLoaded == value)
            {
                return;
            }

            _documentLoaded = value;
            UpdateButtonState();
        }
    }

    /// <summary>Gets the search box.</summary>
    internal TextBox FindTextBox => _findTextBox;

    /// <summary>Gets the button to the previous match.</summary>
    internal Button FindPreviousButton => _findPreviousButton;

    /// <summary>Gets the button to the next match.</summary>
    internal Button FindNextButton => _findNextButton;

    /// <summary>Gets the option to match whole words only.</summary>
    internal MenuItem WholeWordMenuItem => _wholeWordItem;

    /// <summary>Gets the option to match the case.</summary>
    internal MenuItem CaseMenuItem => _caseItem;

    /// <summary>Gets the option to match the diacritics.</summary>
    internal MenuItem DiacriticMenuItem => _diacriticItem;

    /// <summary>Gets the option to match the kashida.</summary>
    internal MenuItem KashidaMenuItem => _kashidaItem;

    /// <summary>Gets the option to match the hamza of the alef.</summary>
    internal MenuItem AlefHamzaMenuItem => _alefHamzaItem;

    /// <summary>Gives the search box the focus once the tool bar is visible.</summary>
    internal void GoToTextBox() =>
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(OnGoToTextBox), null);

    /// <summary>Creates the arrow of a button.</summary>
    /// <param name="data">The path of the arrow.</param>
    /// <param name="fill">The brush of the arrow.</param>
    /// <returns>The canvas that holds the arrow.</returns>
    private static Canvas CreateArrow(string data, Brush fill)
    {
        var canvas = new Canvas { Width = ArrowWidth, Height = ArrowHeight };
        _ = canvas.Children.Add(new ShapePath { Data = Geometry.Parse(data), Fill = fill });
        return canvas;
    }

    /// <summary>Gives a button its style, content and click handler.</summary>
    /// <param name="button">The button.</param>
    /// <param name="style">The style.</param>
    /// <param name="content">The content.</param>
    /// <param name="click">The click handler.</param>
    private static void ConfigureButton(Button button, Style style, object content, RoutedEventHandler click)
    {
        button.Style = style;
        button.Content = content;
        ToolTipService.SetShowOnDisabled(button, true);
        button.Click += click;
    }

    /// <summary>Creates the border that wraps the search controls.</summary>
    /// <param name="styles">The styles of the controls.</param>
    /// <returns>The border.</returns>
    private Border CreateContent(PresentationUIResources.FindToolBarStyles styles)
    {
        var grid = new Grid { VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent };
        _ = grid.Children.Add(_findTextLabel);
        _ = grid.Children.Add(_findTextBox);
        var options = new MenuItem { Style = styles.OptionsMenuItem, IsTabStop = true, ToolTip = "Find..." };
        KeyboardNavigation.SetDirectionalNavigation(options, KeyboardNavigationMode.Continue);
        KeyboardNavigation.SetTabNavigation(options, KeyboardNavigationMode.Continue);
        ToolTipService.SetShowOnDisabled(options, true);
        _ = options.Items.Add(_wholeWordItem);
        _ = options.Items.Add(_caseItem);
        _ = options.Items.Add(_diacriticItem);
        _ = options.Items.Add(_kashidaItem);
        _ = options.Items.Add(_alefHamzaItem);
        var menu = new Menu { IsTabStop = false, IsMainMenu = false, VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent };
        KeyboardNavigation.SetDirectionalNavigation(menu, KeyboardNavigationMode.Continue);
        KeyboardNavigation.SetTabNavigation(menu, KeyboardNavigationMode.Continue);
        _ = menu.Items.Add(options);
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        _ = panel.Children.Add(grid);
        _ = panel.Children.Add(_findPreviousButton);
        _ = panel.Children.Add(_findNextButton);
        _ = panel.Children.Add(menu);
        var border = new Border
        {
            BorderThickness = new(1),
            Padding = new(0),
            Margin = (Thickness)new ThicknessConverter().ConvertFromInvariantString(BorderMargin)!,
            Background = SystemColors.WindowBrush,
            Child = panel,
            SnapsToDevicePixels = true,
        };
        border.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkBrushKey);
        return border;
    }

    /// <summary>Gives the search box the focus.</summary>
    /// <param name="parameter">Not used.</param>
    /// <returns>Null.</returns>
    private object? OnGoToTextBox(object? parameter)
    {
        _ = _findTextBox.Focus();
        return null;
    }

    /// <summary>Hides the prompt while the search box has text, and updates the buttons.</summary>
    /// <param name="sender">The search box.</param>
    /// <param name="e">The event data.</param>
    private void OnFindTextBoxChanged(object sender, TextChangedEventArgs e)
    {
        _findTextLabel.Visibility = _findTextBox.Text.Length >= 1 ? Visibility.Hidden : Visibility.Visible;
        UpdateButtonState();
    }

    /// <summary>Searches when the Enter key is pressed in the search box.</summary>
    /// <param name="sender">The search box.</param>
    /// <param name="e">The event data.</param>
    private void OnFindTextBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!FindEnabled || e.Key is not (Key.Return or Key.Execute))
        {
            return;
        }

        e.Handled = true;
        FindClicked?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Enables the buttons only while a document is loaded.</summary>
    private void UpdateButtonState()
    {
        _findPreviousButton.IsEnabled = FindEnabled;
        _findNextButton.IsEnabled = FindEnabled;
    }

    /// <summary>Searches down the document.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private void OnFindNextClick(object sender, RoutedEventArgs e)
    {
        _searchUp = false;
        FindClicked?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Searches up the document.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event data.</param>
    private void OnFindPreviousClick(object sender, RoutedEventArgs e)
    {
        _searchUp = true;
        FindClicked?.Invoke(this, EventArgs.Empty);
    }
}
