// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <summary>Displays items in a vertical stack using optional data templates.</summary>
[Markup.ContentProperty(nameof(Items))]
public partial class ItemsControl : Control, Markup.IAddChild
{
    /// <summary>Identifies whether the control has items.</summary>
    public static readonly DependencyProperty HasItemsProperty;

    /// <summary>Identifies the source collection.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>Identifies the item template.</summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(ItemsControl));

    /// <summary>Identifies the item template selector.</summary>
    public static readonly DependencyProperty ItemTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ItemTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(ItemsControl));

    /// <summary>Identifies the public member path displayed for each item.</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(ItemsControl), new(string.Empty));

    /// <summary>Identifies whether typed text searches the item collection.</summary>
    public static readonly DependencyProperty IsTextSearchEnabledProperty = DependencyProperty.Register(nameof(IsTextSearchEnabled), typeof(bool), typeof(ItemsControl), new(false));

    /// <summary>Identifies whether item text searches distinguish case.</summary>
    public static readonly DependencyProperty IsTextSearchCaseSensitiveProperty = DependencyProperty.Register(nameof(IsTextSearchCaseSensitive), typeof(bool), typeof(ItemsControl), new(false));

    /// <summary>Authorizes the computed item-presence state.</summary>
    private static readonly DependencyPropertyKey HasItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasItems),
        typeof(bool),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(false));

    /// <summary>Stores the item visual host.</summary>
    private readonly StackPanel _itemsHost = new();

    /// <summary>Stores the collection notification handler.</summary>
    private readonly NotifyCollectionChangedEventHandler _collectionChanged;

    /// <summary>Stores whether item visuals need rebuilding.</summary>
    private bool _itemsDirty = true;

    /// <summary>Stores the lazily created container lifecycle coordinator.</summary>
    private ItemContainerCoordinator? _containers;

    /// <summary>Stores whether retained containers require preparation.</summary>
    private bool _presentationDirty;

    /// <summary>Initializes a new instance of the <see cref="ItemsControl"/> class.</summary>
    public ItemsControl()
    {
        Items = ItemCollection.Create(this);
        _collectionChanged = HandleCollectionChanged;
        ((INotifyCollectionChanged)Items).CollectionChanged += _collectionChanged;
        GroupStyle.CollectionChanged += GroupStylesChanged;
        AddChildVisual(_itemsHost);
    }

#nullable disable annotations

    /// <summary>Gets the displayed item collection, including items from the assigned source.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Bindable(true)]
    [CustomCategory("Content")]
    public ItemCollection Items { get; }

    /// <summary>Gets whether the current item collection contains any items.</summary>
    [Bindable(false)]
    [Browsable(false)]
    public bool HasItems => (bool)GetValue(HasItemsProperty)!;

    /// <summary>Gets or sets the collection to display.</summary>
    [Bindable(true)]
    [CustomCategory("Content")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable ItemsSource
    {
        get => Items.ItemsSource;
        set
        {
            if (value is null)
            {
                ClearValue(ItemsSourceProperty);
            }
            else
            {
                SetValue(ItemsSourceProperty, value);
            }
        }
    }

#nullable restore annotations

    /// <summary>Gets or sets the template used for each item.</summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }

    /// <summary>Gets or sets the selector used when no explicit item template is supplied.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? ItemTemplateSelector { get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty); set => SetValue(ItemTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the public member path used to display each item.</summary>
    public string DisplayMemberPath { get => (string?)GetValue(DisplayMemberPathProperty) ?? string.Empty; set => SetValue(DisplayMemberPathProperty, value); }

    /// <summary>Gets or sets whether typed text searches the item collection.</summary>
    public bool IsTextSearchEnabled { get => (bool)GetValue(IsTextSearchEnabledProperty)!; set => SetValue(IsTextSearchEnabledProperty, value); }

    /// <summary>Gets or sets whether item searches distinguish case.</summary>
    public bool IsTextSearchCaseSensitive { get => (bool)GetValue(IsTextSearchCaseSensitiveProperty)!; set => SetValue(IsTextSearchCaseSensitiveProperty, value); }

    /// <summary>Gets the retained default item host for composed controls in this assembly.</summary>
    internal StackPanel ItemPresentation => _itemsHost;

    /// <summary>Gets whether this control's ordinary template transition owns the default item host.</summary>
    internal virtual bool UsesBaseItemPresentationTree => true;

    /// <summary>Gets whether a retiring items presenter returns the generated host to this control.</summary>
    internal virtual bool RestoresDefaultItemPresentation => true;

#nullable disable annotations

    /// <summary>Gets direct local items independently of generated visual containers.</summary>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return HasItems ? Items.LogicalItems : Panel.EmptyLogicalChildren;
        }
    }

#nullable restore annotations

    /// <summary>Reports whether the item collection has content to serialize.</summary>
    /// <returns>Whether the control currently has items.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeItems() => HasItems;

    /// <summary>Moves this control's generated host into an active template presenter.</summary>
    /// <param name="presenter">The active items presenter.</param>
    internal void TransferItemPresentation(ItemsPresenter presenter)
    {
        // The presenter exposes the panel of ItemsPanel to its scroll owner, so the panel is chosen before it takes the host.
        UpdateItemsHost();
        if (ReferenceEquals(ItemsHostPanel.ParentVisual, presenter))
        {
            return;
        }

        OnItemPresentationTransferring();
        var parent = ItemsHostPanel.ParentVisual;
        if (ReferenceEquals(parent, this))
        {
            RemoveChildVisual(ItemsHostPanel);
        }

        if (parent is ItemsPresenter previous)
        {
            previous.DetachItemHost(ItemsHostPanel);
        }

        presenter.AttachItemHost(ItemsHostPanel);
    }

    /// <summary>Reclaims the generated host when an items presenter retires.</summary>
    /// <param name="presenter">The retiring presenter.</param>
    internal void ReleaseItemPresentation(ItemsPresenter presenter)
    {
        ExceptionDispatchInfo? failure = null;
        if (ReferenceEquals(ItemsHostPanel.ParentVisual, presenter))
        {
            try
            {
                presenter.DetachItemHost(ItemsHostPanel);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        }

        if (RestoresDefaultItemPresentation)
        {
            try
            {
                RestoreDefaultItemPresentation();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        try
        {
            OnItemPresentationReleased();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Lets a control that keeps its items host outside its own visual tree let go of it before a presenter of its template takes it.</summary>
    internal virtual void OnItemPresentationTransferring()
    {
    }

    /// <summary>Lets a control that keeps its items host outside its own visual tree take it back after a presenter of its template released it.</summary>
    internal virtual void OnItemPresentationReleased()
    {
    }

    /// <inheritdoc/>
    internal override bool PrepareSpecializedTemplateChild(FrameworkElement element)
    {
        if (element is Panel { IsItemsHost: true } hostPanel && ReferenceEquals(GetItemsOwner(hostPanel), this))
        {
            SetTemplateItemsHost(hostPanel);
            return true;
        }

        if (element is not ItemsPresenter presenter)
        {
            return false;
        }

        presenter.SetTemplateOwner(this);
        return true;
    }

    /// <inheritdoc/>
    internal override void ReleaseSpecializedTemplateChild(FrameworkElement element)
    {
        if (element is Panel && ReferenceEquals(element, _templateItemsHost))
        {
            SetTemplateItemsHost(null);
            return;
        }

        (element as ItemsPresenter)?.ClearTemplateOwner(this);
    }

    /// <summary>Applies the native presence-key write after a direct item operation completes.</summary>
    /// <param name="hasItems">Whether insertion sets presence or removal clears its local value.</param>
    internal void SetHasItemsAfterMutation(bool hasItems)
    {
        if (hasItems)
        {
            SetValue(HasItemsPropertyKey, true);
            return;
        }

        ClearValue(HasItemsPropertyKey);
    }

    /// <summary>Finds the preceding data occurrence for a committed container.</summary>
    /// <param name="container">The container representing the current occurrence.</param>
    /// <param name="item">The preceding item when present, including null.</param>
    /// <returns>Whether a preceding source occurrence exists.</returns>
    internal bool TryGetPreviousItem(UIElement container, out object? item)
    {
        var index = RelativeSourceIndexFromContainer(container);
        item = index > 0 && index <= Items.Count ? Items[index - 1] : null;
        return index > 0 && index <= Items.Count;
    }

    /// <summary>Finds the committed occurrence index for this control's presentation.</summary>
    /// <param name="container">The realized container.</param>
    /// <returns>The source occurrence index, or minus one.</returns>
    internal virtual int RelativeSourceIndexFromContainer(UIElement container) => _containers?.IndexFromContainer(container) ?? -1;

    /// <summary>Identifies this control's actual container host.</summary>
    /// <param name="host">The candidate parent of an item container.</param>
    /// <returns>Whether the host contains this control's item containers.</returns>
    internal virtual bool IsRelativeSourceHost(DependencyObject host) => ReferenceEquals(host, ItemsHostPanel);

    /// <summary>Marks realized containers as needing preparation again.</summary>
    internal void InvalidateItemContainers()
    {
        _presentationDirty = true;
        InvalidateItems();
    }

    /// <summary>Realizes retained containers independently of whether an owning header uses an explicit template.</summary>
    internal void RefreshItemContainers()
    {
        VerifyAccess();
        if (!_itemsDirty || PresentsContainersItself)
        {
            return;
        }

        UpdateItemsHost();
        _itemsDirty = false;
        _containers ??= new(this, ItemsHostPanel, GetContainerForItemOverride, IsItemItsOwnContainerOverride, PrepareContainerForItemOverride, ClearContainerForItemOverride);
        try
        {
            var revision = _itemPresentationRevision;
            _groupPresentation?.Flatten(_containers);
            var refresh = _presentationDirty;
            _presentationDirty = false;
            _containers.Update(SnapshotItems(), refresh);
            if (Items.CollectionView?.Groups is not null)
            {
                _groupPresentation ??= new(this);
            }

            _groupPresentation?.Update(_containers, revision);
        }
        catch
        {
            _itemsDirty = true;
            _presentationDirty = true;
            throw;
        }

        _generator?.MarkGenerated();
        NotifyRelativeSourceContextChanged();
    }

    /// <summary>Measures the generated item containers.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The required size.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            _ = ApplyTemplate();
            TemplateRoot?.Measure(availableSize);
            return TemplateRoot?.DesiredSize ?? default;
        }

        return MeasureItemPresentation(availableSize);
    }

    /// <summary>Arranges the generated item containers.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The size allocated to the control.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            TemplateRoot?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
            return finalSize;
        }

        ItemsHostPanel.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <summary>Measures the retained generated-item host without switching to a template installed during re-entry.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The generated host's required size.</returns>
    internal Size MeasureItemPresentation(Size availableSize)
    {
        RefreshItemContainers();
        ItemsHostPanel.Measure(availableSize);
        return ItemsHostPanel.DesiredSize;
    }

#nullable disable annotations

    /// <summary>Adds an object child to the item collection.</summary>
    /// <param name="value">The object to add.</param>
    protected virtual void AddChild(object value) => Items.Add(value);

    /// <summary>Adds a text child to the item collection.</summary>
    /// <param name="text">The text to add.</param>
    protected virtual void AddText(string text) => Items.Add(text);

    /// <inheritdoc/>
    void Markup.IAddChild.AddChild(object value) => AddChild(value);

    /// <inheritdoc/>
    void Markup.IAddChild.AddText(string text) => AddText(text);

#nullable restore annotations

    /// <summary>Updates subscriptions when the item source changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        RaiseParityChanged(e);
        if (e.Property == GroupStyleSelectorProperty)
        {
            InvalidateGroupPresentation();
        }

        if (e.Property == TemplateProperty && UsesBaseItemPresentationTree)
        {
            UpdateItemPresentationTree();
        }

        if (e.Property != ItemsSourceProperty && !IsItemPresentationProperty(e.Property))
        {
            return;
        }

        InvalidateItems();
        if (!IsItemPresentationProperty(e.Property))
        {
            return;
        }

        _presentationDirty = true;
        ValidateItemPresentationSources();
    }

    /// <summary>Creates a container for a data item.</summary>
    /// <returns>The generated container.</returns>
    protected virtual DependencyObject GetContainerForItemOverride() => new ContentPresenter();

    /// <summary>Determines whether an item supplies its own visual container.</summary>
    /// <param name="item">The item to classify.</param>
    /// <returns>Whether the item is a visual container.</returns>
    protected virtual bool IsItemItsOwnContainerOverride(object item) => item is UIElement;

    /// <summary>Applies item presentation to a generated content container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    protected virtual void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        ApplyContainerPresentation(element, item);
        if (ReferenceEquals(element, item))
        {
            return;
        }

        // Each kind of container takes the item as its own kind of content, as in WPF.
        if (element is HeaderedContentControl headeredContent)
        {
            headeredContent.PrepareHeaderedContentControl(item, ItemTemplate, ItemTemplateSelector, ItemStringFormat);
        }
        else if (element is ContentControl content)
        {
            content.PrepareItemContent(item, ContainerItemTemplate(), ItemTemplateSelector);
        }
        else if (element is ContentPresenter presenter)
        {
            presenter.PrepareItemContent(item, ContainerItemTemplate(), ItemTemplateSelector);
        }
        else if (element is HeaderedItemsControl headeredItems)
        {
            headeredItems.PrepareHeaderedItemsControl(item, this);
        }
        else if (element is ItemsControl nested && !ReferenceEquals(nested, this))
        {
            nested.PrepareItemsControl(item, this);
        }
    }

    /// <summary>Releases content owned by a generated item container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The previously represented item.</param>
    protected virtual void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (ReferenceEquals(element, item))
        {
            return;
        }

        if (element is HeaderedContentControl headeredContent)
        {
            headeredContent.ClearHeaderedContentControl(item);
        }
        else if (element is ContentControl content)
        {
            content.ClearItemContent();
        }
        else if (element is ContentPresenter presenter)
        {
            presenter.ClearItemContent();
        }
        else if (element is HeaderedItemsControl headeredItems)
        {
            headeredItems.ClearHeaderedItemsControl(item);
        }
    }

    /// <summary>Responds to an item collection change before layout.</summary>
    /// <param name="e">The collection change.</param>
    protected virtual void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
    }

#nullable disable annotations

    /// <summary>Receives a source transition after the item view accepted the new source.</summary>
    /// <param name="oldValue">The previous source.</param>
    /// <param name="newValue">The accepted source.</param>
    protected virtual void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
    }

#nullable restore annotations

    /// <summary>Applies native item-view source semantics before ordinary property-change publication.</summary>
    /// <param name="target">The owning items control.</param>
    /// <param name="args">The accepted source transition.</param>
    private static void OnItemsSourceChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        var owner = (ItemsControl)target;
        if (args.NewValue is not null || Data.BindingOperations.IsDataBound(owner, ItemsSourceProperty))
        {
            owner.Items.SetItemsSource((IEnumerable?)args.NewValue);
        }
        else
        {
            owner.Items.ClearItemsSource();
        }

        owner.OnItemsSourceChanged((IEnumerable)args.OldValue!, (IEnumerable)args.NewValue!);
    }

    /// <summary>Reports whether a property controls generated item presentation.</summary>
    /// <param name="property">The changed dependency property.</param>
    /// <returns>Whether generated containers need preparation.</returns>
    private static bool IsItemPresentationProperty(DependencyProperty property) =>
        property == ItemTemplateProperty || property == ItemTemplateSelectorProperty || property == DisplayMemberPathProperty;

    /// <summary>Gets the template a content container shows its item with: the item template, or the template that shows the display member path.</summary>
    /// <returns>The template, or null when the container chooses one itself.</returns>
    private DataTemplate? ContainerItemTemplate()
    {
        var path = DisplayMemberPath;
        var template = ItemTemplate;
        if (template is null && path.Length > 0)
        {
            template = new() { Factory = value => new TextBlock { Text = Primitives.Selector.ReadMemberPath(value, path)?.ToString() ?? string.Empty } };
        }

        return template;
    }

    /// <summary>Exchanges the default item host with the active control-template tree.</summary>
    private void UpdateItemPresentationTree()
    {
        if (Template is not null)
        {
            RemoveChildVisual(ItemsHostPanel);
            return;
        }

        RestoreDefaultItemPresentation();
    }

    /// <summary>Restores the generated host only when no explicit template owns presentation.</summary>
    private void RestoreDefaultItemPresentation()
    {
        if (Template is not null || ItemsHostPanel.ParentVisual is not null)
        {
            return;
        }

        AddChildVisual(ItemsHostPanel);
    }

    /// <summary>Rejects mutually exclusive WPF item-presentation sources.</summary>
    private void ValidateItemPresentationSources()
    {
        if (DisplayMemberPath.Length == 0 || (ItemTemplate is null && ItemTemplateSelector is null))
        {
            return;
        }

        throw new InvalidOperationException("DisplayMemberPath cannot be combined with ItemTemplate or ItemTemplateSelector.");
    }

    /// <summary>Reconciles the owner after cleanup failures before propagating the first callback exception.</summary>
    /// <param name="sender">The collection publisher.</param>
    /// <param name="e">The collection change.</param>
    private void HandleCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SetValue(HasItemsPropertyKey, !Items.IsEmpty);
        UpdateGroupingState();
        InvalidateItems();
        var generator = ReferenceEquals(_containers, Containers) ? _generator : null;
        var publishRemoval = CreateSingleRemovalPublication(e, generator);
        ExceptionDispatchInfo? failure = null;
        try
        {
            _groupPresentation?.Flatten(_containers);
            _containers?.RemoveMissing(SnapshotItems(), e, generator, publishRemoval);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (publishRemoval is null)
            {
                _generator?.NotifyItemsChanged(e);
            }

            OnItemsChanged(e);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Defers reporting one removal until the visual is detached, before it is cleared.</summary>
    /// <param name="change">The collection change.</param>
    /// <param name="generator">The generator the local coordinator owns.</param>
    /// <returns>The pending notification for a single positional removal, if applicable.</returns>
    private Action<int?>? CreateSingleRemovalPublication(NotifyCollectionChangedEventArgs change, ItemContainerGenerator? generator) =>
        _containers is not null && generator is not null && !IsGrouping &&
        change is { Action: NotifyCollectionChangedAction.Remove, OldStartingIndex: >= 0, OldItems.Count: 1 }
            ? position => generator.NotifyItemRemoved(change, position)
            : null;

    /// <summary>Copies source items before invoking overridable lifecycle callbacks.</summary>
    /// <returns>The item snapshot.</returns>
    private object?[] SnapshotItems()
    {
        var snapshot = new object?[Items.Count];
        Items.CopyTo(snapshot, 0);
        return snapshot;
    }

    /// <summary>Invalidates item layout and drawing.</summary>
    private void InvalidateItems()
    {
        VerifyAccess();
        _itemPresentationRevision++;
        _itemsDirty = true;
        if (ItemsHostPanel.ParentVisual is ItemsPresenter presenter)
        {
            presenter.InvalidateMeasureForLayoutChange();
        }

        InvalidateMeasureForLayoutChange();
    }
}
