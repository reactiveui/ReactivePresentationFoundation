// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a data item of a <see cref="TabControl"/> to automation clients.</summary>
public class TabItemAutomationPeer : SelectorItemAutomationPeer, ISelectionItemProvider
{
    /// <summary>The character that marks the access key in a header.</summary>
    private const char AccessKeyMarker = '_';

    /// <summary>Initializes a new instance of the <see cref="TabItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item.</param>
    /// <param name="tabControlAutomationPeer">The peer of the tab control that owns the item.</param>
    public TabItemAutomationPeer(object owner, TabControlAutomationPeer tabControlAutomationPeer)
        : base(owner, tabControlAutomationPeer)
    {
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if (GetWrapper() is not TabItem { IsSelected: true })
        {
            return;
        }

        throw new InvalidOperationException("A tab item cannot be unselected directly.");
    }

    /// <inheritdoc/>
    internal override void RealizeCore() => ((ISelectionItemProvider)this).Select();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TabItem);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return name.Length > 0 && GetWrapper() is TabItem { Header: string } ? RemoveAccessKeyMarker(name) : name;
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // The selected tab's content lives under the tab control's content host rather than under the tab item.
        var children = base.GetChildrenCore();
        if (GetWrapper() is TabItem { IsSelected: true } && ItemsControlAutomationPeer.Owner is TabControl { SelectedContentPresenter: { } presenter })
        {
            children.AddRange(new FrameworkElementAutomationPeer(presenter).GetChildren());
        }

        return children;
    }

    /// <summary>Removes the access key marker from a header, keeping an escaped marker as a single character.</summary>
    /// <param name="text">The header text.</param>
    /// <returns>The text without the marker.</returns>
    private static string RemoveAccessKeyMarker(string text)
    {
        var builder = new StringBuilder(text.Length);
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == AccessKeyMarker)
            {
                index++;
            }

            if (index < text.Length)
            {
                _ = builder.Append(text[index]);
            }
        }

        return builder.ToString();
    }
}
