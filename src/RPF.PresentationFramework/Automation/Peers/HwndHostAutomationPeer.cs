// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/HwndHostAutomationPeer.cs.
using System.Windows.Interop;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes an <see cref="HwndHost"/> to automation clients as a pane that contains the hosted window.</summary>
internal sealed class HwndHostAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The provider of the hosted window that was handed out last.</summary>
    private InteropAutomationProvider? _interopProvider;

    /// <summary>The handle of the window that <see cref="_interopProvider"/> stands for.</summary>
    private nint _interopHandle;

    /// <summary>Initializes a new instance of the <see cref="HwndHostAutomationPeer"/> class.</summary>
    /// <param name="owner">The host.</param>
    internal HwndHostAutomationPeer(HwndHost owner)
        : base(owner) => IsInteropPeer = true;

    /// <inheritdoc/>
    protected override bool IsHwndHost => true;

    /// <inheritdoc/>
    internal override InteropAutomationProvider? GetInteropChild()
    {
        var handle = ((HwndHost)Owner).Handle;
        if (handle == 0)
        {
            return null;
        }

        if (_interopProvider is null || _interopHandle != handle)
        {
            _interopProvider = new(new(handle), this);
            _interopHandle = handle;
        }

        return _interopProvider;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(HwndHost);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;
}
