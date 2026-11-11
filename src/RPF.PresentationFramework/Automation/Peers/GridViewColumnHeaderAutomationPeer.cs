// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="GridViewColumnHeader"/> to automation clients.</summary>
public class GridViewColumnHeaderAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, ITransformProvider
{
    /// <summary>Initializes a new instance of the <see cref="GridViewColumnHeaderAutomationPeer"/> class.</summary>
    /// <param name="owner">The column header.</param>
    public GridViewColumnHeaderAutomationPeer(GridViewColumnHeader owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanMove => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanResize => true;

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate => false;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Invoke or PatternInterface.Transform ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        ((GridViewColumnHeader)Owner).AutomationClick();
    }

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new InvalidOperationException("The operation cannot be performed.");

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        var header = (GridViewColumnHeader)Owner;
        header.UpdateColumnHeaderWidth(width);
        header.Height = height;
    }

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new InvalidOperationException("The operation cannot be performed.");

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.HeaderItem;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(GridViewColumnHeader);
}
