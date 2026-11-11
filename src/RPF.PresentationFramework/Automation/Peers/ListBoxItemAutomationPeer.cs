// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>
/// Exposes a data item of a <see cref="ListBox"/> or <see cref="ComboBox"/> to automation clients.
/// <see cref="IScrollItemProvider.ScrollIntoView"/> brings the item's container into view through
/// <see cref="FrameworkElement.BringIntoView()"/> because <see cref="ListBox"/> has no ScrollIntoView in RPF.
/// </summary>
public class ListBoxItemAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="ListBoxItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item.</param>
    /// <param name="selectorAutomationPeer">The peer of the selector that owns the item.</param>
    public ListBoxItemAutomationPeer(object owner, SelectorAutomationPeer selectorAutomationPeer)
        : base(owner, selectorAutomationPeer)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.ScrollItem ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => base.RealizeCore();

    /// <inheritdoc/>
    internal override void RealizeCore()
    {
        if (ItemsControlAutomationPeer is ComboBoxAutomationPeer combo)
        {
            ((IExpandCollapseProvider)combo).Expand();
        }

        base.RealizeCore();
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ListBoxItem);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
}
