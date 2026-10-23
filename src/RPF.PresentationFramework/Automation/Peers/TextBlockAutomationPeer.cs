// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TextBlock"/> to automation clients.</summary>
public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="TextBlockAutomationPeer"/> class.</summary>
    /// <param name="owner">The text block.</param>
    public TextBlockAutomationPeer(TextBlock owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TextBlock);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((TextBlock)Owner).Text;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => ResolveParent() is not FrameworkElementAutomationPeer { NameIsContentText: true };
}
