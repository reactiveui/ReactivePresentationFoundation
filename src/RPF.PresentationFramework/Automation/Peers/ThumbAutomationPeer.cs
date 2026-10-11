// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Thumb"/> to automation clients.</summary>
public class ThumbAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ThumbAutomationPeer"/> class.</summary>
    /// <param name="owner">The thumb.</param>
    public ThumbAutomationPeer(Thumb owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Thumb;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Thumb);

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
