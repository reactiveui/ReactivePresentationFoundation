// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <summary>Displays selectable tab headers and the selected tab's content.</summary>
public class TabControl : Primitives.Selector
{
    /// <summary>Identifies whether previously selected content remains attached.</summary>
    public static readonly DependencyProperty RetainsContentProperty = DependencyProperty.Register(nameof(RetainsContent), typeof(bool), typeof(TabControl), new(false));

    /// <summary>Identifies the default selected-content template.</summary>
    public static readonly DependencyProperty ContentTemplateProperty = DependencyProperty.Register(nameof(ContentTemplate), typeof(DataTemplate), typeof(TabControl));

    /// <summary>Identifies the default selected-content template selector.</summary>
    public static readonly DependencyProperty ContentTemplateSelectorProperty = DependencyProperty.Register(nameof(ContentTemplateSelector), typeof(DataTemplateSelector), typeof(TabControl));

    /// <summary>Identifies the default selected-content composite format.</summary>
    public static readonly DependencyProperty ContentStringFormatProperty = DependencyProperty.Register(nameof(ContentStringFormat), typeof(string), typeof(TabControl));

    /// <summary>Identifies the edge occupied by the tab strip.</summary>
    public static readonly DependencyProperty TabStripPlacementProperty = DependencyProperty.Register(
        nameof(TabStripPlacement),
        typeof(Dock),
        typeof(TabControl),
        new(Dock.Top),
        static value => value is Dock.Top or Dock.Bottom or Dock.Left or Dock.Right);

    /// <summary>Identifies the content of the selected tab.</summary>
    public static readonly DependencyProperty SelectedContentProperty;

    /// <summary>Identifies the template of the selected tab's content.</summary>
    public static readonly DependencyProperty SelectedContentTemplateProperty;

    /// <summary>Identifies the template selector of the selected tab's content.</summary>
    public static readonly DependencyProperty SelectedContentTemplateSelectorProperty;

    /// <summary>Identifies the format of the selected tab's content.</summary>
    public static readonly DependencyProperty SelectedContentStringFormatProperty;

    /// <summary>Authorizes computed selected-content changes.</summary>
    private static readonly DependencyPropertyKey SelectedContentPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedContent),
        typeof(object),
        typeof(TabControl),
        null);

    /// <summary>Authorizes computed selected-template changes.</summary>
    private static readonly DependencyPropertyKey SelectedContentTemplatePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedContentTemplate),
        typeof(DataTemplate),
        typeof(TabControl),
        null);

    /// <summary>Authorizes computed selected-selector changes.</summary>
    private static readonly DependencyPropertyKey SelectedContentTemplateSelectorPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedContentTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(TabControl),
        null);

    /// <summary>Authorizes computed selected-format changes.</summary>
    private static readonly DependencyPropertyKey SelectedContentStringFormatPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedContentStringFormat),
        typeof(string),
        typeof(TabControl),
        null);

    /// <summary>Stores the realized tab headers.</summary>
    private readonly StackPanel _headers = new() { Orientation = Orientation.Horizontal };

    /// <summary>Stores the single selected-content visual host.</summary>
    private readonly ContentPresenter _content = new();

    /// <summary>Stores optional occurrence-specific content presentation.</summary>
    private readonly RetainedTabPresentation _retained = new();

    /// <summary>Maps generated and explicit containers to their represented items.</summary>
    private readonly Dictionary<TabItem, object?> _tabs = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores container lifecycle state.</summary>
    private ItemContainerCoordinator? _containers;

    /// <summary>Stores whether collection changes require container realization.</summary>
    private bool _itemsDirty = true;

    /// <summary>Stores whether item presentation properties require preparation.</summary>
    private bool _presentationDirty;

    /// <summary>Prevents container state synchronization from requesting another selection.</summary>
    private bool _synchronizingSelection;

    /// <summary>Stores the preceding source snapshot for occurrence-preserving collection reconciliation.</summary>
    private object?[] _previousItems = [];

    /// <summary>Stores the most recently committed selection index before collection mutation.</summary>
    private int _committedIndex = -1;

    /// <summary>Tracks selection changes during routed container callbacks.</summary>
    private long _selectionRevision;

    /// <summary>Initializes static members of the <see cref="TabControl"/> class.</summary>
    static TabControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(TabControl), new FrameworkPropertyMetadata(typeof(TabControl)));
        SelectedContentProperty = SelectedContentPropertyKey.DependencyProperty;
        SelectedContentTemplateProperty = SelectedContentTemplatePropertyKey.DependencyProperty;
        SelectedContentTemplateSelectorProperty = SelectedContentTemplateSelectorPropertyKey.DependencyProperty;
        SelectedContentStringFormatProperty = SelectedContentStringFormatPropertyKey.DependencyProperty;
    }

    /// <summary>Initializes a new instance of the <see cref="TabControl"/> class.</summary>
    public TabControl()
    {
        // ItemsControl's default vertical host is replaced by a strip and a separate content host.
        RemoveChildVisual(VisualChildren[0]);
        AddChildVisual(_headers);
        AddChildVisual(_content);
    }

    /// <summary>Gets or sets the default template used for selected content.</summary>
    public DataTemplate? ContentTemplate { get => (DataTemplate?)GetValue(ContentTemplateProperty); set => SetValue(ContentTemplateProperty, value); }

    /// <summary>Gets or sets the default selector used for selected content.</summary>
    public DataTemplateSelector? ContentTemplateSelector { get => (DataTemplateSelector?)GetValue(ContentTemplateSelectorProperty); set => SetValue(ContentTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the default composite format used for selected content.</summary>
    public string? ContentStringFormat { get => (string?)GetValue(ContentStringFormatProperty); set => SetValue(ContentStringFormatProperty, value); }

    /// <summary>Gets or sets whether visited tabs retain their content visuals.</summary>
    public bool RetainsContent { get => (bool)GetValue(RetainsContentProperty)!; set => SetValue(RetainsContentProperty, value); }

    /// <summary>Gets or sets the edge on which the tab headers appear.</summary>
    public Dock TabStripPlacement { get => (Dock)GetValue(TabStripPlacementProperty)!; set => SetValue(TabStripPlacementProperty, value); }

    /// <summary>Gets the unformatted content represented by the selected tab.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedContent => GetValue(SelectedContentProperty);

    /// <summary>Gets the selected content's explicit template.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplate? SelectedContentTemplate => (DataTemplate?)GetValue(SelectedContentTemplateProperty);

    /// <summary>Gets the selected content's template selector.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? SelectedContentTemplateSelector => (DataTemplateSelector?)GetValue(SelectedContentTemplateSelectorProperty);

    /// <summary>Gets the selected content's composite format.</summary>
    public string? SelectedContentStringFormat => (string?)GetValue(SelectedContentStringFormatProperty);

    /// <inheritdoc/>
    internal override bool SynchronizesContainerSelection => false;

    /// <inheritdoc/>
    internal override bool UsesBaseItemPresentationTree => false;

    /// <inheritdoc/>
    internal override bool RestoresDefaultItemPresentation => false;

    /// <inheritdoc/>
    internal override ItemContainerCoordinator? Containers => _containers;

    /// <inheritdoc/>
    internal override bool PresentsContainersItself => true;

    /// <summary>Gets the host that presents the selected tab's content.</summary>
    internal ContentPresenter SelectedContentPresenter => _content;

    /// <inheritdoc/>
    internal override void RefreshItemContainersForGenerator()
    {
        VerifyAccess();
        RealizeTabs();
        ExistingItemContainerGenerator?.MarkGenerated();
    }

    /// <inheritdoc/>
    internal override int RelativeSourceIndexFromContainer(UIElement container) => _containers?.IndexFromContainer(container) ?? -1;

    /// <inheritdoc/>
    internal override bool IsRelativeSourceHost(DependencyObject host) => ReferenceEquals(host, _headers);

    /// <summary>Refreshes computed selected-content properties and their default visual.</summary>
    internal void RefreshSelectedContent()
    {
        var selected = FindSelectedTab();
        PublishSelectedContent(selected);
        if (Template is not null)
        {
            _retained.Clear();
            _content.Content = null;
            return;
        }

        if (RetainsContent)
        {
            _retained.Refresh(this, SnapshotTabs(), selected);
        }
        else
        {
            PresentSelectedContent(selected);
        }
    }

    /// <summary>Commits a container's requested selection using current-value semantics.</summary>
    /// <param name="tab">The container whose selection changed.</param>
    internal void HandleTabSelection(TabItem tab)
    {
        if (_synchronizingSelection || !_tabs.TryGetValue(tab, out var item))
        {
            return;
        }

        var index = GetTabIndex(tab, item);
        if (tab.IsSelected && index >= 0)
        {
            SetCurrentValue(SelectedIndexProperty, index);
        }
        else if (!tab.IsSelected && SelectedIndex == index)
        {
            SetCurrentValue(SelectedIndexProperty, -1);
        }
    }

    /// <summary>Defers inherited item reconciliation to the occurrence-aware collection callback.</summary>
    internal override void ReconcileSelectionAfterItemsChanged()
    {
    }

    /// <summary>Creates the automation peer for this tab control.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.TabControlAutomationPeer(this);

    /// <summary>Creates a tab container for a data item.</summary>
    /// <returns>The generated tab item.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new TabItem();

    /// <summary>Determines whether an item is already a tab container.</summary>
    /// <param name="item">The source item.</param>
    /// <returns>Whether the item supplies its own tab.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TabItem;

    /// <summary>Applies header presentation and selected content to a generated tab.</summary>
    /// <param name="element">The tab container.</param>
    /// <param name="item">The represented item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is not TabItem tab)
        {
            throw new InvalidOperationException("A tab container must be a TabItem.");
        }

        RegisterTab(tab, item);
        if (!ReferenceEquals(element, item))
        {
            var template = ItemTemplate;
            var path = DisplayMemberPath;
            if (template is null && path.Length > 0)
            {
                template = new() { Factory = value => new TextBlock { Text = ReadMemberPath(value, path)?.ToString() ?? string.Empty } };
            }

            tab.PrepareItemContent(item, null, null);
            tab.PrepareTabHeader(item is UIElement && template is null ? item.ToString() : item, template, ItemTemplateSelector);
        }

        SynchronizeSelection();
    }

    /// <summary>Disconnects container selection and releases generated content.</summary>
    /// <param name="element">The tab container.</param>
    /// <param name="item">The previously represented item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is not TabItem tab || !ReferenceEquals(tab.Owner, this))
        {
            return;
        }

        ExceptionDispatchInfo? failure = null;
        TryUnregisterTab(tab, ref failure);
        if (!ReferenceEquals(element, item))
        {
            TryClearTabPresentation(tab, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Reconciles tab containers and selected content after inherited collection cleanup.</summary>
    /// <param name="e">The collection change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        HandleCollectionChanged(e);
    }

    /// <summary>Commits selected content and container flags before publishing selection.</summary>
    /// <param name="e">The selection change.</param>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        SynchronizeSelection();
        base.OnSelectionChanged(e);
    }

    /// <summary>Measures the header strip and only the selected tab's content.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        RealizeTabs();
        if (Template is not null)
        {
            _ = ApplyTemplate();
            TemplateRoot?.Measure(constraint);
            return TemplateRoot?.DesiredSize ?? default;
        }

        RefreshSelectedContent();
        return MeasureDefaultContent(constraint);
    }

    /// <summary>Places the header strip along the requested edge.</summary>
    /// <param name="arrangeBounds">The assigned size.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            TemplateRoot?.Arrange(new(0, 0, arrangeBounds.Width, arrangeBounds.Height));
            return arrangeBounds;
        }

        var vertical = TabStripPlacement is Dock.Left or Dock.Right;
        var width = vertical ? Math.Min(arrangeBounds.Width, _headers.DesiredSize.Width) : arrangeBounds.Width;
        var height = vertical ? arrangeBounds.Height : Math.Min(arrangeBounds.Height, _headers.DesiredSize.Height);
        ArrangeDefaultContent(arrangeBounds, width, height, vertical);

        return arrangeBounds;
    }

    /// <summary>Updates content, header templates, placement, and explicit control templates.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        UpdateSelectionRevision(e.Property);
        base.OnPropertyChanged(e);
        if (ShouldSynchronizeSelection(e.Property))
        {
            SynchronizeSelection();
            return;
        }

        UpdatePresentationProperty(e.Property);
    }

    /// <summary>Navigates enabled headers with arrows, endpoints, and Control+Tab.</summary>
    /// <param name="e">The keyboard event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled || Items.IsEmpty || !TryGetNavigation(e, out var start, out var direction, out var wrap))
        {
            return;
        }

        var index = FindEnabledIndex(start, direction, wrap);
        if (index < 0)
        {
            e.Handled = true;
            return;
        }

        SetCurrentValue(SelectedIndexProperty, index);
        if (e.Key != Input.Key.Tab || Input.Keyboard.FocusedElement is TabItem)
        {
            _ = FindSelectedTab()?.Focus();
        }

        e.Handled = true;
    }

    /// <summary>Reports whether a property changes selected-content presentation.</summary>
    /// <param name="property">The property to classify.</param>
    /// <returns>Whether presentation needs refreshing.</returns>
    private static bool AffectsContentPresentation(DependencyProperty property) =>
        property == ContentTemplateProperty || property == ContentTemplateSelectorProperty ||
        property == ContentStringFormatProperty || property == ForegroundProperty ||
        property == FontSizeProperty || property == PaddingProperty;

    /// <summary>Maps a selected index across a removed source range.</summary>
    /// <param name="index">The selected index before removal.</param>
    /// <param name="start">The first removed index.</param>
    /// <param name="count">The removed occurrence count.</param>
    /// <returns>The preserved index or minus one for a removed occurrence.</returns>
    private static int MapRemovedIndex(int index, int start, int count)
    {
        if (index < start)
        {
            return index;
        }

        return index < start + count ? -1 : index - count;
    }

    /// <summary>Maps a selected index across a moved source range.</summary>
    /// <param name="index">The selected index before movement.</param>
    /// <param name="oldStart">The previous range start.</param>
    /// <param name="newStart">The new range start.</param>
    /// <param name="count">The moved occurrence count.</param>
    /// <returns>The selected occurrence's new index.</returns>
    private static int MapMovedIndex(int index, int oldStart, int newStart, int count)
    {
        if (index >= oldStart && index < oldStart + count)
        {
            return newStart + index - oldStart;
        }

        var remainingIndex = index >= oldStart + count ? index - count : index;
        return remainingIndex >= newStart ? remainingIndex + count : remainingIndex;
    }

    /// <summary>Finds a reference occurrence without using value equality.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="item">The represented item.</param>
    /// <param name="occurrence">The zero-based reference occurrence.</param>
    /// <returns>The occurrence index, or minus one.</returns>
    private static int FindOccurrenceIndex(object?[] items, object? item, int occurrence)
    {
        for (var index = 0; index < items.Length; index++)
        {
            if (!ReferenceEquals(items[index], item))
            {
                continue;
            }

            if (occurrence == 0)
            {
                return index;
            }

            occurrence--;
        }

        return -1;
    }

    /// <summary>Releases generated content while preserving an earlier notification error.</summary>
    /// <param name="tab">The generated container.</param>
    /// <param name="failure">The first captured callback error.</param>
    private static void TryClearTabContent(TabItem tab, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            tab.ClearItemContent();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Releases generated content and headers after failed selection notifications.</summary>
    /// <param name="tab">The generated container.</param>
    /// <param name="failure">The first captured callback error.</param>
    private static void TryClearTabPresentation(TabItem tab, ref ExceptionDispatchInfo? failure)
    {
        TryClearTabContent(tab, ref failure);
        try
        {
            tab.ClearTabHeader();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Maps a selected occurrence through an inserted or removed source range.</summary>
    /// <param name="change">The range mutation.</param>
    /// <param name="index">The selected index before mutation.</param>
    /// <returns>The preserved selection index, or minus one if removed.</returns>
    private static int MapRangeSelectionIndex(NotifyCollectionChangedEventArgs change, int index)
    {
        if (change.Action == NotifyCollectionChangedAction.Add)
        {
            var count = change.NewItems?.Count ?? 0;
            return index >= change.NewStartingIndex ? index + count : index;
        }

        return MapRemovedIndex(index, change.OldStartingIndex, change.OldItems?.Count ?? 0);
    }

    /// <summary>Determines whether a replacement describes a nonempty source range at a stable position.</summary>
    /// <param name="change">The collection replacement.</param>
    /// <returns>Whether source positions can be mapped directly.</returns>
    private static bool IsPositionalReplacement(NotifyCollectionChangedEventArgs change) =>
        change.OldStartingIndex >= 0 && change.OldItems is { Count: > 0 } &&
        change.NewStartingIndex == change.OldStartingIndex;

    /// <summary>Measures the default header strip and active content host.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The combined desired size.</returns>
    private Size MeasureDefaultContent(Size availableSize)
    {
        var vertical = TabStripPlacement is Dock.Left or Dock.Right;
        _headers.Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;
        _headers.Measure(availableSize);
        var strip = _headers.DesiredSize;
        var contentHost = RetainsContent ? (UIElement)_retained.Host : _content;
        contentHost.Measure(new(
            Math.Max(0, availableSize.Width - (vertical ? strip.Width : 0)),
            Math.Max(0, availableSize.Height - (vertical ? 0 : strip.Height))));
        var content = contentHost.DesiredSize;
        return vertical
            ? new(strip.Width + content.Width, Math.Max(strip.Height, content.Height))
            : new(Math.Max(strip.Width, content.Width), strip.Height + content.Height);
    }

    /// <summary>Tracks selection-property changes before inherited callbacks run.</summary>
    /// <param name="property">The changed property.</param>
    private void UpdateSelectionRevision(DependencyProperty property)
    {
        if (property != SelectedIndexProperty)
        {
            return;
        }

        _selectionRevision++;
    }

    /// <summary>Checks whether a selection property change requires container synchronization.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether selection synchronization can run immediately.</returns>
    private bool ShouldSynchronizeSelection(DependencyProperty property) => property == SelectedIndexProperty && !IsSelectionUpdating;

    /// <summary>Publishes the selected tab's content and presentation choices.</summary>
    /// <param name="selected">The selected container, if realized.</param>
    private void PublishSelectedContent(TabItem? selected)
    {
        if (SelectedIndex < 0 || SelectedIndex >= Items.Count)
        {
            SetValue(SelectedContentPropertyKey, null);
            SetValue(SelectedContentTemplatePropertyKey, null);
            SetValue(SelectedContentTemplateSelectorPropertyKey, null);
            SetValue(SelectedContentStringFormatPropertyKey, null);
            return;
        }

        var content = selected is not null ? selected.Content : SelectedItem;
        SetValue(SelectedContentPropertyKey, content);
        PublishSelectedTemplates(selected);
        SetValue(SelectedContentStringFormatPropertyKey, selected?.ContentStringFormat ?? ContentStringFormat);
    }

    /// <summary>Publishes a selected tab's template pair, falling back to the owner pair.</summary>
    /// <param name="selected">The selected container.</param>
    private void PublishSelectedTemplates(TabItem? selected)
    {
        var ownsTemplate = selected?.ContentTemplate is not null || selected?.ContentTemplateSelector is not null;
        var template = ownsTemplate ? selected?.ContentTemplate : ContentTemplate;
        var selector = ownsTemplate ? selected?.ContentTemplateSelector : ContentTemplateSelector;
        SetValue(SelectedContentTemplatePropertyKey, template);
        SetValue(SelectedContentTemplateSelectorPropertyKey, selector);
    }

    /// <summary>Updates the single visual presenter using selected content and context.</summary>
    /// <param name="selected">The selected tab.</param>
    private void PresentSelectedContent(TabItem? selected)
    {
        var content = SelectedContent;
        var container = (DependencyObject?)selected ?? this;
        var resolvedTemplate = SelectedContentTemplate ?? SelectedContentTemplateSelector?.SelectTemplate(content, container);
        var context = SelectedIndex >= 0 ? content : DataContext;
        _content.DataContext = selected is not null ? selected.DataContext : context;
        _content.ContentTemplate = resolvedTemplate;
        _content.Content = FormatSelectedContent(content, resolvedTemplate);
        _content.FontSize = selected?.FontSize ?? FontSize;
        _content.Foreground = selected?.Foreground ?? Foreground;
        _content.Padding = Padding;
    }

    /// <summary>Applies a textual composite format when no visual template is selected.</summary>
    /// <param name="content">The unformatted content.</param>
    /// <param name="template">The resolved presentation template.</param>
    /// <returns>The data passed to the presenter.</returns>
    private object? FormatSelectedContent(object? content, DataTemplate? template)
    {
        return template is not null || content is UIElement || content is null || SelectedContentStringFormat is null
            ? content
            : string.Format(Globalization.CultureInfo.CurrentCulture, SelectedContentStringFormat, content);
    }

    /// <summary>Arranges complementary strip and content rectangles.</summary>
    /// <param name="finalSize">The assigned size.</param>
    /// <param name="width">The strip width.</param>
    /// <param name="height">The strip height.</param>
    /// <param name="vertical">Whether the strip occupies a vertical edge.</param>
    private void ArrangeDefaultContent(Size finalSize, double width, double height, bool vertical)
    {
        var contentWidth = Math.Max(0, finalSize.Width - (vertical ? width : 0));
        var contentHeight = Math.Max(0, finalSize.Height - (vertical ? 0 : height));
        _headers.Arrange(new(
            TabStripPlacement == Dock.Right ? contentWidth : 0,
            TabStripPlacement == Dock.Bottom ? contentHeight : 0,
            width,
            height));
        var contentHost = RetainsContent ? (UIElement)_retained.Host : _content;
        contentHost.Arrange(new(
            TabStripPlacement == Dock.Left ? width : 0,
            TabStripPlacement == Dock.Top ? height : 0,
            contentWidth,
            contentHeight));
    }

    /// <summary>Updates presentation inputs without entering a selection transaction.</summary>
    /// <param name="property">The changed dependency property.</param>
    private void UpdatePresentationProperty(DependencyProperty property)
    {
        if (property == ItemTemplateProperty || property == ItemTemplateSelectorProperty || property == DisplayMemberPathProperty)
        {
            _itemsDirty = true;
            _presentationDirty = true;
        }
        else if (property == TabStripPlacementProperty)
        {
            foreach (var tab in SnapshotTabs())
            {
                tab.UpdatePlacement();
            }
        }
        else if (property == TemplateProperty || property == RetainsContentProperty)
        {
            UpdateDefaultVisuals();
        }
        else if (AffectsContentPresentation(property))
        {
            RefreshSelectedContent();
        }
    }

    /// <summary>Switches between default visual hosts and an explicit control template.</summary>
    private void UpdateDefaultVisuals()
    {
        _content.Content = null;
        _retained.Clear();
        RemoveChildVisual(_headers);
        RemoveChildVisual(_content);
        RemoveChildVisual(_retained.Host);
        if (Template is null)
        {
            AddChildVisual(_headers);
            AddChildVisual(RetainsContent ? (UIElement)_retained.Host : _content);
        }

        RefreshSelectedContent();
    }

    /// <summary>Resolves a supported navigation key to an index search.</summary>
    /// <param name="e">The input event.</param>
    /// <param name="start">The first candidate index.</param>
    /// <param name="direction">The search direction.</param>
    /// <param name="wrap">Whether the search wraps at collection boundaries.</param>
    /// <returns>Whether the key represents tab navigation.</returns>
    private bool TryGetNavigation(KeyEventArgs e, out int start, out int direction, out bool wrap)
    {
        wrap = e.Key is not (Input.Key.Home or Input.Key.End);
        direction = GetNavigationDirection(e);
        start = 0;
        if (direction == 0)
        {
            return false;
        }

        var endpoint = direction > 0 ? 0 : Items.Count - 1;
        start = !wrap || SelectedIndex < 0 ? endpoint : SelectedIndex + direction;

        return true;
    }

    /// <summary>Maps supported keys to forward or backward tab navigation.</summary>
    /// <param name="e">The input event.</param>
    /// <returns>The movement direction, or zero for other keys.</returns>
    private int GetNavigationDirection(KeyEventArgs e)
    {
        if (e.Key == Input.Key.Tab && (e.Modifiers & Input.ModifierKeys.Control) != 0)
        {
            return (e.Modifiers & Input.ModifierKeys.Shift) != 0 ? -1 : 1;
        }

        if (!CanNavigateHeaders(e.Source))
        {
            return 0;
        }

        if (e.Key is Input.Key.Home or Input.Key.End)
        {
            return e.Key == Input.Key.Home ? 1 : -1;
        }

        return GetArrowDirection(e.Key);
    }

    /// <summary>Checks that ordinary navigation originates from this control's headers.</summary>
    /// <param name="source">The routed event source.</param>
    /// <returns>Whether arrow and endpoint keys may navigate the tab strip.</returns>
    private bool CanNavigateHeaders(object? source)
    {
        if (source is null || ReferenceEquals(source, this))
        {
            return true;
        }

        return source is TabItem header && ReferenceEquals(header.Owner, this);
    }

    /// <summary>Maps arrow keys to movement along the tab strip.</summary>
    /// <param name="key">The input key.</param>
    /// <returns>The movement direction, or zero for other keys.</returns>
    private int GetArrowDirection(Key key)
    {
        var vertical = TabStripPlacement is Dock.Left or Dock.Right;
        var previousKey = vertical ? Input.Key.Up : Input.Key.Left;
        var nextKey = vertical ? Input.Key.Down : Input.Key.Right;
        if (key == previousKey)
        {
            return -1;
        }

        return key == nextKey ? 1 : 0;
    }

    /// <summary>Realizes stable containers and retries failed preparation on subsequent layout.</summary>
    private void RealizeTabs()
    {
        if (!_itemsDirty)
        {
            return;
        }

        _itemsDirty = false;
        var refresh = _presentationDirty;
        _presentationDirty = false;
        try
        {
            GetContainers().Update(SnapshotItems(), refresh);
        }
        catch
        {
            _itemsDirty = true;
            _presentationDirty = true;
            throw;
        }

        NotifyRelativeSourceContextChanged();
        SynchronizeSelection();
    }

    /// <summary>Tracks explicit tabs before layout and preserves selection across collection changes.</summary>
    /// <param name="e">The collection change.</param>
    private void HandleCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        _itemsDirty = true;
        var snapshot = SnapshotItems();
        var index = MapSelectionIndex(e, snapshot);
        _previousItems = snapshot;
        var failure = RemoveMissingTabs(snapshot, e);
        try
        {
            if (ReferenceEquals(snapshot, _previousItems))
            {
                ReconcileCollectionSelection(e, snapshot, index);
            }
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Commits selection even after a removed container's notification failed.</summary>
    /// <param name="e">The collection change.</param>
    /// <param name="snapshot">The new item snapshot.</param>
    /// <param name="index">The preserved selection index.</param>
    private void ReconcileCollectionSelection(NotifyCollectionChangedEventArgs e, object?[] snapshot, int index)
    {
        var requested = RegisterExplicitTabs(snapshot);
        if (requested is not null)
        {
            index = Items.IndexOf(requested);
        }
        else if (index < 0 && !Items.IsEmpty)
        {
            var start = e.Action == NotifyCollectionChangedAction.Remove ? Math.Max(0, e.OldStartingIndex - 1) : 0;
            index = FindEnabledIndex(start, 1, true);
        }

        CommitSelectionAtIndex(index);
        SynchronizeSelection();
    }

    /// <summary>Maps the selected occurrence through a source collection mutation.</summary>
    /// <param name="change">The collection mutation.</param>
    /// <param name="items">The current source snapshot.</param>
    /// <returns>The preserved index, or minus one if the selected occurrence was removed.</returns>
    private int MapSelectionIndex(NotifyCollectionChangedEventArgs change, object?[] items)
    {
        var index = _committedIndex;
        return index < 0 || index >= _previousItems.Length
            ? -1
            : MapCollectionDelta(change, items, index);
    }

    /// <summary>Translates a validated selection through a collection delta.</summary>
    /// <param name="change">The collection change.</param>
    /// <param name="items">The new item snapshot.</param>
    /// <param name="index">The selected index before mutation.</param>
    /// <returns>The preserved occurrence index.</returns>
    private int MapCollectionDelta(NotifyCollectionChangedEventArgs change, object?[] items, int index)
    {
        return change.Action switch
        {
            NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Remove => MapRangeSelectionIndex(change, index),
            NotifyCollectionChangedAction.Move => MapMovedIndex(index, change.OldStartingIndex, change.NewStartingIndex, change.OldItems?.Count ?? 0),
            NotifyCollectionChangedAction.Replace => MapReplacedSelectionIndex(change, items, index),
            _ => MapOccurrenceIndex(index, items),
        };
    }

    /// <summary>Preserves unaffected occurrences and validates selected content inside a replaced range.</summary>
    /// <param name="change">The positional replacement.</param>
    /// <param name="items">The current item snapshot.</param>
    /// <param name="index">The selected index before replacement.</param>
    /// <returns>The retained selected occurrence, or minus one if replaced.</returns>
    private int MapReplacedSelectionIndex(NotifyCollectionChangedEventArgs change, object?[] items, int index)
    {
        if (!IsPositionalReplacement(change))
        {
            return MapOccurrenceIndex(index, items);
        }

        var start = change.OldStartingIndex;
        var oldCount = change.OldItems?.Count ?? 0;
        var newCount = change.NewItems?.Count ?? 0;
        if (index < start)
        {
            return index;
        }

        if (index >= start + oldCount)
        {
            return index + newCount - oldCount;
        }

        return index < start + newCount && ReferenceEquals(_previousItems[index], items[index]) ? index : -1;
    }

    /// <summary>Preserves reference identity and ordinal when a reset lacks a simple delta.</summary>
    /// <param name="index">The selected index in the preceding snapshot.</param>
    /// <param name="items">The new source snapshot.</param>
    /// <returns>The corresponding reference occurrence, or minus one.</returns>
    private int MapOccurrenceIndex(int index, object?[] items)
    {
        var item = _previousItems[index];
        var occurrence = 0;
        for (var previous = 0; previous < index; previous++)
        {
            if (ReferenceEquals(_previousItems[previous], item))
            {
                occurrence++;
            }
        }

        return FindOccurrenceIndex(items, item, occurrence);
    }

    /// <summary>Disconnects containers whose source items have been removed.</summary>
    /// <param name="snapshot">The current source items.</param>
    /// <param name="change">The collection change describing source positions.</param>
    /// <returns>The first cleanup callback error, if any.</returns>
    private ExceptionDispatchInfo? RemoveMissingTabs(object?[] snapshot, NotifyCollectionChangedEventArgs change)
    {
        ExceptionDispatchInfo? failure = null;
        try
        {
            _containers?.RemoveMissing(snapshot, change, ExistingItemContainerGenerator);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        var presentItems = new HashSet<object?>(_previousItems, ReferenceEqualityComparer.Instance);
        foreach (var tab in SnapshotTabs())
        {
            if (_tabs.TryGetValue(tab, out var item) && !presentItems.Contains(item))
            {
                TryUnregisterTab(tab, ref failure);
            }
        }

        return failure;
    }

    /// <summary>Releases every removed explicit tab while preserving the first callback error.</summary>
    /// <param name="tab">The tab to release.</param>
    /// <param name="failure">The first captured callback error.</param>
    private void TryUnregisterTab(TabItem tab, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            UnregisterTab(tab);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Registers explicit tabs and detects newly supplied preselection.</summary>
    /// <param name="snapshot">The current source items.</param>
    /// <returns>The newly preselected tab, if present.</returns>
    private TabItem? RegisterExplicitTabs(object?[] snapshot)
    {
        TabItem? requested = null;
        foreach (var item in snapshot)
        {
            if (item is not TabItem tab)
            {
                continue;
            }

            if (!_tabs.ContainsKey(tab) && tab.IsSelected)
            {
                requested = tab;
            }

            RegisterTab(tab, tab);
        }

        return requested;
    }

    /// <summary>Copies connected tabs before invoking reentrant container callbacks.</summary>
    /// <returns>The container snapshot.</returns>
    private TabItem[] SnapshotTabs()
    {
        var snapshot = new TabItem[_tabs.Count];
        _tabs.Keys.CopyTo(snapshot, 0);
        return snapshot;
    }

    /// <summary>Registers a tab without replacing values owned by the user.</summary>
    /// <param name="tab">The container.</param>
    /// <param name="item">The represented item.</param>
    private void RegisterTab(TabItem tab, object? item)
    {
        if (tab.Owner is not null && !ReferenceEquals(tab.Owner, this))
        {
            throw new InvalidOperationException("A TabItem already belongs to another TabControl.");
        }

        if (tab.VisualParent is not null && !ReferenceEquals(tab.VisualParent, _headers))
        {
            throw new InvalidOperationException("A TabItem already has a visual parent.");
        }

        _tabs[tab] = item;
        tab.SetOwner(this);
    }

    /// <summary>Detaches the tab from its owner and clears current selection state.</summary>
    /// <param name="tab">The released container.</param>
    private void UnregisterTab(TabItem tab)
    {
        if (!ReferenceEquals(tab.Owner, this))
        {
            return;
        }

        _ = _tabs.Remove(tab);
        _retained.Release(tab);
        tab.SetOwner(null);
        tab.SetCurrentValue(TabItem.IsSelectedProperty, false);
    }

    /// <summary>Updates selected-content metadata and every connected container's selection flag.</summary>
    private void SynchronizeSelection()
    {
        if (_synchronizingSelection)
        {
            return;
        }

        _synchronizingSelection = true;
        try
        {
            long revision;
            do
            {
                revision = _selectionRevision;
                RefreshSelectedContent();
                var selected = FindSelectedTab();
                foreach (var tab in SnapshotTabs())
                {
                    var isSelected = ReferenceEquals(tab, selected);
                    if (tab.IsSelected != isSelected)
                    {
                        tab.SetCurrentValue(TabItem.IsSelectedProperty, isSelected);
                    }

                    if (revision != _selectionRevision)
                    {
                        break;
                    }
                }
            }
            while (revision != _selectionRevision);
            _committedIndex = SelectedIndex;
        }
        finally
        {
            _synchronizingSelection = false;
        }
    }

    /// <summary>Finds a container's current source index while preserving repeated-item occurrences.</summary>
    /// <param name="tab">The tab container.</param>
    /// <param name="item">The represented item.</param>
    /// <returns>The source index, or minus one.</returns>
    private int GetTabIndex(TabItem tab, object? item)
    {
        var index = _containers?.IndexFromContainer(tab) ?? -1;
        if (index >= 0 && index < Items.Count && ReferenceEquals(Items[index], item))
        {
            return index;
        }

        return ReferenceEquals(tab, item) ? Items.IndexOf(tab) : -1;
    }

    /// <summary>Finds the realized or explicit selected container.</summary>
    /// <returns>The selected tab, if a container is available.</returns>
    private TabItem? FindSelectedTab()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Items.Count)
        {
            return null;
        }

        if (SelectedItem is TabItem explicitTab)
        {
            return explicitTab;
        }

        // Source positions are updated before the visual host is reordered by layout.
        return _containers?.ContainerFromIndex(SelectedIndex) is TabItem realized &&
            _tabs.TryGetValue(realized, out var represented) && ReferenceEquals(represented, SelectedItem)
            ? realized
            : null;
    }

    /// <summary>Finds an enabled, visible tab in the specified direction.</summary>
    /// <param name="start">The first index to inspect.</param>
    /// <param name="direction">The direction of movement.</param>
    /// <param name="wrap">Whether movement wraps across the collection boundary.</param>
    /// <returns>The eligible index, or minus one.</returns>
    private int FindEnabledIndex(int start, int direction, bool wrap)
    {
        for (var visited = 0; visited < Items.Count; visited++, start += direction)
        {
            if (start < 0 || start >= Items.Count)
            {
                if (!wrap)
                {
                    return -1;
                }

                start = (start + Items.Count) % Items.Count;
            }

            if (IsEligibleTab(start))
            {
                return start;
            }
        }

        return -1;
    }

    /// <summary>Determines whether an explicit or realized tab can receive navigation.</summary>
    /// <param name="index">The source index.</param>
    /// <returns>Whether the tab is enabled and visible.</returns>
    private bool IsEligibleTab(int index)
    {
        var tab = Items[index] as TabItem ?? _containers?.ContainerFromIndex(index) as TabItem;
        return tab is null || (tab.IsEnabled && tab.Visibility == Visibility.Visible);
    }

    /// <summary>Connects actual header generation only after construction has completed.</summary>
    /// <returns>The retained header coordinator.</returns>
    private ItemContainerCoordinator GetContainers() => _containers ??=
        new(this, _headers, GetContainerForItemOverride, IsItemItsOwnContainerOverride, PrepareContainerForItemOverride, ClearContainerForItemOverride);

    /// <summary>Copies source items before invoking overridable lifecycle callbacks.</summary>
    /// <returns>The source snapshot.</returns>
    private object?[] SnapshotItems()
    {
        var snapshot = new object?[Items.Count];
        Items.CopyTo(snapshot, 0);
        return snapshot;
    }
}
