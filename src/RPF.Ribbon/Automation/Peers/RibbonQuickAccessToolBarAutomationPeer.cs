// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon quick access tool bar automation peer.</summary>
public class RibbonQuickAccessToolBarAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonQuickAccessToolBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonQuickAccessToolBarAutomationPeer(RibbonQuickAccessToolBar owner)
        : base(owner)
    {
    }

    /// <summary>Gets the expand collapse state.</summary>
    public ExpandCollapseState ExpandCollapseState { get; }

    /// <summary>Performs the collapse operation.</summary>
    public void Collapse() => throw new NotSupportedException("RibbonQuickAccessToolBarAutomationPeer.Collapse is not implemented by RPF yet.");

    /// <summary>Performs the expand operation.</summary>
    public void Expand() => throw new NotSupportedException("RibbonQuickAccessToolBarAutomationPeer.Expand is not implemented by RPF yet.");

    /// <summary>Performs the create item automation peer operation.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item automation peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        throw new NotSupportedException("RibbonQuickAccessToolBarAutomationPeer.CreateItemAutomationPeer is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonQuickAccessToolBar";
}
