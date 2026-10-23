// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TabItem"/> container to automation clients.</summary>
internal sealed class TabItemContainerAutomationPeer : FrameworkElementAutomationPeer, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="TabItemContainerAutomationPeer"/> class.</summary>
    /// <param name="owner">The tab item.</param>
    internal TabItemContainerAutomationPeer(TabItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public bool IsSelected => ((TabItem)Owner).IsSelected;

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer => (ResolveParent() is { } parent ? ProviderFromPeer(parent) : null)!;

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.SelectionItem ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public void Select() => SetSelected(true);

    /// <inheritdoc/>
    public void AddToSelection() => Select();

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
        if (!IsSelected)
        {
            return;
        }

        throw new InvalidOperationException("A tab item cannot be unselected directly.");
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TabItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((TabItem)Owner).Header);

    /// <summary>Selects the tab for a client.</summary>
    /// <param name="selected">The requested state.</param>
    private void SetSelected(bool selected)
    {
        if (IsEnabled())
        {
            ((TabItem)Owner).IsSelected = selected;
            return;
        }

        throw new ElementNotEnabledException();
    }
}
