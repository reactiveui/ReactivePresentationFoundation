// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/HwndHostAutomationPeer.cs.
using System.Windows.Interop;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes an <see cref="HwndHost"/> to automation clients as a pane that contains the hosted window.</summary>
internal sealed class HwndHostAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="HwndHostAutomationPeer"/> class.</summary>
    /// <param name="owner">The host.</param>
    internal HwndHostAutomationPeer(HwndHost owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override bool IsHwndHost => true;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(HwndHost);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

    /// <inheritdoc/>
    protected override HostedWindowWrapper? GetHostRawElementProviderCore() =>
        OperatingSystem.IsWindows() && ((HwndHost)Owner).Handle is var handle && handle != 0 ? new(handle) : null;
}
