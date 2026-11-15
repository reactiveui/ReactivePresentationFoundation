// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonTabHeaderItemsControl.cs.
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>The items control that hosts the headers of the tabs of the ribbon, in a panel that scrolls them horizontally.</summary>
public partial class RibbonTabHeaderItemsControl : ItemsControl
{
    /// <summary>Initializes static members of the <see cref="RibbonTabHeaderItemsControl"/> class.</summary>
    static RibbonTabHeaderItemsControl()
    {
        var ownerType = typeof(RibbonTabHeaderItemsControl);
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new RibbonTabHeadersPanel() };
        itemsPanel.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(itemsPanel));
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderItemsControl"/> class.</summary>
    public RibbonTabHeaderItemsControl() => ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;

    /// <summary>Gets or sets the panel that hosts the headers.</summary>
    internal Panel InternalItemsHost { get; set; }

    /// <summary>Gets a value indicating whether the control scrolls on its own: its scroll viewer does not scroll with the keyboard.</summary>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Forgets the panel of the headers when it is not in the new template.</summary>
    public override void OnApplyTemplate()
    {
        // If a new template was just generated, a stale reference to the panel of the old one must go.
        if (InternalItemsHost is not null && !IsAncestorOf(InternalItemsHost))
        {
            InternalItemsHost = null;
        }

        base.OnApplyTemplate();
    }

    /// <summary>Scrolls the header at a position into view, once the headers are generated.</summary>
    /// <param name="index">The position.</param>
    /// <exception cref="ArgumentOutOfRangeException">The position is negative or not less than the number of items.</exception>
    internal void ScrollIntoView(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Items.Count);
        if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            _ = ScrollContainerIntoView(index);
        }
        else
        {
            // The items are not generated, so try again at a later time.
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (DispatcherOperationCallback)ScrollContainerIntoView, index);
        }
    }

    /// <summary>Creates a tab header as the container of an item.</summary>
    /// <returns>The tab header.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonTabHeader();

    /// <summary>Determines whether an item is its own container: a tab header is.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for a tab header.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonTabHeader;

    /// <summary>Prepares a tab header to show an item.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        (element as RibbonTabHeader)?.PrepareRibbonTabHeader();
    }

    /// <summary>Creates the automation peer of the control.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabHeaderItemsControlAutomationPeer(this);

    /// <summary>
    /// Prepares the headers again once they are generated. WPF prepares a header after its panel has it, so the header finds its tab then; RPF prepares
    /// it before the generator knows its position.
    /// </summary>
    /// <param name="sender">The generator.</param>
    /// <param name="e">The event data.</param>
    private void OnGeneratorStatusChanged(object sender, EventArgs e)
    {
        if (ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return;
        }

        for (var i = 0; i < Items.Count; i++)
        {
            (ItemContainerGenerator.ContainerFromIndex(i) as RibbonTabHeader)?.PrepareRibbonTabHeader();
        }
    }

    /// <summary>Scrolls the header at a position into view, and to an end of the headers when it is the first or the last displayed.</summary>
    /// <param name="arg">The position, boxed.</param>
    /// <returns>Null.</returns>
    private object ScrollContainerIntoView(object arg)
    {
        var index = (int)arg;
        if (ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement element)
        {
            return null;
        }

        element.BringIntoView();

        // If there is a margin on the header on the end, bringing it into view may not scroll to the end, so scroll to the end explicitly.
        if (InternalItemsHost is not IScrollInfo { ScrollOwner: { } scrollViewer } || RibbonControlService.GetRibbon(this) is not { } ribbon)
        {
            return null;
        }

        var displayIndex = ribbon.GetTabDisplayIndexForIndex(index);
        if (displayIndex == 0)
        {
            // The first header displayed scrolls to the left end.
            scrollViewer.ScrollToLeftEnd();
        }
        else if (ribbon.GetTabIndexForDisplayIndex(displayIndex + 1) < 0)
        {
            // The last header displayed scrolls to the right end.
            scrollViewer.ScrollToRightEnd();
        }

        return null;
    }
}
