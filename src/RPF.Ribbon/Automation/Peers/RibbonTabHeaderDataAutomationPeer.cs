// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTabHeaderDataAutomationPeer.cs.
namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the item of a <see cref="System.Windows.Controls.Ribbon.RibbonTabHeader"/> to UI Automation.</summary>
public class RibbonTabHeaderDataAutomationPeer : ItemAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The peer of the tab header items control.</param>
    public RibbonTabHeaderDataAutomationPeer(object item, RibbonTabHeaderItemsControlAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets the pattern of the item, which has none.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>Null.</returns>
    public override object GetPattern(PatternInterface patternInterface) => null;

    /// <summary>Gets the control type of the item: a header.</summary>
    /// <returns>The header control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <summary>Says the item is no content element: a header is not.</summary>
    /// <returns>False.</returns>
    protected override bool IsContentElementCore() => false;

    /// <summary>Gets the class name of the tab header.</summary>
    /// <returns>The class name of the peer of the tab header; an empty string while there is none.</returns>
    protected override string GetClassNameCore() => GetWrapperPeer()?.GetClassName() ?? string.Empty;
}
