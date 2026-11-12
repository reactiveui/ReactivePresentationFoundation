// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon split button automation peer.</summary>
public class RibbonSplitButtonAutomationPeer : RibbonMenuButtonAutomationPeer, IInvokeProvider, IToggleProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonSplitButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonSplitButtonAutomationPeer(RibbonSplitButton owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    void IInvokeProvider.Invoke() => throw new NotSupportedException("RibbonSplitButtonAutomationPeer.Invoke is not implemented by RPF yet.");

    /// <inheritdoc/>
    ToggleState IToggleProvider.ToggleState
    {
        get => throw new NotSupportedException("RibbonSplitButtonAutomationPeer.ToggleState is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void IToggleProvider.Toggle() => throw new NotSupportedException("RibbonSplitButtonAutomationPeer.Toggle is not implemented by RPF yet.");
}
