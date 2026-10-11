// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Hyperlink"/> to automation clients.</summary>
public class HyperlinkAutomationPeer : TextElementAutomationPeer, IInvokeProvider
{
    /// <summary>Initializes a new instance of the <see cref="HyperlinkAutomationPeer"/> class.</summary>
    /// <param name="owner">The hyperlink.</param>
    public HyperlinkAutomationPeer(Hyperlink owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        ((Hyperlink)Owner).DoClick();
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Hyperlink;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Hyperlink);

    /// <inheritdoc/>
    protected override string GetNameCore() => AutomationProperties.GetName(Owner) is { Length: > 0 } name ? name : new TextRange(((Hyperlink)Owner).ContentStart, ((Hyperlink)Owner).ContentEnd).Text;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;
}
