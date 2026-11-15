// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonContextualTabGroup.cs.
using System.Collections;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The header of a contextual tab group, the colored label above the headers of the tabs that belong to the group. It is the container of the items of a
/// <see cref="RibbonContextualTabGroupItemsControl"/>. The group is collapsed until it is made visible, and the tabs of the group follow its visibility.
/// </summary>
[ContentProperty(nameof(Header))]
public partial class RibbonContextualTabGroup : Control
{
    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object), typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(null, OnHeaderChanged));

    /// <summary>Identifies the <see cref="HeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(nameof(HeaderStringFormat), typeof(string), typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonContextualTabGroup));

    /// <summary>The height the separators between the groups fall short of the height of the headers of the tabs.</summary>
    internal const double TabHeaderSeparatorHeightDelta = 4.0;

    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClickCount = 2;

    /// <summary>The tabs of the group, created when they are first asked for.</summary>
    private TabsEnumerable _tabs;

    /// <summary>Initializes static members of the <see cref="RibbonContextualTabGroup"/> class.</summary>
    static RibbonContextualTabGroup()
    {
        var ownerType = typeof(RibbonContextualTabGroup);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        VisibilityProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(Visibility.Collapsed, OnVisibilityChanged, CoerceVisibility));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the header, which is the label of the group.</summary>
    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets the template that shows the header.</summary>
    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>Gets or sets the selector of the template that shows the header; it is ignored while there is a header template.</summary>
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the format that shows the header as text, while there is no template.</summary>
    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }

    /// <summary>Gets the ribbon the group belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets a value indicating whether the label of the group shows as a tooltip, which it does while the header is cut off.</summary>
    internal bool ShowLabelToolTip
    {
        get => RibbonHelper.GetIsContentTooltip(VisualChild, Header);
        set => RibbonHelper.SetContentAsToolTip(this, VisualChild, Header, value);
    }

    /// <summary>Gets the tabs that belong to the group.</summary>
    internal IEnumerable<RibbonTab> Tabs => _tabs ??= new(this);

    /// <summary>Gets the first tab of the group that is visible; null when there is none.</summary>
    internal RibbonTab FirstVisibleTab
    {
        get
        {
            foreach (var tab in Tabs)
            {
                if (tab.Visibility == Visibility.Visible)
                {
                    return tab;
                }
            }

            return null;
        }
    }

    /// <summary>Gets or sets the sum of the desired widths of the headers of the tabs of the group.</summary>
    internal double TabsDesiredWidth { get; set; }

    /// <summary>Gets or sets the width the group needs to show its whole header.</summary>
    internal double IdealDesiredWidth { get; set; }

    /// <summary>
    /// Gets or sets the padding each tab header of the group needs more, so that the header of the group shows in full: the ideal width less the width of the
    /// tab headers, shared by the visible tabs of the group.
    /// </summary>
    internal double DesiredExtraPaddingPerTab { get; set; }

    /// <summary>Gets or sets the width the group was arranged with.</summary>
    internal double ArrangeWidth { get; set; }

    /// <summary>Gets or sets the horizontal position the group was arranged at.</summary>
    internal double ArrangeX { get; set; }

    /// <summary>Gets the first visual child of the group, which shows the header.</summary>
    private FrameworkElement VisualChild => VisualChildrenCount == 0 ? null : GetVisualChild(0) as FrameworkElement;

    /// <summary>Gives the tabs of the group to the group and takes the header from the item the group presents, which the items control calls to prepare the group.</summary>
    /// <param name="item">The item the group presents.</param>
    /// <param name="itemTemplate">The item template of the items control.</param>
    /// <param name="itemTemplateSelector">The item template selector of the items control.</param>
    /// <param name="itemStringFormat">The item string format of the items control.</param>
    internal void PrepareTabGroupHeader(object item, DataTemplate itemTemplate, DataTemplateSelector itemTemplateSelector, string itemStringFormat)
    {
        UpdateTabs(false);
        if (ReferenceEquals(item, this))
        {
            return;
        }

        // Copy the header and what shows it from the items control.
        if (PropertyHelper.IsDefaultValue(this, HeaderProperty))
        {
            Header = item;
        }

        if (itemTemplate is not null)
        {
            SetValue(HeaderTemplateProperty, itemTemplate);
        }

        if (itemTemplateSelector is not null)
        {
            SetValue(HeaderTemplateSelectorProperty, itemTemplateSelector);
        }

        if (itemStringFormat is null)
        {
            return;
        }

        SetValue(HeaderStringFormatProperty, itemStringFormat);
    }

    /// <summary>Gives the group to its tabs again, which the items control calls once the groups are generated and have their ribbon.</summary>
    internal void RefreshTabs() => UpdateTabs(false);

    /// <summary>Takes the group off its tabs, which the items control calls when it clears the group.</summary>
    internal void ClearTabGroupHeader() => UpdateTabs(true);

    /// <summary>Creates the automation peer of the group.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextualTabGroupAutomationPeer(this);

    /// <summary>Captures the mouse for a click, and maximizes or restores the ribbon window for a double click.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 || e.ChangedButton == MouseButton.Right)
        {
            _ = CaptureMouse();

            // Capturing may have changed the state, so check it again: the button is released when it is no longer pressed.
            if (IsMouseCaptured && e.ButtonState != MouseButtonState.Pressed)
            {
                ReleaseMouseCapture();
            }

            e.Handled = true;
        }
        else if (e.ClickCount == DoubleClickCount && e.ChangedButton == MouseButton.Left && Window.GetWindow(this) is RibbonWindow ribbonWindow
            && (TryExecute(SystemCommands.MaximizeWindowCommand, ribbonWindow) || TryExecute(SystemCommands.RestoreWindowCommand, ribbonWindow)))
        {
            // A double click maximizes the window, or restores it.
            e.Handled = true;
        }

        base.OnMouseDown(e);
    }

    /// <summary>Releases the mouse, selects the first tab of the group for a click, and shows the system menu of the ribbon window for a right click.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
            if (IsMouseOver)
            {
                HandleClick(e);
            }
        }

        base.OnMouseUp(e);
    }

    /// <summary>Moves the header between the logical children and gives the group to the tabs of the header.</summary>
    /// <param name="oldHeader">The old header.</param>
    /// <param name="newHeader">The new header.</param>
    protected virtual void OnHeaderChanged(object oldHeader, object newHeader)
    {
        RemoveLogicalChild(oldHeader);
        AddLogicalChild(newHeader);
        UpdateTabs(false);
    }

    /// <summary>Tells the group its header changed.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((RibbonContextualTabGroup)d).OnHeaderChanged(e.OldValue, e.NewValue);

    /// <summary>Coerces the visibility: a group is never hidden, only collapsed.</summary>
    /// <param name="d">The group.</param>
    /// <param name="baseValue">The visibility that was set.</param>
    /// <returns>The visibility; hidden becomes collapsed.</returns>
    private static object CoerceVisibility(DependencyObject d, object baseValue) => (Visibility)baseValue == Visibility.Hidden ? Visibility.Collapsed : baseValue;

    /// <summary>Makes the tabs of the group follow its visibility.</summary>
    /// <param name="sender">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((RibbonContextualTabGroup)sender).CoerceTabsVisibility();

    /// <summary>Executes a system command on a window when it can be executed.</summary>
    /// <param name="command">The command.</param>
    /// <param name="window">The window.</param>
    /// <returns>Whether the command was executed.</returns>
    private static bool TryExecute(RoutedCommand command, RibbonWindow window)
    {
        if (!command.CanExecute(null, window))
        {
            return false;
        }

        command.Execute(null, window);
        return true;
    }

    /// <summary>Acts on a button that was released over the group: the left button selects the first tab, the right button shows the system menu.</summary>
    /// <param name="e">The event data.</param>
    private void HandleClick(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && Ribbon is { } ribbon)
        {
            // Select the first tab of the group.
            ribbon.NotifyMouseClickedOnContextualTabGroup(this);
            e.Handled = true;
        }
        else if (e.ChangedButton == MouseButton.Right && Window.GetWindow(this) is RibbonWindow ribbonWindow && TryExecute(SystemCommands.ShowSystemMenuCommand, ribbonWindow))
        {
            e.Handled = true;
        }
    }

    /// <summary>Gives the group to the tabs whose contextual tab group header is the header of the group, or takes it from them.</summary>
    /// <param name="clear">Whether to take the group from the tabs.</param>
    private void UpdateTabs(bool clear)
    {
        if (Ribbon is not { } ribbon)
        {
            return;
        }

        for (var i = 0; i < ribbon.Items.Count; i++)
        {
            if (ribbon.ItemContainerGenerator.ContainerFromIndex(i) is not RibbonTab { IsContextualTab: true } tab || !Equals(tab.ContextualTabGroupHeader, Header))
            {
                continue;
            }

            if (clear)
            {
                tab.CoerceValue(VisibilityProperty);
                tab.ContextualTabGroup = null;
            }
            else if (tab.ContextualTabGroup is null)
            {
                tab.ContextualTabGroup = this;
                tab.CoerceValue(VisibilityProperty);
            }
        }
    }

    /// <summary>Coerces the visibility of the tabs of the group, which shows them only while the group is visible.</summary>
    private void CoerceTabsVisibility()
    {
        foreach (var tab in Tabs)
        {
            tab.CoerceValue(VisibilityProperty);
        }
    }

    /// <summary>The tabs of a group: the contextual tabs of its ribbon that were given the group.</summary>
    private sealed class TabsEnumerable : IEnumerable<RibbonTab>
    {
        /// <summary>The group.</summary>
        private readonly RibbonContextualTabGroup _group;

        /// <summary>Initializes a new instance of the <see cref="TabsEnumerable"/> class.</summary>
        /// <param name="group">The group.</param>
        internal TabsEnumerable(RibbonContextualTabGroup group) => _group = group;

        /// <summary>Gets an enumerator over the tabs, which are found when it is asked for them.</summary>
        /// <returns>The enumerator.</returns>
        public IEnumerator<RibbonTab> GetEnumerator()
        {
            if (_group.Ribbon is not { } ribbon)
            {
                yield break;
            }

            var itemCount = ribbon.Items.Count;
            for (var i = 0; i < itemCount; i++)
            {
                if (ribbon.ItemContainerGenerator.ContainerFromIndex(i) is RibbonTab { IsContextualTab: true } tab && ReferenceEquals(_group, tab.ContextualTabGroup))
                {
                    yield return tab;
                }
            }
        }

        /// <summary>Gets an enumerator over the tabs.</summary>
        /// <returns>The enumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
