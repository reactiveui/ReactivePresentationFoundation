// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon application menu.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonApplicationMenu : RibbonMenuButton
{
    /// <summary>Identifies the auxiliary pane content dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContent), typeof(object), typeof(RibbonApplicationMenu));

    /// <summary>Identifies the auxiliary pane content template dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContentTemplate), typeof(DataTemplate), typeof(RibbonApplicationMenu));

    /// <summary>Identifies the auxiliary pane content template selector dependency property.</summary>
    public static readonly DependencyProperty AuxiliaryPaneContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(AuxiliaryPaneContentTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonApplicationMenu));

    /// <summary>Identifies the footer pane content dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentProperty = DependencyProperty.Register(nameof(FooterPaneContent), typeof(object), typeof(RibbonApplicationMenu));

    /// <summary>Identifies the footer pane content template dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentTemplateProperty =
        DependencyProperty.Register(nameof(FooterPaneContentTemplate), typeof(DataTemplate), typeof(RibbonApplicationMenu));

    /// <summary>Identifies the footer pane content template selector dependency property.</summary>
    public static readonly DependencyProperty FooterPaneContentTemplateSelectorProperty =
        DependencyProperty.Register(nameof(FooterPaneContentTemplateSelector), typeof(DataTemplateSelector), typeof(RibbonApplicationMenu));

    /// <summary>Gets or sets the auxiliary pane content.</summary>
    public object AuxiliaryPaneContent
    {
        get => GetValue(AuxiliaryPaneContentProperty);
        set => SetValue(AuxiliaryPaneContentProperty, value);
    }

    /// <summary>Gets or sets the auxiliary pane content template.</summary>
    public DataTemplate AuxiliaryPaneContentTemplate
    {
        get => (DataTemplate)GetValue(AuxiliaryPaneContentTemplateProperty);
        set => SetValue(AuxiliaryPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the auxiliary pane content template selector.</summary>
    public DataTemplateSelector AuxiliaryPaneContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(AuxiliaryPaneContentTemplateSelectorProperty);
        set => SetValue(AuxiliaryPaneContentTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the footer pane content.</summary>
    public object FooterPaneContent
    {
        get => GetValue(FooterPaneContentProperty);
        set => SetValue(FooterPaneContentProperty, value);
    }

    /// <summary>Gets or sets the footer pane content template.</summary>
    public DataTemplate FooterPaneContentTemplate
    {
        get => (DataTemplate)GetValue(FooterPaneContentTemplateProperty);
        set => SetValue(FooterPaneContentTemplateProperty, value);
    }

    /// <summary>Gets or sets the footer pane content template selector.</summary>
    public DataTemplateSelector FooterPaneContentTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(FooterPaneContentTemplateSelectorProperty);
        set => SetValue(FooterPaneContentTemplateSelectorProperty, value);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonApplicationMenuAutomationPeer(this);
}
