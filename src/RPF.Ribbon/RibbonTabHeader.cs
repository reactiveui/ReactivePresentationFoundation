// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon tab header.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonTabHeader : ContentControl
{
    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.Register(nameof(CheckedBorderBrush), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the contextual tab group dependency property.</summary>
    public static readonly DependencyProperty ContextualTabGroupProperty;

    /// <summary>Identifies the focused background dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.Register(nameof(FocusedBackground), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the focused border brush dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.Register(nameof(FocusedBorderBrush), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the is contextual tab dependency property.</summary>
    public static readonly DependencyProperty IsContextualTabProperty;

    /// <summary>Identifies the is ribbon tab selected dependency property.</summary>
    public static readonly DependencyProperty IsRibbonTabSelectedProperty;

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush), typeof(RibbonTabHeader));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the contextual tab group dependency property.</summary>
    private static readonly DependencyPropertyKey ContextualTabGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(ContextualTabGroup), typeof(RibbonContextualTabGroup), typeof(RibbonTabHeader), new(default(RibbonContextualTabGroup)));

    /// <summary>Stores the key that writes the is contextual tab dependency property.</summary>
    private static readonly DependencyPropertyKey IsContextualTabPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsContextualTab), typeof(bool), typeof(RibbonTabHeader), new(default(bool)));

    /// <summary>Stores the key that writes the is ribbon tab selected dependency property.</summary>
    private static readonly DependencyPropertyKey IsRibbonTabSelectedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsRibbonTabSelected), typeof(bool), typeof(RibbonTabHeader), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonTabHeader), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonTabHeader"/> class.</summary>
    static RibbonTabHeader()
    {
        ContextualTabGroupProperty = ContextualTabGroupPropertyKey.DependencyProperty;
        IsContextualTabProperty = IsContextualTabPropertyKey.DependencyProperty;
        IsRibbonTabSelectedProperty = IsRibbonTabSelectedPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets the checked background.</summary>
    public Brush CheckedBackground
    {
        get => (Brush)GetValue(CheckedBackgroundProperty);
        set => SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the checked border brush.</summary>
    public Brush CheckedBorderBrush
    {
        get => (Brush)GetValue(CheckedBorderBrushProperty);
        set => SetValue(CheckedBorderBrushProperty, value);
    }

    /// <summary>Gets the contextual tab group.</summary>
    public RibbonContextualTabGroup ContextualTabGroup
    {
        get => (RibbonContextualTabGroup)GetValue(ContextualTabGroupProperty);
    }

    /// <summary>Gets or sets the focused background.</summary>
    public Brush FocusedBackground
    {
        get => (Brush)GetValue(FocusedBackgroundProperty);
        set => SetValue(FocusedBackgroundProperty, value);
    }

    /// <summary>Gets or sets the focused border brush.</summary>
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Gets a value indicating whether is contextual tab applies.</summary>
    public bool IsContextualTab
    {
        get => (bool)GetValue(IsContextualTabProperty);
    }

    /// <summary>Gets a value indicating whether is ribbon tab selected applies.</summary>
    public bool IsRibbonTabSelected
    {
        get => (bool)GetValue(IsRibbonTabSelectedProperty);
    }

    /// <summary>Gets or sets the mouse over background.</summary>
    public Brush MouseOverBackground
    {
        get => (Brush)GetValue(MouseOverBackgroundProperty);
        set => SetValue(MouseOverBackgroundProperty, value);
    }

    /// <summary>Gets or sets the mouse over border brush.</summary>
    public Brush MouseOverBorderBrush
    {
        get => (Brush)GetValue(MouseOverBorderBrushProperty);
        set => SetValue(MouseOverBorderBrushProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) => throw new NotSupportedException("RibbonTabHeader.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonTabHeaderAutomationPeer(this);

    /// <summary>Responds to the key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnKeyTipAccessed(KeyTipAccessedEventArgs e) => throw new NotSupportedException("RibbonTabHeader.OnKeyTipAccessed is not implemented by RPF yet.");
}
