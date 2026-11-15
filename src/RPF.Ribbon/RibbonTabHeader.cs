// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTabHeader.cs.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The header of a <see cref="RibbonTab"/>, which the ribbon shows in its tab header items control. It takes its content, style, enabled state, visibility
/// and key tip from the tab, and selects the tab when it is clicked or focused.
/// </summary>
[TemplatePart(Name = OuterBorderTemplatePartName, Type = typeof(Border))]
public partial class RibbonTabHeader : ContentControl
{
    /// <summary>Identifies the <see cref="CheckedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = RibbonControlService.CheckedBackgroundProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="CheckedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = RibbonControlService.CheckedBorderBrushProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="ContextualTabGroup"/> dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupProperty;

    /// <summary>Identifies the <see cref="FocusedBackground"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = RibbonControlService.FocusedBackgroundProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="FocusedBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = RibbonControlService.FocusedBorderBrushProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="IsContextualTab"/> dependency property.</summary>
    public static readonly DependencyProperty IsContextualTabProperty;

    /// <summary>Identifies the <see cref="IsRibbonTabSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsRibbonTabSelectedProperty;

    /// <summary>Identifies the <see cref="MouseOverBackground"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = RibbonControlService.MouseOverBackgroundProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="MouseOverBorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = RibbonControlService.MouseOverBorderBrushProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonTabHeader));

    /// <summary>Stores the key that writes the <see cref="IsRibbonTabSelected"/> dependency property.</summary>
    internal static readonly DependencyPropertyKey IsRibbonTabSelectedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsRibbonTabSelected),
        typeof(bool),
        typeof(RibbonTabHeader),
        new FrameworkPropertyMetadata(false, OnIsRibbonTabSelectedChanged, OnCoerceIsRibbonTabSelected));

    /// <summary>The name of the part of the template that is the outer border.</summary>
    private const string OuterBorderTemplatePartName = "PART_OuterBorder";

    /// <summary>The number that divides the width of the header to get its center.</summary>
    private const double HalfDivisor = 2;

    /// <summary>The distance in device independent pixels between the bottom of a tab header and its key tip.</summary>
    private const double KeyTipVerticalOffsetDelta = 3;

    /// <summary>Stores the key that writes the <see cref="ContextualTabGroup"/> dependency property.</summary>
    private static readonly DependencyPropertyKey ContextualTabGroupPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ContextualTabGroup),
        typeof(RibbonContextualTabGroup),
        typeof(RibbonTabHeader),
        new FrameworkPropertyMetadata(null, null, CoerceContextualTabGroup));

    /// <summary>Stores the key that writes the <see cref="IsContextualTab"/> dependency property.</summary>
    private static readonly DependencyPropertyKey IsContextualTabPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsContextualTab),
        typeof(bool),
        typeof(RibbonTabHeader),
        new FrameworkPropertyMetadata(false, null, CoerceIsContextualTab));

    /// <summary>The padding the header had before the panel of the tab headers reduced it, which is the most padding it has.</summary>
    private Thickness _initialPadding = new(double.NaN);

    /// <summary>The outer border of the template.</summary>
    private Border _outerBorder;

    /// <summary>Initializes static members of the <see cref="RibbonTabHeader"/> class.</summary>
    static RibbonTabHeader()
    {
        ContextualTabGroupProperty = ContextualTabGroupPropertyKey.DependencyProperty;
        IsContextualTabProperty = IsContextualTabPropertyKey.DependencyProperty;
        IsRibbonTabSelectedProperty = IsRibbonTabSelectedPropertyKey.DependencyProperty;
        var ownerType = typeof(RibbonTabHeader);
        IsEnabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, OnCoerceIsEnabled));
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        VisibilityProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceVisibility));
        ToolTipService.ShowOnDisabledProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(true));
        StyleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceStyle));
        ContentProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceContent));
        ContentTemplateProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceContentTemplate));
        ContentTemplateSelectorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceContentTemplateSelector));
        ContentStringFormatProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnNotifyPropertyChanged, CoerceStringFormat));
        _ = KeyTipService.KeyTipProperty.AddOwner(ownerType, new FrameworkPropertyMetadata(null, CoerceKeyTip));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.ActivatingKeyTipEvent, new ActivatingKeyTipEventHandler(OnActivatingKeyTipThunk));
        EventManager.RegisterClassHandler(ownerType, KeyTipService.KeyTipAccessedEvent, new KeyTipAccessedEventHandler(OnKeyTipAccessedThunk));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeader"/> class.</summary>
    public RibbonTabHeader() => IsVisibleChanged += OnIsVisibleChanged;

    /// <summary>Gets or sets the background of the header while its tab is selected.</summary>
    public Brush CheckedBackground
    {
        get => RibbonControlService.GetCheckedBackground(this);
        set => RibbonControlService.SetCheckedBackground(this, value);
    }

    /// <summary>Gets or sets the border brush of the header while its tab is selected.</summary>
    public Brush CheckedBorderBrush
    {
        get => RibbonControlService.GetCheckedBorderBrush(this);
        set => RibbonControlService.SetCheckedBorderBrush(this, value);
    }

    /// <summary>Gets the contextual tab group of the tab of the header.</summary>
    public RibbonContextualTabGroup ContextualTabGroup
    {
        get => (RibbonContextualTabGroup)GetValue(ContextualTabGroupProperty);
        private set => SetValue(ContextualTabGroupPropertyKey, value);
    }

    /// <summary>Gets or sets the background of the header while it has the keyboard focus.</summary>
    public Brush FocusedBackground
    {
        get => RibbonControlService.GetFocusedBackground(this);
        set => RibbonControlService.SetFocusedBackground(this, value);
    }

    /// <summary>Gets or sets the border brush of the header while it has the keyboard focus.</summary>
    public Brush FocusedBorderBrush
    {
        get => RibbonControlService.GetFocusedBorderBrush(this);
        set => RibbonControlService.SetFocusedBorderBrush(this, value);
    }

    /// <summary>Gets a value indicating whether the tab of the header belongs to a contextual tab group.</summary>
    public bool IsContextualTab
    {
        get => (bool)GetValue(IsContextualTabProperty);
        private set => SetValue(IsContextualTabPropertyKey, value);
    }

    /// <summary>Gets a value indicating whether the tab of the header is selected.</summary>
    public bool IsRibbonTabSelected
    {
        get => (bool)GetValue(IsRibbonTabSelectedProperty);
        internal set => SetValue(IsRibbonTabSelectedPropertyKey, value);
    }

    /// <summary>Gets or sets the background of the header while the mouse is over it.</summary>
    public Brush MouseOverBackground
    {
        get => RibbonControlService.GetMouseOverBackground(this);
        set => RibbonControlService.SetMouseOverBackground(this, value);
    }

    /// <summary>Gets or sets the border brush of the header while the mouse is over it.</summary>
    public Brush MouseOverBorderBrush
    {
        get => RibbonControlService.GetMouseOverBorderBrush(this);
        set => RibbonControlService.SetMouseOverBorderBrush(this, value);
    }

    /// <summary>Gets the ribbon the header belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets the tab the header belongs to; null when the header is not in the tab header items control of a ribbon.</summary>
    internal RibbonTab RibbonTab
    {
        get
        {
            var tabHeaderItemsControl = ItemsControl.ItemsControlFromItemContainer(this);
            var ribbon = Ribbon;
            if (tabHeaderItemsControl is null || ribbon is null)
            {
                return null;
            }

            var index = tabHeaderItemsControl.ItemContainerGenerator.IndexFromContainer(this);
            return index < 0 ? null : ribbon.ItemContainerGenerator.ContainerFromIndex(index) as RibbonTab;
        }
    }

    /// <summary>Gets the padding the header had initially, which is the most padding it has.</summary>
    internal Thickness DefaultPadding
    {
        get
        {
            if (double.IsNaN(_initialPadding.Left))
            {
                _initialPadding = Padding;
            }

            return _initialPadding;
        }
    }

    /// <summary>Gets or sets a value indicating whether the content of the header is shown as a tooltip, which the panel of the tab headers asks for while the header is clipped.</summary>
    internal bool ShowLabelToolTip
    {
        get => RibbonHelper.GetIsContentTooltip(VisualChild, Content);
        set => RibbonHelper.SetContentAsToolTip(this, VisualChild, Content, value);
    }

    /// <summary>Gets the first visual child, which is the root of the template.</summary>
    private FrameworkElement VisualChild => VisualChildrenCount == 0 ? null : GetVisualChild(0) as FrameworkElement;

    /// <summary>Finds the outer border of the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _outerBorder = GetTemplateChild(OuterBorderTemplatePartName) as Border;
    }

    /// <summary>Makes the header take everything it shows from its tab.</summary>
    internal void PrepareRibbonTabHeader()
    {
        CoerceValue(IsContextualTabProperty);
        CoerceValue(ContextualTabGroupProperty);
        CoerceValue(IsRibbonTabSelectedProperty);
        CoerceValue(IsEnabledProperty);
        CoerceValue(VisibilityProperty);
        CoerceValue(KeyTipService.KeyTipProperty);
        InitializeTransferProperties();
    }

    /// <summary>Takes the style, content, template, template selector and string format from the tab and the ribbon.</summary>
    internal void InitializeTransferProperties()
    {
        PropertyHelper.TransferProperty(this, StyleProperty);
        PropertyHelper.TransferProperty(this, ContentTemplateProperty);
        PropertyHelper.TransferProperty(this, ContentTemplateSelectorProperty);
        PropertyHelper.TransferProperty(this, ContentStringFormatProperty);
        PropertyHelper.TransferProperty(this, ContentProperty);
    }

    /// <summary>Takes over what changed on the header, its tab or its ribbon.</summary>
    /// <param name="e">The change of the property.</param>
    internal void NotifyPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (GetStyleOrTemplateTransfer(e.Property) is { } styleOrTemplate)
        {
            PropertyHelper.TransferProperty(this, styleOrTemplate);
        }
        else if (GetContentTransfer(e.Property) is { } content)
        {
            PropertyHelper.TransferProperty(this, content);
        }
        else if (e.Property == RibbonTab.ContextualTabGroupHeaderProperty)
        {
            CoerceValue(IsContextualTabProperty);
        }
        else if (e.Property == RibbonTab.ContextualTabGroupProperty)
        {
            CoerceValue(ContextualTabGroupProperty);
        }
    }

    /// <summary>Recalculates the edges the tab has beside its header, once the ribbon has been laid out.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        // Ensure the ribbon is fully rendered before calculating the edges of the header.
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)RecalculateTabHeaderLeftAndRightCallback);
    }

    /// <summary>Creates the automation peer of the header.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabHeaderAutomationPeer(this);

    /// <summary>Lets the ribbon decide what a click on the header means.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Ribbon is { } ribbon)
        {
            ribbon.NotifyMouseClickedOnTabHeader(this, e);
            e.Handled = true;
        }

        base.OnMouseLeftButtonDown(e);
    }

    /// <summary>Selects the tab while its header has the focus.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        RibbonTab?.IsSelected = true;
    }

    /// <summary>Moves the focus into the tab with the down arrow, and opens the ribbon or gives up the focus with space and enter.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (e.Key == Key.Down)
        {
            // Try to move the focus to the first element of the tab.
            if (RibbonTab is { } tab && tab.MoveFocus(new(FocusNavigationDirection.First)))
            {
                e.Handled = true;
            }
        }
        else if (e.Key is Key.Space or Key.Enter && Ribbon is { } ribbon)
        {
            HandleActivationKey(ribbon, e);
        }
    }

    /// <summary>Positions the key tip of the header below it, and hides the key tip while the header is scrolled out of the ribbon.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e)
    {
        if (e.OriginalSource != this)
        {
            return;
        }

        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter;
        e.KeyTipHorizontalOffset = 0;
        e.KeyTipVerticalOffset = 0;
        if (Ribbon is not { } ribbon || ribbon.RibbonTabHeaderItemsControl is not { IsVisible: true } tabHeaderItemsControl)
        {
            return;
        }

        PlaceKeyTip(e, ribbon, tabHeaderItemsControl);
    }

    /// <summary>Selects the tab of the header, makes it the next key tip scope, focuses the header and opens a minimized ribbon.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e)
    {
        if (e.OriginalSource != this)
        {
            return;
        }

        if (RibbonTab is { } tab)
        {
            // Select the tab and make it next keytip scope.
            tab.IsSelected = true;
            if (KeyTipService.GetIsKeyTipScope(tab))
            {
                e.TargetKeyTipScope = tab;
            }
        }

        _ = Focus();
        if (Ribbon is { IsMinimized: true, IsDropDownOpen: false } ribbon)
        {
            ribbon.IsDropDownOpen = true;
        }

        e.Handled = true;
    }

    /// <summary>Finds the style or template property of the header that takes over a property that changed.</summary>
    /// <param name="changed">The property that changed.</param>
    /// <returns>The property of the header; null when the change does not concern the style or a template.</returns>
    private static DependencyProperty GetStyleOrTemplateTransfer(DependencyProperty changed)
    {
        if (changed == StyleProperty || changed == RibbonTab.HeaderStyleProperty || changed == Ribbon.TabHeaderStyleProperty)
        {
            return StyleProperty;
        }

        if (changed == ContentTemplateProperty || changed == RibbonTab.HeaderTemplateProperty || changed == Ribbon.TabHeaderTemplateProperty)
        {
            return ContentTemplateProperty;
        }

        return changed == ContentTemplateSelectorProperty || changed == RibbonTab.HeaderTemplateSelectorProperty ? ContentTemplateSelectorProperty : null;
    }

    /// <summary>Finds the content property of the header that takes over a property that changed.</summary>
    /// <param name="changed">The property that changed.</param>
    /// <returns>The property of the header; null when the change does not concern the content or its string format.</returns>
    private static DependencyProperty GetContentTransfer(DependencyProperty changed)
    {
        if (changed == ContentProperty || changed == RibbonTab.HeaderProperty)
        {
            return ContentProperty;
        }

        return changed == ContentStringFormatProperty || changed == RibbonTab.HeaderStringFormatProperty ? ContentStringFormatProperty : null;
    }

    /// <summary>Coerces the contextual tab group: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The contextual tab group of the tab; else the value that was set.</returns>
    private static object CoerceContextualTabGroup(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.ContextualTabGroup : baseValue;

    /// <summary>Coerces whether the tab is contextual: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>Whether the tab has a contextual tab group header; else the value that was set.</returns>
    private static object CoerceIsContextualTab(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.ContextualTabGroupHeader is not null : baseValue;

    /// <summary>Coerces whether the tab is selected: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>Whether the tab is selected; else the value that was set.</returns>
    private static object OnCoerceIsRibbonTabSelected(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.IsSelected : baseValue;

    /// <summary>Coerces whether the header is enabled: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>Whether the tab is enabled; else the value that was set.</returns>
    private static object OnCoerceIsEnabled(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.IsEnabled : baseValue;

    /// <summary>Coerces the visibility of the header: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The visibility of the tab; else the value that was set.</returns>
    private static object CoerceVisibility(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.Visibility : baseValue;

    /// <summary>Gives up the keyboard focus when the tab of the header is no longer selected.</summary>
    /// <param name="d">The header.</param>
    /// <param name="e">The change.</param>
    private static void OnIsRibbonTabSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue || Keyboard.FocusedElement != d)
        {
            return;
        }

        _ = Keyboard.Focus(null);
    }

    /// <summary>Takes over what changed on the header.</summary>
    /// <param name="d">The header.</param>
    /// <param name="e">The change.</param>
    private static void OnNotifyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonTabHeader)d).NotifyPropertyChanged(e);

    /// <summary>Coerces the style: the header, else the tab, else the ribbon, decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The style.</returns>
    private static object CoerceStyle(DependencyObject d, object baseValue)
    {
        var tabHeader = (RibbonTabHeader)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(d, baseValue, StyleProperty, tabHeader.RibbonTab, RibbonTab.HeaderStyleProperty, tabHeader.Ribbon, Ribbon.TabHeaderStyleProperty);
    }

    /// <summary>Coerces the content: the header, else the header of the tab, decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The content.</returns>
    private static object CoerceContent(DependencyObject d, object baseValue) =>
        PropertyHelper.GetCoercedTransferPropertyValue(d, baseValue, ContentProperty, ((RibbonTabHeader)d).RibbonTab, RibbonTab.HeaderProperty);

    /// <summary>Coerces the content template: the header, else the tab, else the ribbon, decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The template.</returns>
    private static object CoerceContentTemplate(DependencyObject d, object baseValue)
    {
        var tabHeader = (RibbonTabHeader)d;
        return PropertyHelper.GetCoercedTransferPropertyValue(
            d,
            baseValue,
            ContentTemplateProperty,
            tabHeader.RibbonTab,
            RibbonTab.HeaderTemplateProperty,
            tabHeader.Ribbon,
            Ribbon.TabHeaderTemplateProperty);
    }

    /// <summary>Coerces the content template selector: the header, else the tab, decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The selector.</returns>
    private static object CoerceContentTemplateSelector(DependencyObject d, object baseValue) =>
        PropertyHelper.GetCoercedTransferPropertyValue(d, baseValue, ContentTemplateSelectorProperty, ((RibbonTabHeader)d).RibbonTab, RibbonTab.HeaderTemplateSelectorProperty);

    /// <summary>Coerces the content string format: the header, else the tab, decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The string format.</returns>
    private static object CoerceStringFormat(DependencyObject d, object baseValue) =>
        PropertyHelper.GetCoercedTransferPropertyValue(d, baseValue, ContentStringFormatProperty, ((RibbonTabHeader)d).RibbonTab, RibbonTab.HeaderStringFormatProperty);

    /// <summary>Coerces the key tip: the tab decides.</summary>
    /// <param name="d">The header.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The key tip of the tab; else the value that was set.</returns>
    private static object CoerceKeyTip(DependencyObject d, object baseValue) => ((RibbonTabHeader)d).RibbonTab is { } tab ? tab.KeyTip : baseValue;

    /// <summary>Hands the activating key tip event to the virtual method.</summary>
    /// <param name="sender">The header.</param>
    /// <param name="e">The event data.</param>
    private static void OnActivatingKeyTipThunk(object sender, ActivatingKeyTipEventArgs e) => ((RibbonTabHeader)sender).OnActivatingKeyTip(e);

    /// <summary>Hands the key tip accessed event to the virtual method.</summary>
    /// <param name="sender">The header.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipAccessedThunk(object sender, KeyTipAccessedEventArgs e) => ((RibbonTabHeader)sender).OnKeyTipAccessed(e);

    /// <summary>Opens a minimized ribbon, or gives up the focus when the ribbon is not minimized.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <param name="e">The event data.</param>
    private static void HandleActivationKey(Ribbon ribbon, KeyEventArgs e)
    {
        if (!ribbon.IsMinimized)
        {
            // Restore the focus if the ribbon is not minimized.
            ribbon.RestoreFocusAndCapture(false);
            e.Handled = true;
        }
        else if (!ribbon.IsDropDownOpen)
        {
            // Open the drop down of the ribbon when space or enter is pressed on a tab header.
            ribbon.IsDropDownOpen = true;
            e.Handled = true;
        }
    }

    /// <summary>Places the key tip below the header, or hides it when the center of the header is outside of the tab header items control or of the ribbon.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="ribbon">The ribbon.</param>
    /// <param name="tabHeaderItemsControl">The tab header items control of the ribbon.</param>
    private void PlaceKeyTip(ActivatingKeyTipEventArgs e, Ribbon ribbon, RibbonTabHeaderItemsControl tabHeaderItemsControl)
    {
        var headerToItemsControl = TransformToAncestor(tabHeaderItemsControl);
        var itemsControlToRibbon = tabHeaderItemsControl.TransformToAncestor(ribbon);
        if (headerToItemsControl is null || itemsControlToRibbon is null)
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        var tabHeaderOrigin = headerToItemsControl.Transform(default);
        var tabHeaderCenterX = tabHeaderOrigin.X + (ActualWidth / HalfDivisor);
        var tabHeaderItemsControlOrigin = itemsControlToRibbon.Transform(default);
        var horizontalOffset = tabHeaderCenterX + tabHeaderItemsControlOrigin.X;
        if (DoubleUtil.LessThan(tabHeaderCenterX, 0) || DoubleUtil.GreaterThan(tabHeaderCenterX, tabHeaderItemsControl.ActualWidth)
            || DoubleUtil.LessThan(horizontalOffset, 0) || DoubleUtil.GreaterThan(horizontalOffset, ribbon.ActualWidth))
        {
            e.KeyTipVisibility = Visibility.Hidden;
            return;
        }

        // Determine the position of the key tip with respect to the ribbon, so that it does not get clipped.
        e.KeyTipHorizontalOffset = horizontalOffset;
        e.KeyTipVerticalOffset = tabHeaderItemsControlOrigin.Y + tabHeaderOrigin.Y + ActualHeight + KeyTipVerticalOffsetDelta;
        e.KeyTipHorizontalPlacement = KeyTipHorizontalPlacement.KeyTipCenterAtTargetLeft;
        e.KeyTipVerticalPlacement = KeyTipVerticalPlacement.KeyTipCenterAtTargetTop;
        e.PlacementTarget = ribbon;
    }

    /// <summary>Calculates the left and right edges of the header in the coordinate space of the tab, and gives them to the tab.</summary>
    private void RecalculateTabHeaderLeftAndRightCallback()
    {
        var ribbon = Ribbon;
        var ribbonTab = RibbonTab;
        if (ribbon is null || ribbonTab is null || !ribbon.IsAncestorOf(ribbonTab))
        {
            return;
        }

        var margin = _outerBorder?.Margin ?? default;
        var borderThickness = _outerBorder?.BorderThickness ?? default;
        var leftBottom = new Point(margin.Left + borderThickness.Left, ActualHeight);
        var rightBottom = new Point(ActualWidth - margin.Right - borderThickness.Right, ActualHeight);
        var transformToRibbon = TransformToAncestor(ribbon);
        _ = transformToRibbon.TryTransform(leftBottom, out leftBottom);
        _ = transformToRibbon.TryTransform(rightBottom, out rightBottom);
        var transformToRibbonTab = ribbon.TransformToDescendant(ribbonTab);
        _ = transformToRibbonTab.TryTransform(leftBottom, out leftBottom);
        _ = transformToRibbonTab.TryTransform(rightBottom, out rightBottom);
        ribbonTab.TabHeaderLeft = leftBottom.X;
        ribbonTab.TabHeaderRight = rightBottom.X;
    }

    /// <summary>Lays out the panel of the header again when the header appears or goes.</summary>
    /// <param name="sender">The header.</param>
    /// <param name="e">The change.</param>
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => (VisualTreeHelper.GetParent(this) as Panel)?.InvalidateMeasure();
}
