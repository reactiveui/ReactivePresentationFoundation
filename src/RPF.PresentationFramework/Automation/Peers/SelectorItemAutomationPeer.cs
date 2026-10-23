// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a selectable list or combo box item container to automation clients.</summary>
internal sealed class SelectorItemAutomationPeer : FrameworkElementAutomationPeer, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="SelectorItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The item container.</param>
    internal SelectorItemAutomationPeer(ListBoxItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public bool IsSelected => ((ListBoxItem)Owner).IsSelected;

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
    public void RemoveFromSelection() => SetSelected(false);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((ListBoxItem)Owner).Content);

    /// <summary>Selects or unselects the item for a client.</summary>
    /// <param name="selected">The requested state.</param>
    private void SetSelected(bool selected)
    {
        if (IsEnabled())
        {
            ((ListBoxItem)Owner).IsSelected = selected;
            return;
        }

        throw new ElementNotEnabledException();
    }
}
