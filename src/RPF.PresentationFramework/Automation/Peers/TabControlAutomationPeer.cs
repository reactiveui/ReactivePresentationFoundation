// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TabControl"/> to automation clients.</summary>
public class TabControlAutomationPeer : SelectorAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="TabControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The tab control.</param>
    public TabControlAutomationPeer(TabControl owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override bool IsSelectionRequired => true;

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => new TabItemAutomationPeer(item, this);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TabControl);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() =>
        ((TabControl)Owner).TabStripPlacement is Dock.Top or Dock.Bottom ? AutomationOrientation.Horizontal : AutomationOrientation.Vertical;
}
