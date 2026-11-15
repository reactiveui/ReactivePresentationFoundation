// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon tab.</summary>
[SuppressMessage("Design", "SST2305", Justification = "WPF declares these collection properties with public setters.")]
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public partial class RibbonTab : HeaderedItemsControl
{
    /// <summary>Identifies the contextual tab group header dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupHeaderProperty = DependencyProperty.Register(nameof(ContextualTabGroupHeader), typeof(object), typeof(RibbonTab));

    /// <summary>Identifies the contextual tab group dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupProperty;

    /// <summary>Identifies the group size reduction order dependency property.</summary>
    public static readonly DependencyProperty GroupSizeReductionOrderProperty =
        DependencyProperty.Register(nameof(GroupSizeReductionOrder), typeof(StringCollection), typeof(RibbonTab));

    /// <summary>Identifies the header style dependency property.</summary>
    public static readonly DependencyProperty HeaderStyleProperty = DependencyProperty.Register(nameof(HeaderStyle), typeof(Style), typeof(RibbonTab));

    /// <summary>Identifies the is selected dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(RibbonTab));

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.Register(nameof(KeyTip), typeof(string), typeof(RibbonTab));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the tab header left dependency property.</summary>
    public static readonly DependencyProperty TabHeaderLeftProperty;

    /// <summary>Identifies the tab header right dependency property.</summary>
    public static readonly DependencyProperty TabHeaderRightProperty;

    /// <summary>Stores the key that writes the contextual tab group dependency property.</summary>
    private static readonly DependencyPropertyKey ContextualTabGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ContextualTabGroup), typeof(RibbonContextualTabGroup), typeof(RibbonTab), new(default(RibbonContextualTabGroup)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey = DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonTab), new(default(Ribbon)));

    /// <summary>Stores the key that writes the tab header left dependency property.</summary>
    private static readonly DependencyPropertyKey TabHeaderLeftPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(TabHeaderLeft), typeof(double), typeof(RibbonTab), new(default(double)));

    /// <summary>Stores the key that writes the tab header right dependency property.</summary>
    private static readonly DependencyPropertyKey TabHeaderRightPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(TabHeaderRight), typeof(double), typeof(RibbonTab), new(default(double)));

    /// <summary>Initializes static members of the <see cref="RibbonTab"/> class.</summary>
    static RibbonTab()
    {
        ContextualTabGroupProperty = ContextualTabGroupPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
        TabHeaderLeftProperty = TabHeaderLeftPropertyKey.DependencyProperty;
        TabHeaderRightProperty = TabHeaderRightPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the contextual tab group.</summary>
    public RibbonContextualTabGroup ContextualTabGroup
    {
        get => (RibbonContextualTabGroup)GetValue(ContextualTabGroupProperty);
    }

    /// <summary>Gets or sets the contextual tab group header.</summary>
    public object ContextualTabGroupHeader
    {
        get => GetValue(ContextualTabGroupHeaderProperty);
        set => SetValue(ContextualTabGroupHeaderProperty, value);
    }

    /// <summary>Gets or sets the group size reduction order.</summary>
    public StringCollection GroupSizeReductionOrder
    {
        get => (StringCollection)GetValue(GroupSizeReductionOrderProperty);
        set => SetValue(GroupSizeReductionOrderProperty, value);
    }

    /// <summary>Gets or sets the header style.</summary>
    public Style HeaderStyle
    {
        get => (Style)GetValue(HeaderStyleProperty);
        set => SetValue(HeaderStyleProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is selected applies.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets or sets the key tip.</summary>
    public string KeyTip
    {
        get => (string)GetValue(KeyTipProperty);
        set => SetValue(KeyTipProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets the tab header left.</summary>
    public double TabHeaderLeft
    {
        get => (double)GetValue(TabHeaderLeftProperty);
    }

    /// <summary>Gets the tab header right.</summary>
    public double TabHeaderRight
    {
        get => (double)GetValue(TabHeaderRightProperty);
    }

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) => throw new NotSupportedException("RibbonTab.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonTab.OnKeyTipAccessed is not implemented by RPF yet.");

    /// <summary>Responds to the selected notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnSelected(RoutedEventArgs e) => throw new NotSupportedException("RibbonTab.OnSelected is not implemented by RPF yet.");

    /// <summary>Responds to the unselected notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnUnselected(RoutedEventArgs e) => throw new NotSupportedException("RibbonTab.OnUnselected is not implemented by RPF yet.");
}
