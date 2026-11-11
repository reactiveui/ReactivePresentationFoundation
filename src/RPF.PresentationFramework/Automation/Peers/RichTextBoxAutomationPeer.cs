// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="RichTextBox"/> to automation clients.</summary>
public class RichTextBoxAutomationPeer : TextAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RichTextBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The rich text box.</param>
    public RichTextBoxAutomationPeer(RichTextBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Text ? null : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RichTextBox);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        return children ?? [];
    }
}
