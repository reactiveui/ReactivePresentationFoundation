// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon tab header data automation peer.</summary>
public class RibbonTabHeaderDataAutomationPeer : ItemAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTabHeaderDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The items control peer.</param>
    public RibbonTabHeaderDataAutomationPeer(object item, RibbonTabHeaderItemsControlAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets the automation control type core.</summary>
    /// <returns>The automation control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        throw new NotSupportedException("RibbonTabHeaderDataAutomationPeer.GetAutomationControlTypeCore is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonTabHeader";
}
