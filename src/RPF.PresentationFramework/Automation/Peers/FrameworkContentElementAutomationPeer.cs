// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FrameworkContentElement"/> to automation clients.</summary>
public class FrameworkContentElementAutomationPeer : ContentElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="FrameworkContentElementAutomationPeer"/> class.</summary>
    /// <param name="owner">The framework content element.</param>
    public FrameworkContentElementAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => AutomationProperties.GetAutomationId(Owner);

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => AutomationProperties.GetHelpText(Owner);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => AutomationProperties.GetLabeledBy(Owner) is { } label ? UIElementAutomationPeer.CreatePeerForElement(label) : null;
}
