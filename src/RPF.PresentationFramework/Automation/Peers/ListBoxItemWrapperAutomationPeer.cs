// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ListBoxItem"/> to automation clients.</summary>
public class ListBoxItemWrapperAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ListBoxItemWrapperAutomationPeer"/> class.</summary>
    /// <param name="owner">The list box item.</param>
    public ListBoxItemWrapperAutomationPeer(ListBoxItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ListBoxItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((ListBoxItem)Owner).Content);
}
