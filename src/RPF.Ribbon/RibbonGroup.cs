// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroup.cs.
using System.Collections.Specialized;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// A logical group of controls as they appear on a tab of the ribbon. The groups of a tab resize independently of one another, so that their
/// controls fill the available space with the largest sizes that fit; a group that cannot show its controls shows them in a drop down.
/// </summary>
[TemplatePart(Name = CollapsedDropDownButtonTemplatePartName, Type = typeof(RibbonToggleButton))]
[TemplatePart(Name = HeaderContentPresenterTemplatePartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = HotBackgroundBorderTemplatePartName, Type = typeof(Border))]
[TemplatePart(Name = ItemsPresenterTemplatePartName, Type = typeof(ItemsPresenter))]
[TemplatePart(Name = PopupGridTemplatePartName, Type = typeof(Grid))]
[TemplatePart(Name = PopupTemplatePartName, Type = typeof(Popup))]
[TemplatePart(Name = TemplateContentControlTemplatePartName, Type = typeof(ContentControl))]
public partial class RibbonGroup : HeaderedItemsControl
{
    /// <summary>Identifies the <see cref="GroupSizeDefinitions"/> dependency property.</summary>
    public static readonly DependencyProperty GroupSizeDefinitionsProperty = DependencyProperty.Register(
        nameof(GroupSizeDefinitions),
        typeof(RibbonGroupSizeDefinitionBaseCollection),
        typeof(RibbonGroup),
        new FrameworkPropertyMetadata(OnGroupSizeDefinitionsChanged, static (d, value) => (object)CoerceGroupSizeDefinitions(d, value)));

    /// <summary>Identifies the <see cref="IsDropDownOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(
        nameof(IsDropDownOpen),
        typeof(bool),
        typeof(RibbonGroup),
        new FrameworkPropertyMetadata(false, OnIsDropDownOpenChanged, static (d, value) => (object)CoerceIsDropDownOpen(d, value)));

    /// <summary>Identifies the <see cref="IsCollapsed"/> dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty;

    /// <summary>Identifies the <see cref="SmallImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = RibbonControlService.SmallImageSourceProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="LargeImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = RibbonControlService.LargeImageSourceProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="ToolTipTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty =
        RibbonControlService.ToolTipTitleProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty =
        RibbonControlService.ToolTipDescriptionProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        RibbonControlService.ToolTipImageSourceProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterTitle"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty =
        RibbonControlService.ToolTipFooterTitleProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterDescription"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        RibbonControlService.ToolTipFooterDescriptionProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="ToolTipFooterImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        RibbonControlService.ToolTipFooterImageSourceProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(RibbonHelper.OnRibbonToolTipPropertyChanged));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty = RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="QuickAccessToolBarId"/> dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = RibbonControlService.QuickAccessToolBarIdProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>Identifies the <see cref="CanAddToQuickAccessToolBarDirectly"/> dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty.AddOwner(typeof(RibbonGroup), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="KeyTip"/> dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = KeyTipService.KeyTipProperty.AddOwner(typeof(RibbonGroup));

    /// <summary>The name of the part of the template that is the button that opens the drop down of a collapsed group.</summary>
    private const string CollapsedDropDownButtonTemplatePartName = "PART_ToggleButton";

    /// <summary>The name of the part of the template that presents the header.</summary>
    private const string HeaderContentPresenterTemplatePartName = "PART_Header";

    /// <summary>The name of the part of the template that is highlighted while the mouse is over the group.</summary>
    private const string HotBackgroundBorderTemplatePartName = "PART_HotBackground";

    /// <summary>The name of the part of the template that presents the items.</summary>
    private const string ItemsPresenterTemplatePartName = "ItemsPresenter";

    /// <summary>The name of the part of the template that is the grid of the drop down of a collapsed group.</summary>
    private const string PopupGridTemplatePartName = "PART_PopupGrid";

    /// <summary>The name of the part of the template that is the popup of a collapsed group.</summary>
    private const string PopupTemplatePartName = "PART_Popup";

    /// <summary>The name of the part of the template that presents the content of a template size definition.</summary>
    private const string TemplateContentControlTemplatePartName = "PART_TemplateContentControl";

    /// <summary>The time in milliseconds the highlight takes to fade in.</summary>
    private const int HotBackgroundFadeInMilliseconds = 200;

    /// <summary>The time in milliseconds the highlight takes to fade out.</summary>
    private const int HotBackgroundFadeOutMilliseconds = 400;

    /// <summary>The distance in device independent pixels between the bottom of a group and its key tip.</summary>
    private const double KeyTipVerticalOffsetDelta = 2;

    /// <summary>Stores the key that writes the <see cref="IsCollapsed"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsCollapsedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCollapsed),
        typeof(bool),
        typeof(RibbonGroup),
        new FrameworkPropertyMetadata(false, OnIsCollapsedChanged, CoerceIsCollapsed));

    /// <summary>The size definition that is used when a size definition is missing.</summary>
    private static readonly RibbonGroupSizeDefinition DefaultGroupSizeDefinition = new();

    /// <summary>The weak reference to the collection the group assigned to its <see cref="GroupSizeDefinitions"/> itself.</summary>
    private WeakReference _defaultGroupSizeDefinitionsRef;

    /// <summary>The position of the size that is applied among the size definitions, or -1 before one is applied.</summary>
    private int _sizeDefinitionIndex = -1;

    /// <summary>The button that opens the drop down of a collapsed group.</summary>
    private FrameworkElement _collapsedDropDownButton;

    /// <summary>The popup that shows the controls of a collapsed group.</summary>
    private Popup _collapsedGroupPopup;

    /// <summary>The border that is highlighted while the mouse is over the group.</summary>
    private Border _hotBackgroundBorder;

    /// <summary>The presenter of the header.</summary>
    private ContentPresenter _headerContentPresenter;

    /// <summary>The control that presents the content of a template size definition.</summary>
    private ContentControl _templateContentControl;

    /// <summary>The presenter of the items.</summary>
    private ItemsPresenter _itemsPresenter;

    /// <summary>The storyboard that shows the highlight.</summary>
    private Storyboard _mouseEnterStoryboard;

    /// <summary>The storyboard that hides the highlight.</summary>
    private Storyboard _mouseLeaveStoryboard;

    /// <summary>Whether the group was prepared by the tab that contains it.</summary>
    private bool _groupPrepared;

    /// <summary>Whether Escape returns the focus to the button that opened the drop down.</summary>
    private bool _retainFocusOnEscape;

    /// <summary>Whether the sizes of the group are waiting to be computed again.</summary>
    private bool _groupSizeUpdatePending;

    /// <summary>Whether a context menu of the group is open.</summary>
    private bool _inContextMenu;

    /// <summary>Initializes static members of the <see cref="RibbonGroup"/> class.</summary>
    static RibbonGroup()
    {
        IsCollapsedProperty = IsCollapsedPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonGroup);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonGroupItemsPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        HeaderProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnHeaderChanged));
        IsInQuickAccessToolBarProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnIsInQuickAccessToolBarChanged), RibbonControlService.IsInQuickAccessToolBarPropertyKey);
        ToolTipProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceToolTip));
        ContextMenuProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(RibbonHelper.OnContextMenuChanged, RibbonHelper.OnCoerceContextMenu));
        ContextMenuService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        ForegroundProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnForegroundChanged));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        RegisterClassHandlers(ownerType);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonGroup"/> class.</summary>
    public RibbonGroup()
    {
        var collection = new RibbonGroupSizeDefinitionBaseCollection();
        _defaultGroupSizeDefinitionsRef = new(collection);
        GroupSizeDefinitions = collection;

        // The sizes are computed asynchronously with the Loaded priority. Computing them once more here keeps the controls under the
        // content presenters from being laid out in their large variant first, whatever the width, and rendered twice at startup.
        Loaded += OnFirstLoaded;
        InitializeCustomKeyTipSiblings();
    }

    /// <summary>Gets a value indicating whether the group is shown collapsed: it looks like a drop down button that shows the controls in a popup.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        internal set => SetValue(IsCollapsedPropertyKey, value);
    }

    /// <summary>
    /// Gets or sets how the controls of the group are sized for the sizes of the group. Without a value, sizes are derived from the controls, so that
    /// controls shrink three at a time before the group collapses.
    /// </summary>
    public RibbonGroupSizeDefinitionBaseCollection GroupSizeDefinitions
    {
        get => (RibbonGroupSizeDefinitionBaseCollection)GetValue(GroupSizeDefinitionsProperty);
        set => SetValue(GroupSizeDefinitionsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the drop down of a collapsed group is open.</summary>
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Gets or sets the small image, normally a 16 by 16 icon.</summary>
    public ImageSource SmallImageSource
    {
        get => RibbonControlService.GetSmallImageSource(this);
        set => RibbonControlService.SetSmallImageSource(this, value);
    }

    /// <summary>Gets or sets the large image, normally a 32 by 32 icon.</summary>
    public ImageSource LargeImageSource
    {
        get => RibbonControlService.GetLargeImageSource(this);
        set => RibbonControlService.SetLargeImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the tooltip.</summary>
    public string ToolTipTitle
    {
        get => RibbonControlService.GetToolTipTitle(this);
        set => RibbonControlService.SetToolTipTitle(this, value);
    }

    /// <summary>Gets or sets the description of the tooltip.</summary>
    public string ToolTipDescription
    {
        get => RibbonControlService.GetToolTipDescription(this);
        set => RibbonControlService.SetToolTipDescription(this, value);
    }

    /// <summary>Gets or sets the image of the tooltip.</summary>
    public ImageSource ToolTipImageSource
    {
        get => RibbonControlService.GetToolTipImageSource(this);
        set => RibbonControlService.SetToolTipImageSource(this, value);
    }

    /// <summary>Gets or sets the title of the footer of the tooltip.</summary>
    public string ToolTipFooterTitle
    {
        get => RibbonControlService.GetToolTipFooterTitle(this);
        set => RibbonControlService.SetToolTipFooterTitle(this, value);
    }

    /// <summary>Gets or sets the description of the footer of the tooltip.</summary>
    public string ToolTipFooterDescription
    {
        get => RibbonControlService.GetToolTipFooterDescription(this);
        set => RibbonControlService.SetToolTipFooterDescription(this, value);
    }

    /// <summary>Gets or sets the image of the footer of the tooltip.</summary>
    public ImageSource ToolTipFooterImageSource
    {
        get => RibbonControlService.GetToolTipFooterImageSource(this);
        set => RibbonControlService.SetToolTipFooterImageSource(this, value);
    }

    /// <summary>Gets the ribbon the group belongs to, which supplies the brushes of the states of the group.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the border brush of the group while the mouse is over it.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets or sets the background of the group while the mouse is over it.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets a value indicating whether the group is in the quick access toolbar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets or sets the identifier that links a control of the ribbon with its counterpart in the quick access toolbar.</summary>
    public object QuickAccessToolBarId
    {
        get => RibbonControlService.GetQuickAccessToolBarId(this);
        set => RibbonControlService.SetQuickAccessToolBarId(this, value);
    }

    /// <summary>Gets or sets a value indicating whether the group can be added to the quick access toolbar directly.</summary>
    public bool CanAddToQuickAccessToolBarDirectly
    {
        get => RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(this);
        set => RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(this, value);
    }

    /// <summary>Gets or sets the key tip of the group, which is shown while the group is collapsed.</summary>
    public string KeyTip
    {
        get => KeyTipService.GetKeyTip(this);
        set => KeyTipService.SetKeyTip(this, value);
    }

    /// <summary>Gets the button of the template that opens the drop down of a collapsed group, or null.</summary>
    internal FrameworkElement CollapsedDropDownButton => _collapsedDropDownButton;

    /// <summary>Gets the presenter of the header of the template, or null.</summary>
    internal ContentPresenter HeaderContentPresenter => _headerContentPresenter;

    /// <summary>Gets the items presenter of the template of the group, which the key tips of its controls are aligned with; null without one.</summary>
    internal ItemsPresenter ItemsPresenter => _itemsPresenter;

    /// <summary>Gets the first visual child of the group.</summary>
    private FrameworkElement VisualChild => VisualChildrenCount == 0 ? null : GetVisualChild(0) as FrameworkElement;

    /// <summary>Finds the parts of the template, the tooltip and the context menu, and applies the size of the group to the presenters.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _headerContentPresenter = GetTemplateChild(HeaderContentPresenterTemplatePartName) as ContentPresenter;
        _collapsedDropDownButton = GetTemplateChild(CollapsedDropDownButtonTemplatePartName) as FrameworkElement;
        _templateContentControl = GetTemplateChild(TemplateContentControlTemplatePartName) as ContentControl;
        _itemsPresenter = GetTemplateChild(ItemsPresenterTemplatePartName) as ItemsPresenter;
        _collapsedGroupPopup = GetTemplateChild(PopupTemplatePartName) as Popup;
        HookHotBackground();

        CoerceValue(ToolTipProperty);
        RibbonHelper.SetContentAsToolTip(this, VisualChild, Header, IsCollapsed && !IsDropDownOpen);

        // Coerces to get a default context menu when none was specified.
        PropertyHelper.TransferProperty(this, ContextMenuProperty);
        PropertyHelper.TransferProperty(this, RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty);

        var groupSizeDefinitions = GroupSizeDefinitions;
        if (groupSizeDefinitions is null || _sizeDefinitionIndex < 0 || _sizeDefinitionIndex >= groupSizeDefinitions.Count)
        {
            return;
        }

        _ = SetAppropriatePresenterVisibility(groupSizeDefinitions[_sizeDefinitionIndex] is RibbonGroupSizeDefinition ? Visibility.Visible : Visibility.Collapsed);
    }

    /// <summary>Prepares the group when the container is generated for it: applies the right size of the group.</summary>
    internal void PrepareRibbonGroup()
    {
        QueueGroupSizeDefinitionsUpdate();
        _groupPrepared = true;
    }

    /// <summary>Clears the group when the container is cleared.</summary>
    internal void ClearRibbonGroup() => _groupPrepared = false;

    /// <summary>Moves to the next larger size definition and applies it.</summary>
    /// <param name="update">Whether the size is applied; when false the group only tells whether it can grow.</param>
    /// <returns>Whether a larger size exists.</returns>
    internal bool IncreaseGroupSize(bool update)
    {
        if (_sizeDefinitionIndex <= 0 || GroupSizeDefinitions.Count == 0)
        {
            return false;
        }

        if (!update)
        {
            return true;
        }

        _sizeDefinitionIndex--;
        ApplyGroupSizeDefinitionBase(GroupSizeDefinitions[_sizeDefinitionIndex]);
        return true;
    }

    /// <summary>Moves to the next smaller size definition and applies it.</summary>
    /// <returns>Whether a smaller size exists.</returns>
    internal bool DecreaseGroupSize()
    {
        if (_sizeDefinitionIndex < 0 || _sizeDefinitionIndex >= GroupSizeDefinitions.Count - 1)
        {
            return false;
        }

        _sizeDefinitionIndex++;
        ApplyGroupSizeDefinitionBase(GroupSizeDefinitions[_sizeDefinitionIndex]);
        return true;
    }

    /// <summary>Computes the sizes of the group again, later, so that its controls are in the tree by then. Requests made while one is waiting are folded into it.</summary>
    internal void QueueGroupSizeDefinitionsUpdate()
    {
        if (_groupSizeUpdatePending)
        {
            return;
        }

        _groupSizeUpdatePending = true;
        _ = Dispatcher.InvokeAsync(UpdateGroupSizeDefinitionsCallback, DispatcherPriority.Loaded);
    }

    /// <summary>Tells the panel of the groups when the group changes its width, so that it can resize the groups.</summary>
    /// <param name="sizeInfo">The change of the size.</param>
    protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        if (!sizeInfo.WidthChanged)
        {
            return;
        }

        (VisualTreeHelper.GetParent(this) as RibbonGroupsPanel)?.OnChildGroupRenderSizeChanged(this, sizeInfo.PreviousSize.Width);
    }

    /// <summary>Applies the first size of a group in the quick access toolbar, then measures.</summary>
    /// <param name="constraint">The space available to the group.</param>
    /// <returns>The size the group needs.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (IsInQuickAccessToolBar && _sizeDefinitionIndex < 0 && GroupSizeDefinitions.Count > 0)
        {
            _sizeDefinitionIndex = 0;
            ApplyGroupSizeDefinitionBase(GroupSizeDefinitions[0]);
        }

        return base.MeasureOverride(constraint);
    }

    /// <summary>Fades the highlight in.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (_mouseEnterStoryboard is null || IsCollapsed)
        {
            return;
        }

        _mouseEnterStoryboard.Stop();
        _mouseEnterStoryboard.Begin();
    }

    /// <summary>Fades the highlight out.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_mouseLeaveStoryboard is null || IsCollapsed)
        {
            return;
        }

        _mouseLeaveStoryboard.Stop();
        _mouseLeaveStoryboard.Begin();
    }

    /// <summary>Creates the automation peer of the group.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonGroupAutomationPeer(this);

    /// <summary>Generates a ribbon control as the container of an item.</summary>
    /// <returns>The container.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonControl();

    /// <summary>Tells whether an item is its own container: a ribbon control is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item is a ribbon control.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonControl;

    /// <summary>Gives a container the size that belongs to its position in the size of the group that is applied.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        PrepareContainerSize(element);
    }

    /// <summary>Clears the size of a container, so that measuring is invalidated for it before it moves to the presenter of another template.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        // The size must be cleared when the group collapses, so that measure is invalidated for the subtree before it is inserted into the presenter of the
        // collapsed template.
        element.ClearValue(RibbonControlService.ControlSizeDefinitionProperty);
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Computes the sizes of the group again, later, when its items changed.</summary>
    /// <param name="e">The change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        QueueGroupSizeDefinitionsUpdate();
    }

    /// <summary>Registers the handlers of the events the group handles itself.</summary>
    /// <param name="ownerType">The type of the group.</param>
    private static void RegisterClassHandlers(Type ownerType)
    {
        EventManager.RegisterClassHandler(ownerType, Mouse.PreviewMouseDownOutsideCapturedElementEvent, new MouseButtonEventHandler(OnClickThroughThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.LostMouseCaptureEvent, new MouseEventHandler(OnLostMouseCaptureThunk), true);
        EventManager.RegisterClassHandler(ownerType, RibbonControlService.DismissPopupEvent, new RibbonDismissPopupEventHandler(OnDismissPopupThunk));
        EventManager.RegisterClassHandler(ownerType, Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseDownThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuOpeningEvent, new ContextMenuEventHandler(OnContextMenuOpeningThunk), true);
        EventManager.RegisterClassHandler(ownerType, ContextMenuClosingEvent, new ContextMenuEventHandler(OnContextMenuClosingThunk), true);
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
    }

    /// <summary>Creates the animation that shows or hides the highlight of the group.</summary>
    /// <param name="shouldTurnOn">Whether the highlight is shown.</param>
    /// <param name="target">The element that is highlighted.</param>
    /// <returns>The animation.</returns>
    private static DoubleAnimation CreateOpacityAnimation(bool shouldTurnOn, DependencyObject target)
    {
        var opacityAnimation = shouldTurnOn
            ? new DoubleAnimation(1, new Duration(TimeSpan.FromMilliseconds(HotBackgroundFadeInMilliseconds)))
            : new DoubleAnimation(0, new Duration(TimeSpan.FromMilliseconds(HotBackgroundFadeOutMilliseconds)));
        opacityAnimation.SetValue(Storyboard.TargetProperty, target);
        opacityAnimation.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(nameof(Opacity)));
        return opacityAnimation;
    }

    /// <summary>Gives the header the foreground that was set on the group, unless the high contrast colors apply.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbonGroup = (RibbonGroup)d;
        if (ribbonGroup._headerContentPresenter is null)
        {
            return;
        }

        var newValueSource = DependencyPropertyHelper.GetValueSource(ribbonGroup, ForegroundProperty).BaseValueSource;
        if (newValueSource > BaseValueSource.Inherited && !SystemParameters.HighContrast)
        {
            ribbonGroup._headerContentPresenter.SetValue(TextElement.ForegroundProperty, e.NewValue);
            return;
        }

        ribbonGroup._headerContentPresenter.ClearValue(TextElement.ForegroundProperty);
    }

    /// <summary>Shows the header as the tooltip of a collapsed group.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbonGroup = (RibbonGroup)d;
        RibbonHelper.SetContentAsToolTip(ribbonGroup, ribbonGroup.VisualChild, ribbonGroup.Header, ribbonGroup.IsCollapsed && !ribbonGroup.IsDropDownOpen);
    }

    /// <summary>Closes the drop down of a group that is not collapsed any more, and shows the header as the tooltip of a collapsed group.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnIsCollapsedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbonGroup = (RibbonGroup)d;
        RibbonHelper.DelayCoerceProperty(ribbonGroup, IsDropDownOpenProperty);
        ribbonGroup.CoerceValue(ToolTipProperty);
        RibbonHelper.SetContentAsToolTip(ribbonGroup, ribbonGroup.VisualChild, ribbonGroup.Header, ribbonGroup.IsCollapsed && !ribbonGroup.IsDropDownOpen);
    }

    /// <summary>Makes a group in the quick access toolbar collapsed.</summary>
    /// <param name="d">The group.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>True for a group in the quick access toolbar, else the value.</returns>
    private static object CoerceIsCollapsed(DependencyObject d, object baseValue) => ((RibbonGroup)d).IsInQuickAccessToolBar ? true : baseValue;

    /// <summary>Collapses a group that is put in the quick access toolbar.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnIsInQuickAccessToolBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(IsCollapsedProperty);

    /// <summary>Gives a collapsed group with a closed drop down the ribbon tooltip when it has none.</summary>
    /// <param name="d">The group.</param>
    /// <param name="value">The tooltip that was set.</param>
    /// <returns>The tooltip.</returns>
    private static object CoerceToolTip(DependencyObject d, object value)
    {
        var ribbonGroup = (RibbonGroup)d;
        return value is null && ribbonGroup.IsCollapsed && !ribbonGroup.IsDropDownOpen ? RibbonHelper.CoerceRibbonToolTip(d, value) : value;
    }

    /// <summary>Computes the sizes of the group once more when the group is loaded, which spares a second render at startup.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The event data.</param>
    private void OnFirstLoaded(object sender, RoutedEventArgs e) => UpdateGroupSizeDefinitionsCallback();

    /// <summary>Enables the custom key tip siblings of the group.</summary>
    private void InitializeCustomKeyTipSiblings() => KeyTipService.SetCustomSiblingKeyTipElements(this, new RibbonGroupCustomKeyTipSiblings(this));

    /// <summary>Finds the highlight border of the template and makes its animations.</summary>
    private void HookHotBackground()
    {
        if (_hotBackgroundBorder is not null)
        {
            _mouseEnterStoryboard = null;
            _mouseLeaveStoryboard = null;
        }

        _hotBackgroundBorder = GetTemplateChild(HotBackgroundBorderTemplatePartName) as Border;
        if (_hotBackgroundBorder is null)
        {
            return;
        }

        _mouseEnterStoryboard = new();
        _mouseEnterStoryboard.Children.Add(CreateOpacityAnimation(true, _hotBackgroundBorder));
        _mouseLeaveStoryboard = new();
        _mouseLeaveStoryboard.Children.Add(CreateOpacityAnimation(false, _hotBackgroundBorder));

        if (GetTemplateChild(PopupGridTemplatePartName) is not Grid popupGrid)
        {
            return;
        }

        popupGrid.MouseEnter += (_, _) =>
        {
            _mouseEnterStoryboard.Stop();
            _mouseEnterStoryboard.Begin();
        };
        popupGrid.MouseLeave += (_, _) =>
        {
            _mouseLeaveStoryboard.Stop();
            _mouseLeaveStoryboard.Begin();
        };
    }
}
