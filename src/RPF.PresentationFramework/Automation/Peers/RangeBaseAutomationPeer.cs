// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the range-value behavior shared by sliders and progress bars.</summary>
public abstract class RangeBaseAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
{
    /// <summary>Initializes a new instance of the <see cref="RangeBaseAutomationPeer"/> class.</summary>
    /// <param name="owner">The range control.</param>
    protected RangeBaseAutomationPeer(RangeBase owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public virtual bool IsReadOnly => false;

    /// <inheritdoc/>
    public double LargeChange => ((RangeBase)Owner).LargeChange;

    /// <inheritdoc/>
    public double Maximum => ((RangeBase)Owner).Maximum;

    /// <inheritdoc/>
    public double Minimum => ((RangeBase)Owner).Minimum;

    /// <inheritdoc/>
    public double SmallChange => ((RangeBase)Owner).SmallChange;

    /// <inheritdoc/>
    public double Value => ((RangeBase)Owner).Value;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.RangeValue ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public virtual void SetValue(double value)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        var range = (RangeBase)Owner;
        if (value < range.Minimum || value > range.Maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        range.Value = value;
    }

    /// <summary>Gets the class name, which each concrete range peer supplies.</summary>
    /// <returns>The class name.</returns>
    protected abstract override string GetClassNameCore();
}
