// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon menu button automation peer.</summary>
public class RibbonMenuButtonAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider, ITransformProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonMenuButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonMenuButtonAutomationPeer(RibbonMenuButton owner)
        : base(owner)
    {
    }

    /// <summary>Performs the create item automation peer operation.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item automation peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        throw new NotSupportedException("RibbonMenuButtonAutomationPeer.CreateItemAutomationPeer is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonMenuButton";

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.ExpandCollapseState is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.Collapse is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.Expand is not implemented by RPF yet.");

    /// <inheritdoc/>
    bool ITransformProvider.CanMove
    {
        get => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.CanMove is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanResize
    {
        get => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.CanResize is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate
    {
        get => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.CanRotate is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.Move is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height) => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.Resize is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new NotSupportedException("RibbonMenuButtonAutomationPeer.Rotate is not implemented by RPF yet.");
}
