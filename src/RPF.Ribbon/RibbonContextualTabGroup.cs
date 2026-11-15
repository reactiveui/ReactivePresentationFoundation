// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon contextual tab group.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonContextualTabGroup : Control
{
    /// <summary>Identifies the header dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(RibbonContextualTabGroup));

    /// <summary>Identifies the header string format dependency property.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(nameof(HeaderStringFormat), typeof(string), typeof(RibbonContextualTabGroup));

    /// <summary>Identifies the header template dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(RibbonContextualTabGroup));

    /// <summary>Identifies the header template selector dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonContextualTabGroup));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonContextualTabGroup), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonContextualTabGroup"/> class.</summary>
    static RibbonContextualTabGroup()
    {
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets the header.</summary>
    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Gets or sets the header string format.</summary>
    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }

    /// <summary>Gets or sets the header template.</summary>
    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>Gets or sets the header template selector.</summary>
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the width the headers of the tabs of the group take. Its owner is not ported yet; the panel of the tab headers keeps it.</summary>
    internal double TabsDesiredWidth { get; set; }

    /// <summary>Gets or sets the padding per tab header the group still wants to reach its ideal width. Its owner is not ported yet; the panel of the tab headers keeps it.</summary>
    internal double DesiredExtraPaddingPerTab { get; set; }

    /// <summary>Gets or sets the width the group wants for its header. Its owner is not ported yet.</summary>
    internal double IdealDesiredWidth { get; set; }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextualTabGroupAutomationPeer(this);

    /// <summary>Responds to the header changed notification.</summary>
    /// <param name="oldHeader">The old header.</param>
    /// <param name="newHeader">The new header.</param>
    protected virtual void OnHeaderChanged(object oldHeader, object newHeader) =>
        throw new NotSupportedException("RibbonContextualTabGroup.OnHeaderChanged is not implemented by RPF yet.");
}
