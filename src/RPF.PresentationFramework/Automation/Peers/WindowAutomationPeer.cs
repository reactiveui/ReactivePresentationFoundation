// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Window"/> to automation clients.</summary>
public class WindowAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="WindowAutomationPeer"/> class.</summary>
    /// <param name="owner">The window.</param>
    public WindowAutomationPeer(Window owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Window);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((Window)Owner).Title;

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => base.IsOffscreenCore() || !((Window)Owner).IsVisible;
}
