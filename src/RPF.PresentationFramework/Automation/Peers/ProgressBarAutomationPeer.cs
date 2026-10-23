// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ProgressBar"/> to automation clients.</summary>
public class ProgressBarAutomationPeer : RangeBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ProgressBarAutomationPeer"/> class.</summary>
    /// <param name="owner">The progress bar.</param>
    public ProgressBarAutomationPeer(ProgressBar owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override bool IsReadOnly => true;

    /// <inheritdoc/>
    public override void SetValue(double value) => throw new InvalidOperationException("A progress bar is read-only.");

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ProgressBar);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => ((ProgressBar)Owner).Orientation == Orientation.Horizontal ? AutomationOrientation.Horizontal : AutomationOrientation.Vertical;
}
