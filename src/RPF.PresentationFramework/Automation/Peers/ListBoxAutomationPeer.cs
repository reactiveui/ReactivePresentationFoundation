// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ListBox"/> to automation clients.</summary>
public class ListBoxAutomationPeer : SelectorAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ListBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The list box.</param>
    public ListBoxAutomationPeer(ListBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override bool CanSelectMultiple => ((ListBox)Owner).SelectionMode != SelectionMode.Single;

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => new ListBoxItemAutomationPeer(item, this);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ListBox);
}
