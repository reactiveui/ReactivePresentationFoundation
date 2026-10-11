// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonComboBox.cs.
using System.Collections.Specialized;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// A combo box of the ribbon, which can host a gallery and menu items. It shows the text of the selection of the first gallery it has, in a text
/// box when it is editable.
/// </summary>
public partial class RibbonComboBox : RibbonMenuButton
{
    /// <summary>Identifies the <see cref="IsEditable"/> dependency property.</summary>
    public static readonly DependencyProperty IsEditableProperty =
        ComboBox.IsEditableProperty.AddOwner(typeof(RibbonComboBox), new FrameworkPropertyMetadata(false, OnIsEditableChanged));

    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = ComboBox.TextProperty.AddOwner(
        typeof(RibbonComboBox),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal, OnTextChanged));

    /// <summary>Identifies the <see cref="IsReadOnly"/> dependency property.</summary>
    public static readonly DependencyProperty IsReadOnlyProperty = TextBox.IsReadOnlyProperty.AddOwner(typeof(RibbonComboBox));

    /// <summary>Identifies the <see cref="ShowKeyboardCues"/> dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty = RibbonControlService.ShowKeyboardCuesProperty.AddOwner(typeof(RibbonComboBox));

    /// <summary>Identifies the <see cref="SelectionBoxWidth"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxWidthProperty =
        DependencyProperty.Register(nameof(SelectionBoxWidth), typeof(double), typeof(RibbonComboBox), new FrameworkPropertyMetadata(0.0));

    /// <summary>Identifies the <see cref="SelectionBoxItem"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemProperty;

    /// <summary>Identifies the <see cref="SelectionBoxItemTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemTemplateProperty;

    /// <summary>Identifies the <see cref="SelectionBoxItemTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemTemplateSelectorProperty;

    /// <summary>Identifies the <see cref="SelectionBoxItemStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionBoxItemStringFormatProperty;

    /// <summary>Identifies the <see cref="StaysOpenOnEdit"/> dependency property.</summary>
    public static readonly DependencyProperty StaysOpenOnEditProperty =
        ComboBox.StaysOpenOnEditProperty.AddOwner(typeof(RibbonComboBox), new FrameworkPropertyMetadata(false));

    /// <summary>The name of the template part that is the text box of an editable combo box.</summary>
    private const string EditableTextBoxTemplateName = "PART_EditableTextBox";

    /// <summary>Stores the key that writes the <see cref="SelectionBoxItem"/> property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItem), typeof(object), typeof(RibbonComboBox), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Stores the key that writes the <see cref="SelectionBoxItemTemplate"/> property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplatePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemTemplate), typeof(DataTemplate), typeof(RibbonComboBox), new FrameworkPropertyMetadata((DataTemplate)null));

    /// <summary>Stores the key that writes the <see cref="SelectionBoxItemTemplateSelector"/> property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemTemplateSelectorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(SelectionBoxItemTemplateSelector),
            typeof(DataTemplateSelector),
            typeof(RibbonComboBox),
            new FrameworkPropertyMetadata((DataTemplateSelector)null));

    /// <summary>Stores the key that writes the <see cref="SelectionBoxItemStringFormat"/> property.</summary>
    private static readonly DependencyPropertyKey SelectionBoxItemStringFormatPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SelectionBoxItemStringFormat), typeof(string), typeof(RibbonComboBox), new FrameworkPropertyMetadata((string)null));

    /// <summary>The template that shows an item that has no template as text.</summary>
    private static readonly DataTemplate StringContentTemplate = CreateStringTemplate();

    /// <summary>The text box of the template, which an editable combo box has.</summary>
    private TextBox _editableTextBoxSite;

    /// <summary>The offset of the start of the selection of the text box before the last change of its text.</summary>
    private int _textBoxSelectionStart;

    /// <summary>The first gallery of the items, which the selection and the text come from.</summary>
    private RibbonGallery _firstGallery;

    /// <summary>The item that is the first gallery, which finds the container again after it was generated again.</summary>
    private WeakReference _firstGalleryItem;

    /// <summary>The flags of the combo box.</summary>
    private BitVector32 _cacheValid = new(0);

    /// <summary>The element the selection box shows a copy of.</summary>
    private UIElement _clonedElement;

    /// <summary>The first item in the selection of the first gallery, or null when the selection is empty.</summary>
    private object _selectedItem;

    /// <summary>The selection of the first gallery that was put aside while the user edits.</summary>
    private object _cachedSelectedItem;

    /// <summary>Initializes static members of the <see cref="RibbonComboBox"/> class: the default style and the text search.</summary>
    static RibbonComboBox()
    {
        SelectionBoxItemProperty = SelectionBoxItemPropertyKey.DependencyProperty;
        SelectionBoxItemTemplateProperty = SelectionBoxItemTemplatePropertyKey.DependencyProperty;
        SelectionBoxItemTemplateSelectorProperty = SelectionBoxItemTemplateSelectorPropertyKey.DependencyProperty;
        SelectionBoxItemStringFormatProperty = SelectionBoxItemStringFormatPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonComboBox);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        IsTextSearchEnabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>The flags of the combo box.</summary>
    private enum CacheBits
    {
        /// <summary>The text is changing.</summary>
        UpdatingText = 0x08,

        /// <summary>The selected item is changing.</summary>
        UpdatingSelectedItem = 0x10,

        /// <summary>The selection of the gallery was put aside.</summary>
        IsSelectedItemCached = 0x40,

        /// <summary>The highlighted item is changing.</summary>
        UpdatingHighlightedItem = 0x80,
    }

    /// <summary>Gets or sets a value indicating whether the user can type the text, in a text box, instead of choosing it.</summary>
    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    /// <summary>
    /// Gets or sets the text of the combo box: the text of the item that is selected or highlighted, or, while the combo box is editable and no
    /// item matches, the text that was typed.
    /// </summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the text box of an editable combo box is read only.</summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Gets a value indicating whether the focus rectangle shows, which it does while the keyboard is the most recent input device.</summary>
    public bool ShowKeyboardCues => RibbonControlService.GetShowKeyboardCues(this);

    /// <summary>Gets or sets the width of the selection box, which holds the text and does not include the image and the label.</summary>
    public double SelectionBoxWidth
    {
        get => (double)GetValue(SelectionBoxWidthProperty);
        set => SetValue(SelectionBoxWidthProperty, value);
    }

    /// <summary>
    /// Gets the item the selection box shows. An item that is an element is shown as a picture of the element, any other item as it is or as text.
    /// </summary>
    public object SelectionBoxItem
    {
        get => GetValue(SelectionBoxItemProperty);
        private set => SetValue(SelectionBoxItemPropertyKey, value);
    }

    /// <summary>Gets the template that shows <see cref="SelectionBoxItem"/>.</summary>
    public DataTemplate SelectionBoxItemTemplate
    {
        get => (DataTemplate)GetValue(SelectionBoxItemTemplateProperty);
        private set => SetValue(SelectionBoxItemTemplatePropertyKey, value);
    }

    /// <summary>Gets the selector of the template that shows <see cref="SelectionBoxItem"/>.</summary>
    public DataTemplateSelector SelectionBoxItemTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(SelectionBoxItemTemplateSelectorProperty);
        private set => SetValue(SelectionBoxItemTemplateSelectorPropertyKey, value);
    }

    /// <summary>Gets the format of the string that shows <see cref="SelectionBoxItem"/>.</summary>
    public string SelectionBoxItemStringFormat
    {
        get => (string)GetValue(SelectionBoxItemStringFormatProperty);
        private set => SetValue(SelectionBoxItemStringFormatPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the drop down stays open when the text box is clicked while it is open.</summary>
    public bool StaysOpenOnEdit
    {
        get => (bool)GetValue(StaysOpenOnEditProperty);
        set => SetValue(StaysOpenOnEditProperty, value);
    }

    /// <summary>Gets the first gallery of the items, whose selection the combo box shows.</summary>
    internal RibbonGallery FirstGallery
    {
        get => _firstGallery;
        private set
        {
            if (_firstGallery is not null)
            {
                DetachGallery(_firstGallery);
            }

            _firstGallery = value;
            if (_firstGallery is not null)
            {
                AttachGallery(_firstGallery);
            }

            UpdateSelectionProperties();
        }
    }

    /// <summary>Gets or sets the text box of the template, which an editable combo box has.</summary>
    internal TextBox EditableTextBoxSite
    {
        get => _editableTextBoxSite;
        set => _editableTextBoxSite = value;
    }

    /// <summary>Gets a value indicating whether the selection of the gallery was put aside, which it is while the user chooses a new one.</summary>
    internal bool IsSelectedItemCached
    {
        get => _cacheValid[(int)CacheBits.IsSelectedItemCached];
        private set => _cacheValid[(int)CacheBits.IsSelectedItemCached] = value;
    }

    /// <summary>Gets or sets the first item in the selection; setting it selects the item in the first gallery.</summary>
    private object SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (_firstGallery is not null && !UpdatingSelectedItem)
            {
                _firstGallery.SelectedItem = value;
            }

            _selectedItem = value;
        }
    }

    /// <summary>Gets or sets the highlighted item of the first gallery.</summary>
    private object HighlightedItem
    {
        get => _firstGallery?.HighlightedItem;
        set => _firstGallery?.HighlightedItem = value;
    }

    /// <summary>Gets or sets a value indicating whether the text is changing, so that callbacks do not run again.</summary>
    private bool UpdatingText
    {
        get => _cacheValid[(int)CacheBits.UpdatingText];
        set => _cacheValid[(int)CacheBits.UpdatingText] = value;
    }

    /// <summary>Gets or sets a value indicating whether the selected item is changing, so that callbacks do not run again.</summary>
    private bool UpdatingSelectedItem
    {
        get => _cacheValid[(int)CacheBits.UpdatingSelectedItem];
        set => _cacheValid[(int)CacheBits.UpdatingSelectedItem] = value;
    }

    /// <summary>Gets or sets a value indicating whether the highlighted item is changing, so that callbacks do not run again.</summary>
    private bool UpdatingHighlightedItem
    {
        get => _cacheValid[(int)CacheBits.UpdatingHighlightedItem];
        set => _cacheValid[(int)CacheBits.UpdatingHighlightedItem] = value;
    }

    /// <summary>
    /// Gets a value indicating whether the keys move through the first gallery. The gallery never takes the keyboard focus, so the keys move through it
    /// when the combo box, its text box or its toggle button has the focus.
    /// </summary>
    private bool NavigateInFirstGallery =>
        _firstGallery is not null
        && (IsKeyboardFocused
            || EditableTextBoxSite is { IsKeyboardFocused: true }
            || PartToggleButton is { IsKeyboardFocused: true });

    /// <summary>Gets a value indicating whether the focus is in the part of the first gallery that holds its items.</summary>
    private bool IsFocusWithinFirstGalleryItemsHostSite
    {
        get
        {
            if (_firstGallery is not { IsKeyboardFocusWithin: true })
            {
                return false;
            }

            return _firstGallery.ItemsHostSite is { } galleryItemsHostSite
                ? galleryItemsHostSite.IsKeyboardFocusWithin
                : Keyboard.FocusedElement is DependencyObject focusedElement && TreeHelper.FindVisualAncestor<RibbonGalleryCategory>(focusedElement) is not null;
        }
    }

    /// <summary>
    /// Takes the template parts and, when the popup has a child, measures it, which generates the containers of the items so that the first gallery is
    /// known and the selection box can show its selection before the combo box is measured.
    /// </summary>
    public override void OnApplyTemplate()
    {
        CoerceValue(ControlSizeDefinitionProperty);
        base.OnApplyTemplate();
        if (EditableTextBoxSite is not null)
        {
            DetachTextBox(EditableTextBoxSite);
        }

        EditableTextBoxSite = GetTemplateChild(EditableTextBoxTemplateName) as TextBox;
        if (EditableTextBoxSite is not null)
        {
            AttachTextBox(EditableTextBoxSite);
        }

        // The gallery needs the visual tree for its data context, and the categories and items need it to tell their containers. Generating the
        // containers is not enough, so the popup content is laid out.
        if (Popup?.Child is null)
        {
            return;
        }

        Popup.Child.Measure(default);
        UpdateFirstGallery();
    }

    /// <summary>
    /// Takes the selection of the first gallery as the selection of the combo box, which updates its text and the selection box. The gallery calls this
    /// when its selection changes.
    /// </summary>
    internal void UpdateSelectionProperties()
    {
        try
        {
            UpdatingSelectedItem = true;

            // The selection becomes null when there is no gallery.
            SelectedItem = _firstGallery?.SelectedItem;

            // The text of the text box follows the selection.
            SelectedItemUpdated();
        }
        finally
        {
            UpdatingSelectedItem = false;
        }
    }

    /// <summary>The combo box does not take the properties the toggle button follows from itself.</summary>
    internal override void TransferPseudoInheritedProperties()
    {
    }

    /// <summary>Updates the text and the selection box when the drop down opens, and puts the selection aside.</summary>
    /// <param name="e">The event data.</param>
    internal override void OnIsDropDownOpenChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsDropDownOpenChanged(e);
        ReevaluateFocusVisual();
        if (!(bool)e.NewValue)
        {
            return;
        }

        // The text of an editable combo box is selected.
        if (IsEditable && EditableTextBoxSite is not null)
        {
            _ = EditableTextBoxSite.Focus();
            EditableTextBoxSite.SelectAll();
        }

        CacheSelectedItem();

        // The highlighted item scrolls into view in a dispatcher operation, because the scrolling only succeeds once the content of the popup is
        // loaded and connected to a presentation source, which takes a moment.
        _ = Dispatcher.BeginInvoke(() => _firstGallery?.ScrollIntoView(_firstGallery.HighlightedItem), DispatcherPriority.Render);
    }

    /// <summary>Gives the focus to the text box of an editable combo box, and shows or hides the focus rectangle.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        ReevaluateFocusVisual();

        // An editable combo box passes the focus on to its text box.
        if (!e.Handled && IsEditable && EditableTextBoxSite is not null)
        {
            RetainFocusOnEscape = RibbonHelper.IsKeyboardMostRecentInputDevice();
            if (ReferenceEquals(e.OriginalSource, this))
            {
                _ = EditableTextBoxSite.Focus();
                e.Handled = true;
            }
            else if (ReferenceEquals(e.OriginalSource, EditableTextBoxSite))
            {
                EditableTextBoxSite.SelectAll();
            }
        }

        base.OnGotKeyboardFocus(e);
    }

    /// <summary>Shows or hides the focus rectangle.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        ReevaluateFocusVisual();
    }

    /// <summary>Creates the automation peer.</summary>
    /// <returns>The peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonComboBoxAutomationPeer(this);

    /// <summary>Finds the first gallery again when the items change.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        UpdateFirstGallery();
    }

    /// <summary>Takes the container of the first gallery when a new one was generated for it.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        // A new container of the item of the first gallery replaces the reference to the gallery.
        if (element is RibbonGallery gallery && _firstGalleryItem is { IsAlive: true } && Equals(_firstGalleryItem.Target, item))
        {
            FirstGallery = gallery;
        }

        base.PrepareContainerForItemOverride(element, item);
    }

    /// <summary>Forgets the first gallery when its container is cleared.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (_firstGalleryItem is { IsAlive: true } && Equals(_firstGalleryItem.Target, item))
        {
            FirstGallery = null;
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Updates the editable text box and the selection box when the combo box becomes editable or not.</summary>
    /// <param name="d">The combo box.</param>
    /// <param name="e">The event data.</param>
    private static void OnIsEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonComboBox)d).Update();

    /// <summary>Tells the automation peer about the new text, and searches the first gallery for the item that has it.</summary>
    /// <param name="d">The combo box.</param>
    /// <param name="e">The event data.</param>
    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var comboBox = (RibbonComboBox)d;

        // The value of the peer is the text the user cares about, which is the selected value.
        (UIElementAutomationPeer.FromElement(comboBox) as RibbonComboBoxAutomationPeer)?.RaiseValuePropertyChangedEvent((string)e.OldValue, (string)e.NewValue);
        comboBox.TextUpdated((string)e.NewValue, false);
    }

    /// <summary>Creates the template that shows an item as text.</summary>
    /// <returns>The sealed template.</returns>
    private static DataTemplate CreateStringTemplate()
    {
        var template = new DataTemplate
        {
            Factory = static _ =>
            {
                var text = new TextBlock();
                _ = text.SetBinding(TextBlock.TextProperty, new Binding());
                return text;
            },
        };
        template.Seal();
        return template;
    }

    /// <summary>Finds the first gallery of the items: the container of the first item that is a gallery.</summary>
    private void UpdateFirstGallery()
    {
        _firstGalleryItem = null;
        RibbonGallery firstGallery = null;
        foreach (var item in Items)
        {
            firstGallery = ItemContainerGenerator.ContainerFromItem(item) as RibbonGallery;
            if (firstGallery is null)
            {
                continue;
            }

            _firstGalleryItem = new(item);
            break;
        }

        FirstGallery = firstGallery;
    }

    /// <summary>Listens to the events of a gallery that is the first gallery, and makes its items stop taking the focus.</summary>
    /// <param name="gallery">The gallery.</param>
    private void AttachGallery(RibbonGallery gallery)
    {
        gallery.ShouldGalleryItemsAcquireFocus = false;
        gallery.HighlightChanged += OnGalleryHighlightChanged;
        gallery.SelectionChanged += OnGallerySelectionChanged;
        gallery.AddHandler(RibbonGalleryItem.SelectedEvent, new RoutedEventHandler(OnGalleryItemSelectionChanged));
        gallery.AddHandler(RibbonGalleryItem.UnselectedEvent, new RoutedEventHandler(OnGalleryItemSelectionChanged));
        gallery.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnGalleryGotKeyboardFocus), true);
    }

    /// <summary>Stops listening to the events of a gallery that is no longer the first gallery, and lets its items take the focus again.</summary>
    /// <param name="gallery">The gallery.</param>
    private void DetachGallery(RibbonGallery gallery)
    {
        gallery.ShouldGalleryItemsAcquireFocus = true;
        gallery.HighlightChanged -= OnGalleryHighlightChanged;
        gallery.SelectionChanged -= OnGallerySelectionChanged;
        gallery.RemoveHandler(RibbonGalleryItem.SelectedEvent, new RoutedEventHandler(OnGalleryItemSelectionChanged));
        gallery.RemoveHandler(RibbonGalleryItem.UnselectedEvent, new RoutedEventHandler(OnGalleryItemSelectionChanged));
        gallery.RemoveHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnGalleryGotKeyboardFocus));
    }

    /// <summary>Listens to the changes of the text box of the template.</summary>
    /// <param name="textBox">The text box.</param>
    private void AttachTextBox(TextBox textBox)
    {
        textBox.TextChanged += OnEditableTextBoxTextChanged;
        textBox.SelectionChanged += OnEditableTextBoxSelectionChanged;
    }

    /// <summary>Stops listening to the changes of the text box of a template that was replaced.</summary>
    /// <param name="textBox">The text box.</param>
    private void DetachTextBox(TextBox textBox)
    {
        textBox.TextChanged -= OnEditableTextBoxTextChanged;
        textBox.SelectionChanged -= OnEditableTextBoxSelectionChanged;
    }

    /// <summary>Takes the selection of the gallery when it changes.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private void OnGallerySelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e) => UpdateSelectionProperties();

    /// <summary>Takes the selection of the gallery when one of its items is selected or unselected.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private void OnGalleryItemSelectionChanged(object sender, RoutedEventArgs e) => UpdateSelectionProperties();

    /// <summary>Takes the text of the highlighted item of the gallery, when the keyboard moved the highlight.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private void OnGalleryHighlightChanged(object sender, EventArgs e)
    {
        // The gallery does not take the keyboard focus. The most recent input device is only updated by a click, not by a move of the mouse, so a
        // highlight that the mouse changed after a key was used must not be taken. The gallery tells it apart.
        if (_firstGallery is not { HasHighlightChangedViaMouse: false } || !(NavigateInFirstGallery || IsFocusWithinFirstGalleryItemsHostSite))
        {
            return;
        }

        HighlightedItemUpdated();
    }

    /// <summary>Gives the focus back to the text box or the toggle button when an item of the first gallery takes it.</summary>
    /// <param name="sender">The gallery.</param>
    /// <param name="e">The event data.</param>
    private void OnGalleryGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (Keyboard.FocusedElement is not RibbonGalleryItem)
        {
            return;
        }

        if (IsEditable && EditableTextBoxSite is not null)
        {
            _ = EditableTextBoxSite.Focus();
        }
        else if (!IsEditable && PartToggleButton is not null)
        {
            _ = PartToggleButton.Focus();
        }
        else
        {
            _ = Focus();
        }
    }

    /// <summary>Shows the focus rectangle while the combo box or one of its parts has the focus and the drop down is closed.</summary>
    private void ReevaluateFocusVisual()
    {
        var enable = !IsDropDownOpen && (IsKeyboardFocused || EditableTextBoxSite is { IsKeyboardFocused: true } || PartToggleButton is { IsKeyboardFocused: true });
        if (enable)
        {
            RibbonHelper.EnableFocusVisual(this);
        }
        else
        {
            RibbonHelper.DisableFocusVisual(this);
        }
    }
}
