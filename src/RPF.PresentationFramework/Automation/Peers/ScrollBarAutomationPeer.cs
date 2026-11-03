// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ScrollBar"/> to automation clients.</summary>
public class ScrollBarAutomationPeer : RangeBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ScrollBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The scroll bar.</param>
    public ScrollBarAutomationPeer(ScrollBar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ScrollBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ScrollBar);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() =>
        ((ScrollBar)Owner).Orientation == Orientation.Horizontal ? AutomationOrientation.Horizontal : AutomationOrientation.Vertical;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
