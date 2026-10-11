// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonSeparator.cs.
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>A separator between the controls of a ribbon or the items of a ribbon menu, which may carry a label.</summary>
public partial class RibbonSeparator : Separator
{
    /// <summary>Identifies the <see cref="Label"/> dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = RibbonControlService.LabelProperty.AddOwner(typeof(RibbonSeparator));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonSeparator));

    /// <summary>Initializes static members of the <see cref="RibbonSeparator"/> class: the separator has a default style of its own.</summary>
    static RibbonSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RibbonSeparator), new FrameworkPropertyMetadata(typeof(RibbonSeparator)));
        DefaultControlStyle.RegisterStyle(typeof(RibbonSeparator), CreateDefaultStyle());
    }

    /// <summary>Gets or sets the label of the separator.</summary>
    public string Label
    {
        get => RibbonControlService.GetLabel(this);
        set => RibbonControlService.SetLabel(this, value);
    }

    /// <summary>Gets the ribbon the separator belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <summary>Gets or sets the key of the default style, for the controls that restyle the separators they host.</summary>
    internal object DefaultStyleKeyInternal
    {
        get => DefaultStyleKey;
        set => DefaultStyleKey = value;
    }

    /// <summary>
    /// Takes the shared size scope from the new visual parent. A separator in a ribbon menu is a logical child of the menu, but
    /// the scope that lines up the columns of the menu items is set on the items presenter of the menu, which only the visual
    /// tree leads to; inherited properties follow the logical tree and would miss it.
    /// </summary>
    /// <param name="oldParent">The previous visual parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        var scopeProperty = DefinitionBase.PrivateSharedSizeScopeProperty;
        if (VisualTreeHelper.GetParent(this) is not { } newParent)
        {
            BindingOperations.ClearBinding(this, scopeProperty);
            return;
        }

        var binding = new Binding { Path = new(scopeProperty), Mode = BindingMode.OneWay, Source = newParent };
        _ = BindingOperations.SetBinding(this, scopeProperty, binding);
    }

    /// <summary>Creates the automation peer of the separator.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonSeparatorAutomationPeer(this);
}
