// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Slider"/> to automation clients.</summary>
public class SliderAutomationPeer : RangeBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="SliderAutomationPeer"/> class.</summary>
    /// <param name="owner">The slider.</param>
    public SliderAutomationPeer(Slider owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Slider);

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => ((Slider)Owner).Orientation == Orientation.Horizontal ? AutomationOrientation.Horizontal : AutomationOrientation.Vertical;
}
