// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes <see cref="InkPresenter"/> types to UI Automation.</summary>
public class InkPresenterAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="InkPresenterAutomationPeer"/> class.</summary>
    /// <param name="owner">The <see cref="InkPresenter"/> to associate with this peer.</param>
    public InkPresenterAutomationPeer(InkPresenter owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(InkPresenter);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;
}
