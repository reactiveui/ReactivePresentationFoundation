// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays one selected item with a clickable dropdown list.</summary>
public partial class ComboBox : Primitives.Selector
{
    /// <summary>Identifies whether the dropdown is open.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(ComboBox),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the maximum dropdown height.</summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
        nameof(MaxDropDownHeight),
        typeof(double),
        typeof(ComboBox),
        new(360.0),
        static value => value is double height && !double.IsNaN(height) && height >= 0);

    /// <summary>Identifies whether the selection text is editable.</summary>
    public static readonly DependencyProperty IsEditableProperty =
        DependencyProperty.Register(
        nameof(IsEditable),
        typeof(bool),
        typeof(ComboBox),
        new(false));

    /// <summary>Identifies whether the text editor is read-only.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(ComboBox),
        new(false));

    /// <summary>Identifies the selection text.</summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(ComboBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies whether editing keeps the dropdown open.</summary>
    public static readonly DependencyProperty StaysOpenOnEditProperty =
        DependencyProperty.Register(
        nameof(StaysOpenOnEdit),
        typeof(bool),
        typeof(ComboBox),
        new(false));

    /// <summary>Identifies the read-only selected face item.</summary>
    public static readonly DependencyProperty SelectionBoxItemProperty;

    /// <summary>Identifies the read-only selected face template.</summary>
    public static readonly DependencyProperty SelectionBoxItemTemplateProperty;

    /// <summary>Identifies the read-only selected face string format.</summary>
    public static readonly DependencyProperty SelectionBoxItemStringFormatProperty;

    /// <summary>Stores the width reserved for the dropdown button.</summary>
    private const double DropDownButtonWidth = 24;

    /// <summary>Stores the minimum selection face width.</summary>
    private const double MinimumFaceWidth = 48;

    /// <summary>Stores the vertical font padding.</summary>
    private const double FontPadding = 10;

    /// <summary>Stores the indicator inset.</summary>
    private const double IndicatorInset = 16;

    /// <summary>Stores the indicator width.</summary>
    private const double IndicatorWidth = 8;

    /// <summary>Stores the indicator thickness.</summary>
    private const double IndicatorThickness = 2;

    /// <summary>Stores the search timeout in milliseconds.</summary>
    private const long SearchTimeout = 1000;

    /// <summary>Authorizes selected face item updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItem), typeof(object), typeof(ComboBox), new(string.Empty));

    /// <summary>Authorizes selected face template updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplatePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemTemplate), typeof(DataTemplate), typeof(ComboBox), new((object?)null));

    /// <summary>Authorizes selected face string format updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemStringFormatPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemStringFormat), typeof(string), typeof(ComboBox), new((object?)null));

    /// <summary>Stores the clickable selected-item face.</summary>
    private readonly Button _face = new() { Padding = new(6, 3, DropDownButtonWidth, 3) };

    /// <summary>Stores the editable selection text.</summary>
    private readonly TextBox _editor = new();

    /// <summary>Stores the popup adapter.</summary>
    private ComboBoxDropDown? _dropDown;

    /// <summary>Stores the incremental search text.</summary>
    private string _search = string.Empty;

    /// <summary>Stores when the last search character arrived.</summary>
    private long _searchTime;

    /// <summary>Enables text search by default for combo boxes.</summary>
    static ComboBox()
    {
        SelectionBoxItemProperty = SelectionBoxItemPropertyKey.DependencyProperty;
        SelectionBoxItemTemplateProperty = SelectionBoxItemTemplatePropertyKey.DependencyProperty;
        SelectionBoxItemStringFormatProperty = SelectionBoxItemStringFormatPropertyKey.DependencyProperty;
        IsTextSearchEnabledProperty.OverrideMetadata(typeof(ComboBox), new FrameworkPropertyMetadata(true));
    }

    /// <summary>Initializes a new instance of the <see cref="ComboBox"/> class.</summary>
    public ComboBox()
    {
        AddChildVisual(_face);
        AddChildVisual(_editor);
        _editor.TextChanged += HandleEditorTextChanged;
        _face.Click += (_, _) => SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
        Items.CollectionChanged += (_, _) => _dropDown?.Refresh();
        Unloaded += (_, _) => SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <summary>Gets or sets whether the dropdown is open.</summary>
    public bool IsDropDownOpen { get => (bool)GetValue(IsDropDownOpenProperty)!; set => SetValue(IsDropDownOpenProperty, value); }

    /// <summary>Gets or sets the maximum dropdown height.</summary>
    public double MaxDropDownHeight { get => (double)GetValue(MaxDropDownHeightProperty)!; set => SetValue(MaxDropDownHeightProperty, value); }

    /// <summary>Gets or sets whether text can be edited.</summary>
    public bool IsEditable { get => (bool)GetValue(IsEditableProperty)!; set => SetValue(IsEditableProperty, value); }

    /// <summary>Gets or sets whether the editor rejects text changes.</summary>
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty)!; set => SetValue(IsReadOnlyProperty, value); }

    /// <summary>Gets or sets the selection text.</summary>
    public string Text { get => (string?)GetValue(TextProperty) ?? string.Empty; set => SetValue(TextProperty, value); }

    /// <summary>Gets or sets whether editing leaves the dropdown open.</summary>
    public bool StaysOpenOnEdit { get => (bool)GetValue(StaysOpenOnEditProperty)!; set => SetValue(StaysOpenOnEditProperty, value); }

    /// <summary>Gets the item displayed in the selection face.</summary>
    public object? SelectionBoxItem => GetValue(SelectionBoxItemProperty);

    /// <summary>Gets the selected-item template.</summary>
    public DataTemplate? SelectionBoxItemTemplate => (DataTemplate?)GetValue(SelectionBoxItemTemplateProperty);

    /// <summary>Gets the selected-item string format.</summary>
    public string? SelectionBoxItemStringFormat => (string?)GetValue(SelectionBoxItemStringFormatProperty);

    /// <summary>Routes popup key events through the same navigation behavior.</summary>
    /// <param name="e">The key event.</param>
    internal void HandleNavigation(KeyEventArgs e)
    {
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        if (TogglesDropDown(e))
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
        }
        else if (e.Key is Input.Key.Escape or Input.Key.Return && IsDropDownOpen)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            _ = Focus();
        }
        else if (!TryNavigateItem(e.Key))
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Obtains item text using attached text, text path, or display member path.</summary>
    /// <param name="item">The item to describe.</param>
    /// <returns>The searchable display text.</returns>
    internal string GetItemText(object? item)
    {
        if (item is DependencyObject dependencyObject && TextSearch.GetText(dependencyObject) is { Length: > 0 } attachedText)
        {
            return attachedText;
        }

        var path = TextSearch.GetTextPath(this);
        return ReadMemberPath(item, path.Length > 0 ? path : DisplayMemberPath)?.ToString() ?? string.Empty;
    }

    /// <summary>Updates the text and presentation after selection commits.</summary>
    /// <param name="e">The selection change.</param>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        SetCurrentValue(TextProperty, GetItemText(SelectedItem));
        RefreshFace();
        base.OnSelectionChanged(e);
    }

    /// <summary>Measures the selected-item face.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        RefreshFace();
        _face.Measure(availableSize);
        _editor.Measure(new(Math.Max(0, availableSize.Width - DropDownButtonWidth), availableSize.Height));
        var desiredWidth = IsEditable ? _editor.DesiredSize.Width + DropDownButtonWidth : _face.DesiredSize.Width;
        var desiredHeight = IsEditable ? _editor.DesiredSize.Height : _face.DesiredSize.Height;
        return new(Math.Max(MinimumFaceWidth, desiredWidth), Math.Max(FontSize + FontPadding, desiredHeight));
    }

    /// <summary>Arranges the clickable face.</summary>
    /// <param name="finalSize">The final space.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        var faceBounds = IsEditable
            ? new Rect(
        Math.Max(0, finalSize.Width - DropDownButtonWidth),
        0,
        Math.Min(DropDownButtonWidth, finalSize.Width),
        finalSize.Height)
            : new(0, 0, finalSize.Width, finalSize.Height);
        _face.Arrange(faceBounds);
        _editor.Arrange(new(0, 0, Math.Max(0, finalSize.Width - DropDownButtonWidth), finalSize.Height));
    }

    /// <summary>Draws the dropdown indicator.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var indicatorBounds = new Rect(
        Math.Max(0, RenderSize.Width - IndicatorInset),
        Math.Max(0, (RenderSize.Height / IndicatorThickness) - 1),
        IndicatorWidth,
        IndicatorThickness);
        drawingContext.DrawRectangle(Foreground, null, indicatorBounds);
    }

    /// <summary>Updates dropdown lifetime and selected-item presentation.</summary>
    /// <param name="e">The changed property.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        UpdateDropDownIfNeeded(e.Property);
        RefreshSelectionFaceIfNeeded(e.Property);
    }

    /// <summary>Handles selection navigation and dropdown activation.</summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        HandleNavigation(e);
    }

    /// <summary>Searches items using committed Unicode text.</summary>
    /// <param name="e">The text event.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || !IsEnabled || !IsTextSearchEnabled || string.IsNullOrEmpty(e.Text))
        {
            return;
        }

        var now = Environment.TickCount64;
        _search = GetSearchText(now, e.Text);
        _searchTime = now;
        var comparison = IsTextSearchCaseSensitive ? StringComparison.CurrentCulture : StringComparison.CurrentCultureIgnoreCase;
        e.Handled = TrySelectText(_search, comparison);
    }

    /// <summary>Reports whether a property changes the selection face.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the face needs refreshing.</returns>
    private static bool AffectsSelectionFace(DependencyProperty property) =>
        AffectsItemPresentation(property) || AffectsEditingPresentation(property) ||
        AffectsContentAlignment(property) || AffectsFaceAppearance(property);

    /// <summary>Reports whether a property changes generated item content.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether item presentation consumes the property.</returns>
    private static bool AffectsItemPresentation(DependencyProperty property) =>
        property == ItemTemplateProperty || property == ItemTemplateSelectorProperty || property == DisplayMemberPathProperty;

    /// <summary>Reports whether a property changes editable presentation.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the editor consumes the property.</returns>
    private static bool AffectsEditingPresentation(DependencyProperty property) =>
        property == TextProperty || property == IsEditableProperty || property == IsReadOnlyProperty;

    /// <summary>Reports whether a property changes composed content alignment.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether content alignment consumes the property.</returns>
    private static bool AffectsContentAlignment(DependencyProperty property) =>
        property == HorizontalContentAlignmentProperty || property == VerticalContentAlignmentProperty;

    /// <summary>Reports whether a property changes the face's inherited appearance.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether face appearance consumes the property.</returns>
    private static bool AffectsFaceAppearance(DependencyProperty property) =>
        property == FontSizeProperty || property == ForegroundProperty || property == IsEnabledProperty;

    /// <summary>Reports whether an open dropdown must rebuild its composed item buttons.</summary>
    /// <param name="property">The changed owner property.</param>
    /// <returns>Whether dropdown item presentation consumes the property.</returns>
    private static bool AffectsDropDownPresentation(DependencyProperty property) =>
        AffectsItemPresentation(property) || AffectsContentAlignment(property) ||
        property == FontSizeProperty || property == ForegroundProperty;

    /// <summary>Determines whether a key toggles the dropdown.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>Whether to toggle the dropdown.</returns>
    private static bool TogglesDropDown(KeyEventArgs e) =>
        e.Key == Input.Key.F4 || (e.Key is Input.Key.Down or Input.Key.Up && (e.Modifiers & Input.ModifierKeys.Alt) != 0);

    /// <summary>Gets the accumulated search text for a committed character.</summary>
    /// <param name="now">The current tick count.</param>
    /// <param name="text">The committed text.</param>
    /// <returns>The updated search text.</returns>
    private string GetSearchText(long now, string text) =>
        now - _searchTime > SearchTimeout
            ? text
            : _search + text;

    /// <summary>Selects the first item that starts with the search text.</summary>
    /// <param name="searchText">The text to find.</param>
    /// <param name="comparison">The comparison rules.</param>
    /// <returns>Whether an item was selected.</returns>
    private bool TrySelectText(string searchText, StringComparison comparison)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (!GetItemText(Items[index]).StartsWith(searchText, comparison))
            {
                continue;
            }

            SetCurrentValue(SelectedIndexProperty, index);
            return true;
        }

        return false;
    }

    /// <summary>Updates the dropdown when its open state changes.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateDropDownIfNeeded(DependencyProperty property)
    {
        if (property == IsDropDownOpenProperty)
        {
            UpdateDropDown();
            return;
        }

        if (!IsDropDownOpen || !AffectsDropDownPresentation(property))
        {
            return;
        }

        _dropDown?.Refresh();
    }

    /// <summary>Updates the selection presentation when an input changes.</summary>
    /// <param name="property">The changed property.</param>
    private void RefreshSelectionFaceIfNeeded(DependencyProperty property)
    {
        if (!AffectsSelectionFace(property))
        {
            return;
        }

        RefreshFace();
        InvalidateMeasure();
    }

    /// <summary>Updates the composed selection face.</summary>
    private void RefreshFace()
    {
        if (_face is null)
        {
            return;
        }

        var content = ItemTemplate is null && DisplayMemberPath.Length > 0
            ? ReadMemberPath(SelectedItem, DisplayMemberPath)
            : SelectedItem ?? Text;
        _face.Content = IsEditable ? null : content;
        SetValue(SelectionBoxItemPropertyKey, _face.Content ?? string.Empty);
        SetValue(SelectionBoxItemTemplatePropertyKey, ItemTemplate);
        _face.ContentTemplate = ItemTemplate;
        _face.ContentTemplateSelector = ItemTemplateSelector;
        _face.FontSize = FontSize;
        _face.Foreground = Foreground;
        _face.IsEnabled = IsEnabled;
        _face.HorizontalContentAlignment = HorizontalContentAlignment;
        _face.VerticalContentAlignment = VerticalContentAlignment;
        _editor.Visibility = IsEditable ? Visibility.Visible : Visibility.Collapsed;
        _editor.IsReadOnly = IsReadOnly;
        _editor.Text = Text;
        _editor.FontSize = FontSize;
        _editor.Foreground = Foreground;
        _editor.HorizontalContentAlignment = HorizontalContentAlignment;
        _editor.VerticalContentAlignment = VerticalContentAlignment;
    }

    /// <summary>Applies dropdown lifetime and publishes its state.</summary>
    private void UpdateDropDown()
    {
        if (IsDropDownOpen)
        {
            (_dropDown ??= new(this)).Open();
            DropDownOpened?.Invoke(this, EventArgs.Empty);
            return;
        }

        _dropDown?.Close();
        DropDownClosed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits keyboard movement within the item collection.</summary>
    /// <param name="key">The navigation key.</param>
    /// <returns>Whether a selection navigation key was handled.</returns>
    private bool TryNavigateItem(Key key)
    {
        if (Items.Count == 0 || key is not (Input.Key.Up or Input.Key.Down or Input.Key.Home or Input.Key.End))
        {
            return false;
        }

        var index = key switch
        {
            Input.Key.Home => 0,
            Input.Key.End => Items.Count - 1,
            Input.Key.Up => Math.Max(0, SelectedIndex - 1),
            _ => Math.Min(Items.Count - 1, SelectedIndex + 1),
        };
        SetCurrentValue(SelectedIndexProperty, index);
        return true;
    }

    /// <summary>Commits editable text changes.</summary>
    /// <param name="sender">The text editor.</param>
    /// <param name="args">The text change.</param>
    private void HandleEditorTextChanged(object? sender, TextChangedEventArgs args)
    {
        if (!IsEditable || Text == _editor.Text)
        {
            return;
        }

        SetCurrentValue(TextProperty, _editor.Text);
    }
}
