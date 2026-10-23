// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="StatusBarItem"/> to automation clients.</summary>
public class StatusBarItemAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="StatusBarItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The status bar item.</param>
    public StatusBarItemAutomationPeer(StatusBarItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(StatusBarItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((StatusBarItem)Owner).Content);
}
