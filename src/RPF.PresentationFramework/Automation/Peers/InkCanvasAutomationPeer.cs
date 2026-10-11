// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes <see cref="InkCanvas"/> types to UI Automation.</summary>
public class InkCanvasAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="InkCanvasAutomationPeer"/> class.</summary>
    /// <param name="owner">The <see cref="InkCanvas"/> to associate with this peer.</param>
    public InkCanvasAutomationPeer(InkCanvas owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(InkCanvas);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;
}
