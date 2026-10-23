// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="StatusBar"/> to automation clients.</summary>
public class StatusBarAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="StatusBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The status bar.</param>
    public StatusBarAutomationPeer(StatusBar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.StatusBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(StatusBar);
}
