// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TextBlock"/> to automation clients.</summary>
public class TextBlockAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The adaptor that exposes the text of the text block, created when it is first asked for.</summary>
    private FlowTextAdaptor? _textPattern;

    /// <summary>Initializes a new instance of the <see cref="TextBlockAutomationPeer"/> class.</summary>
    /// <param name="owner">The text block.</param>
    public TextBlockAutomationPeer(TextBlock owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Text ? _textPattern ??= new(this, new TextBlockTextSurface((TextBlock)Owner)) : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TextBlock);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((TextBlock)Owner).Text;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => ResolveParent() is not FrameworkElementAutomationPeer { NameIsContentText: true };
}
