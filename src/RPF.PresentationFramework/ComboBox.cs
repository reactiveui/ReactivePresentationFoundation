// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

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
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)
        {
            CoerceValueCallback = static (owner, baseValue) => owner is ComboBox { IsLoaded: true } ? baseValue : false,
        });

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

    /// <summary>Stores the search timeout in milliseconds.</summary>
    private const long SearchTimeout = 1000;

    /// <summary>The name of the text box of an editable combo box in the template.</summary>
    private const string EditableTextBoxTemplateName = "PART_EditableTextBox";

    /// <summary>The name of the popup that shows the drop-down in the template.</summary>
    private const string PopupTemplateName = "PART_Popup";

    /// <summary>The name of the items presenter that shows the items in the popup of the template.</summary>
    private const string ItemsPresenterTemplateName = "ItemsPresenter";

    /// <summary>Authorizes selected face item updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItem), typeof(object), typeof(ComboBox), new(string.Empty));

    /// <summary>Authorizes selected face template updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplatePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemTemplate), typeof(DataTemplate), typeof(ComboBox), new((object?)null));

    /// <summary>Authorizes selected face string format updates.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemStringFormatPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemStringFormat), typeof(string), typeof(ComboBox), new((object?)null));

    /// <summary>Coordinates retained item containers and source occurrences.</summary>
    private ComboBoxItems? _comboItems;

    /// <summary>Stores the popup of the template, or null while the template has none.</summary>
    private Primitives.Popup? _popupPart;

    /// <summary>Stores the text box of the template of an editable combo box, or null while the template has none.</summary>
    private TextBox? _editableTextBoxSite;

    /// <summary>Stores the popup adapter.</summary>
    private ComboBoxDropDown? _dropDown;

    /// <summary>Stores whether the desired dropdown currently owns a native presentation.</summary>
    private bool _isDropDownPresented;

    /// <summary>Retains the selected visual projection across layout passes.</summary>
    private ComboBoxSelectionVisual? _selectionVisual;

    /// <summary>Stores the incremental search text.</summary>
    private string _search = string.Empty;

    /// <summary>Stores when the last search character arrived.</summary>
    private long _searchTime;

    /// <summary>Enables text search by default for combo boxes.</summary>
    static ComboBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ComboBox), new FrameworkPropertyMetadata(typeof(ComboBox)));
        SelectionBoxItemProperty = SelectionBoxItemPropertyKey.DependencyProperty;
        SelectionBoxItemTemplateProperty = SelectionBoxItemTemplatePropertyKey.DependencyProperty;
        SelectionBoxItemStringFormatProperty = SelectionBoxItemStringFormatPropertyKey.DependencyProperty;
        IsSelectionBoxHighlightedProperty = IsSelectionBoxHighlightedPropertyKey.DependencyProperty;
        IsTextSearchEnabledProperty.OverrideMetadata(typeof(ComboBox), new FrameworkPropertyMetadata(true));
        RegisterCaptureHandlers();
    }

    /// <summary>Gets or sets whether the dropdown is open.</summary>
    public bool IsDropDownOpen { get => (bool)GetValue(IsDropDownOpenProperty)!; set => SetValue(IsDropDownOpenProperty, value); }

    /// <summary>Gets or sets the maximum dropdown height.</summary>
    [TypeConverter(typeof(LengthConverter))]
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

    /// <summary>Gets the owned dropdown item host.</summary>
    internal Panel DropDownItems => ComboItems.Host;

    /// <summary>Gets the text box of the template that edits the text of an editable combo box, or null while the template has none.</summary>
    internal TextBox? EditableTextBoxSite => _editableTextBoxSite;

    /// <summary>Gets the popup the template of the combo box shows the drop-down in, or null while the template has none.</summary>
    internal Primitives.Popup? TemplatePopup => _popupPart;

    /// <summary>Gets the presenter that shows the items in the popup of the template, or null while the template has none.</summary>
    internal ItemsPresenter? TemplateItemsPresenter => GetTemplateChild(ItemsPresenterTemplateName) as ItemsPresenter;

    /// <inheritdoc/>
    internal override bool SynchronizesContainerSelection => false;

    /// <inheritdoc/>
    internal override bool UsesBaseItemPresentationTree => false;

    /// <inheritdoc/>
    internal override ItemContainerCoordinator? Containers => _isDropDownPresented ? ComboItems.Coordinator : base.Containers;

    /// <inheritdoc/>
    internal override bool PresentsContainersItself => _isDropDownPresented;

    /// <summary>Gets the lazily created retained-item coordinator.</summary>
    private ComboBoxItems ComboItems => _comboItems ??= CreateComboBoxItems();

    /// <summary>Finds the popup and the text box of the template, and connects the text box to the text of the combo box.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachTemplateParts();
        _editableTextBoxSite = GetTemplateChild(EditableTextBoxTemplateName) as TextBox;
        _popupPart = GetTemplateChild(PopupTemplateName) as Primitives.Popup;
        _editableTextBoxSite?.TextChanged += HandleEditorTextChanged;
        _editableTextBoxSite?.SelectionChanged += HandleEditorSelectionChanged;
        RefreshSelectionBox();
    }

    /// <summary>Leaves collection reconciliation to the occurrence-aware combo adapter.</summary>
    internal override void ReconcileSelectionAfterItemsChanged()
    {
    }

    /// <inheritdoc/>
    internal override int RelativeSourceIndexFromContainer(UIElement container) => ComboItems.IndexFromContainer(container);

    /// <inheritdoc/>
    internal override bool IsRelativeSourceHost(DependencyObject host) => ReferenceEquals(host, DropDownItems);

    /// <summary>Makes the dropdown item host the panel <see cref="ItemsControl.ItemsPanel"/> describes, before the dropdown shows it.</summary>
    internal void PrepareDropDownItemsHost()
    {
        // Containers the generator created while the dropdown was closed would keep explicit containers away from the dropdown.
        ReleaseGeneratedContainers();
        var template = ItemsPanel;
        ComboItems.UseItemsPanel(ReferenceEquals(template, ItemsPanelProperty.DefaultMetadata.DefaultValue) ? null : template);
    }

    /// <summary>Creates or refreshes the popup's retained containers.</summary>
    internal void RealizeDropDownItems() => ComboItems.Realize();

    /// <summary>Releases popup containers and generated data contexts.</summary>
    internal void ReleaseDropDownItems() => ComboItems.ReleaseVisuals();

    /// <summary>Refreshes the face after explicit selected content changes.</summary>
    internal void RefreshSelectedItem()
    {
        SetCurrentValue(TextProperty, GetItemText(SelectedItem));
        RefreshSelectionBox();
        InvalidateMeasure();
    }

    /// <summary>Commits direct changes to an explicit or generated selection flag.</summary>
    /// <param name="container">The changed item.</param>
    internal void ContainerSelectionChanged(ListBoxItem container)
    {
        if (ComboItems.IsSynchronizing)
        {
            return;
        }

        var index = ComboItems.IndexFromContainer(container);
        if (index < 0 || (!container.IsSelected && SelectedIndex != index))
        {
            return;
        }

        CommitSelectionAtIndex(container.IsSelected ? index : -1);
        ComboItems.Synchronize();
    }

    /// <summary>Defers a container event until peer flags have been committed.</summary>
    /// <param name="container">The changed item.</param>
    /// <param name="selected">Its new selected flag.</param>
    /// <returns>Whether the event was deferred.</returns>
    internal bool DeferContainerEvent(ListBoxItem container, bool selected) => ComboItems.DeferEvent(container, selected);

    /// <summary>Selects a pointer-activated dropdown item and returns focus to its owner.</summary>
    /// <param name="container">The activated item.</param>
    internal void ActivateContainer(ListBoxItem container)
    {
        var index = ComboItems.IndexFromContainer(container);
        if (index < 0 || !IsEnabled || !IsEligibleItem(index))
        {
            return;
        }

        SetCurrentValue(SelectedIndexProperty, index);
        SetCurrentValue(IsDropDownOpenProperty, false);
        _ = Focus();
    }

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

        var textPath = GetTextPath();
        var displayItem = textPath.Length == 0 && item is ComboBoxItem container ? container.Content : item;
        return displayItem is TextBlock text && textPath.Length == 0
            ? text.Text
            : ReadMemberPath(displayItem, textPath)?.ToString() ?? string.Empty;
    }

    /// <summary>Searches the same item collection for owner and popup text recipients.</summary>
    /// <param name="e">The committed text event.</param>
    internal void HandleTextSearch(TextCompositionEventArgs e)
    {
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

    /// <summary>Re-coerces the requested dropdown state when presentation connectivity changes.</summary>
    internal override void OnPresentationLifetimeChanged()
    {
        base.OnPresentationLifetimeChanged();
        CoerceValue(IsDropDownOpenProperty);
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ComboBoxAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new ComboBoxItem();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ComboBoxItem;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (ReferenceEquals(element, item))
        {
            base.PrepareContainerForItemOverride(element, item);
            return;
        }

        if (element is not ComboBoxItem container || container.Owner is not null ||
            (container.ComboBoxOwner is not null && !ReferenceEquals(container.ComboBoxOwner, this)))
        {
            throw new InvalidOperationException("A ComboBox item container must be an unowned ComboBoxItem.");
        }

        base.PrepareContainerForItemOverride(element, item);
        container.ComboBoxOwner = this;
        ComboItems.SynchronizePrepared(container);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ComboBoxItem container && ReferenceEquals(container.ComboBoxOwner, this))
        {
            container.SetHighlighted(false);
            if (!ReferenceEquals(element, item) || !Items.Contains(item))
            {
                container.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
                container.ComboBoxOwner = null;
            }
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        ComboItems.ItemsChanged(e);
        RefreshSelectedItem();
        _dropDown?.Refresh();
    }

    /// <summary>Updates the text and presentation after selection commits.</summary>
    /// <param name="e">The selection change.</param>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        ComboItems.Synchronize();
        _dropDown?.RevealSelectedItem();
        if (!_isUpdatingText)
        {
            SetCurrentValue(TextProperty, GetItemText(SelectedItem));
        }

        RefreshSelectionBox();
        base.OnSelectionChanged(e);
    }

    /// <summary>Updates dropdown lifetime and selected-item presentation.</summary>
    /// <param name="e">The changed property.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_comboItems is not null && !IsSelectionUpdating &&
            (e.Property == SelectedIndexProperty || e.Property == SelectedItemProperty || e.Property == SelectedValueProperty))
        {
            _comboItems.Synchronize();
            RefreshSelectionBox();
        }

        UpdateDropDownIfNeeded(e.Property);
        RefreshSelectionBoxIfNeeded(e.Property);
        RaiseAutomationPropertyChanged(e);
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
        HandleTextSearch(e);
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

    /// <summary>Checks whether a key navigates combo box items.</summary>
    /// <param name="key">The input key.</param>
    /// <returns>Whether the key is a supported navigation key.</returns>
    private static bool IsNavigationKey(Key key) =>
        key is Input.Key.Up or Input.Key.Down or Input.Key.Home or Input.Key.End;

    /// <summary>Disconnects the parts of a template that is replaced.</summary>
    private void DetachTemplateParts()
    {
        _editableTextBoxSite?.TextChanged -= HandleEditorTextChanged;
        _editableTextBoxSite?.SelectionChanged -= HandleEditorSelectionChanged;
        _editableTextBoxSite = null;
        _popupPart = null;
    }

    /// <summary>Creates the retained-item coordinator after construction has completed.</summary>
    /// <returns>The retained-item coordinator.</returns>
    private ComboBoxItems CreateComboBoxItems() =>
        new(this, GetContainerForItemOverride, IsItemItsOwnContainerOverride, PrepareContainerForItemOverride, ClearContainerForItemOverride);

    /// <summary>Gets the effective searchable member path.</summary>
    /// <returns>The attached text path or display member path.</returns>
    private string GetTextPath()
    {
        var path = TextSearch.GetTextPath(this);
        return path.Length > 0 ? path : DisplayMemberPath;
    }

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
        var index = FindPrefixMatch(searchText, comparison);
        if (index < 0)
        {
            return false;
        }

        SetCurrentValue(SelectedIndexProperty, index);
        return true;
    }

    /// <summary>Updates the dropdown when its open state changes.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateDropDownIfNeeded(DependencyProperty property)
    {
        if (property == IsDropDownOpenProperty)
        {
            UpdateDropDown();
            CoerceValue(IsSelectionBoxHighlightedProperty);
            return;
        }

        if (!IsDropDownOpen || !_isDropDownPresented || _dropDown is null)
        {
            return;
        }

        if (property == ItemsPanelProperty)
        {
            // The open dropdown shows the previous host: it is taken down and shown again with the new one.
            _dropDown.Reopen();
            return;
        }

        if (!AffectsDropDownPresentation(property))
        {
            return;
        }

        _dropDown.Refresh();
    }

    /// <summary>Updates the selection presentation when an input changes.</summary>
    /// <param name="property">The changed property.</param>
    private void RefreshSelectionBoxIfNeeded(DependencyProperty property)
    {
        if (!AffectsSelectionFace(property))
        {
            return;
        }

        RefreshSelectionBox();
        InvalidateMeasure();
    }

    /// <summary>Updates the properties that describe the selection box, and the text of the text box of an editable combo box.</summary>
    private void RefreshSelectionBox()
    {
        var content = GetSelectedContent();
        var template = GetSelectedTemplate();
        var templateSelector = GetSelectedTemplateSelector();
        SetValue(SelectionBoxItemPropertyKey, ProjectSelectionContent(content, template, templateSelector) ?? string.Empty);
        SetValue(SelectionBoxItemTemplatePropertyKey, template);
        SetValue(SelectionBoxItemStringFormatPropertyKey, ItemStringFormat);
        if (_isUpdatingText || _editableTextBoxSite is not { } site || site.Text == Text)
        {
            return;
        }

        _isUpdatingText = true;
        try
        {
            site.Text = Text;
        }
        finally
        {
            _isUpdatingText = false;
        }
    }

    /// <summary>Gets selected content using explicit-container and display-path precedence.</summary>
    /// <returns>The selected face content.</returns>
    private object? GetSelectedContent()
    {
        if (ItemTemplate is null && DisplayMemberPath.Length > 0)
        {
            return ReadMemberPath(SelectedItem, DisplayMemberPath);
        }

        return SelectedItem is ComboBoxItem container ? container.Content : SelectedItem ?? Text;
    }

    /// <summary>Gets the selected item's effective template.</summary>
    /// <returns>The explicit or owner item template.</returns>
    private DataTemplate? GetSelectedTemplate() =>
        SelectedItem is ComboBoxItem container ? container.ContentTemplate : ItemTemplate;

    /// <summary>Gets the selected item's effective template selector.</summary>
    /// <returns>The explicit or owner item template selector.</returns>
    private DataTemplateSelector? GetSelectedTemplateSelector() =>
        SelectedItem is ComboBoxItem container ? container.ContentTemplateSelector : ItemTemplateSelector;

    /// <summary>Projects a selected visual without transferring its visual parent.</summary>
    /// <param name="content">The selected content.</param>
    /// <param name="template">The effective content template.</param>
    /// <param name="templateSelector">The effective template selector.</param>
    /// <returns>The content displayed by the selection face.</returns>
    private object? ProjectSelectionContent(object? content, DataTemplate? template, DataTemplateSelector? templateSelector)
    {
        if (content is not UIElement visual || template is not null || templateSelector is not null)
        {
            _selectionVisual = null;
            return content;
        }

        ValidateSelectionVisual(visual);
        if (!ReferenceEquals(_selectionVisual?.Source, visual))
        {
            _selectionVisual = new(visual);
        }

        return _selectionVisual;
    }

    /// <summary>Rejects a drawing projection that would recursively draw its own selection box.</summary>
    /// <param name="visual">The selected visual.</param>
    private void ValidateSelectionVisual(UIElement visual)
    {
        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, visual))
            {
                throw new InvalidOperationException("A ComboBox selection cannot contain its own selection face.");
            }
        }
    }

    /// <summary>Applies dropdown lifetime and publishes its state.</summary>
    private void UpdateDropDown()
    {
        ComboItems.Synchronize();
        if (IsDropDownOpen && IsLoaded)
        {
            if (_isDropDownPresented)
            {
                return;
            }

            // The dropdown realizes its containers while it opens, which needs it to present them.
            _isDropDownPresented = true;

            // The capture is taken first, so that the popup of the drop-down does not take it for itself.
            TakeDropDownCapture();
            try
            {
                (_dropDown ??= new(this)).Open();
            }
            catch
            {
                ReleaseDropDownCapture();
                _isDropDownPresented = false;
                throw;
            }

            OnDropDownOpened(EventArgs.Empty);
            return;
        }

        if (!_isDropDownPresented)
        {
            return;
        }

        ReleaseDropDownCapture();
        _isDropDownPresented = false;
        _dropDown?.Close();
        OnDropDownClosed(EventArgs.Empty);
    }

    /// <summary>Commits keyboard movement within the item collection.</summary>
    /// <param name="key">The navigation key.</param>
    /// <returns>Whether a selection navigation key was handled.</returns>
    private bool TryNavigateItem(Key key)
    {
        if (Items.IsEmpty || !IsNavigationKey(key))
        {
            return false;
        }

        var direction = key is Input.Key.Up or Input.Key.End ? -1 : 1;
        var index = GetNavigationStartIndex(key);
        while (index >= 0 && index < Items.Count && !IsEligibleItem(index))
        {
            index += direction;
        }

        if (index < 0 || index >= Items.Count)
        {
            return true;
        }

        SetCurrentValue(SelectedIndexProperty, index);
        return true;
    }

    /// <summary>Gets the first candidate index for a navigation key.</summary>
    /// <param name="key">The navigation key.</param>
    /// <returns>The first candidate index.</returns>
    private int GetNavigationStartIndex(Key key) => key switch
    {
        Input.Key.Home => 0,
        Input.Key.End => Items.Count - 1,
        Input.Key.Up => SelectedIndex < 0 ? Items.Count - 1 : SelectedIndex - 1,
        _ => SelectedIndex + 1,
    };

    /// <summary>Checks explicit container input eligibility without excluding selectable data values.</summary>
    /// <param name="index">The source occurrence.</param>
    /// <returns>Whether input may select this occurrence.</returns>
    private bool IsEligibleItem(int index) => Items[index] is not ComboBoxItem container ||
        (container.IsEnabled && container.Visibility == Visibility.Visible && ReferenceEquals(container.ComboBoxOwner, this));
}
