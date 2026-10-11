// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FrameworkElement"/> to automation clients.</summary>
public class FrameworkElementAutomationPeer : UIElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="FrameworkElementAutomationPeer"/> class.</summary>
    /// <param name="owner">The element this peer describes.</param>
    public FrameworkElementAutomationPeer(FrameworkElement owner)
        : base(owner)
    {
    }

    /// <summary>Gets a value indicating whether the peer's name is the text of its content, so a text child would only repeat that name.</summary>
    internal virtual bool NameIsContentText => false;

    /// <inheritdoc/>
    protected override string GetAutomationIdCore()
    {
        if (base.GetAutomationIdCore() is { Length: > 0 } id)
        {
            return id;
        }

        return Owner.Uid is { Length: > 0 } uid ? uid : ((FrameworkElement)Owner).Name ?? string.Empty;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return helpText.Length > 0 ? helpText : ToolTipText((FrameworkElement)Owner);
    }

    /// <summary>Gets the text of the tool tip of an element.</summary>
    /// <param name="owner">The element.</param>
    /// <returns>The tool tip text, or an empty string.</returns>
    private static string ToolTipText(FrameworkElement owner)
    {
        return owner.ToolTip switch
        {
            string { Length: > 0 } text => text,
            ContentControl tip => AutomationText.FromContent(tip.Content),
            FrameworkElement element => AutomationText.FromContent(element),
            _ => string.Empty,
        };
    }
}
