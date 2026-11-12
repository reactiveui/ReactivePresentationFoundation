// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon menu item data automation peer.</summary>
public class RibbonMenuItemDataAutomationPeer : ItemAutomationPeer, IExpandCollapseProvider, IInvokeProvider, IToggleProvider, ITransformProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonMenuItemDataAutomationPeer"/> class.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemsControlPeer">The items control peer.</param>
    public RibbonMenuItemDataAutomationPeer(object item, ItemsControlAutomationPeer itemsControlPeer)
        : base(item, itemsControlPeer)
    {
    }

    /// <summary>Gets the automation control type core.</summary>
    /// <returns>The automation control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.GetAutomationControlTypeCore is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonMenuItem";

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.ExpandCollapseState is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Collapse is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Expand is not implemented by RPF yet.");

    /// <inheritdoc/>
    void IInvokeProvider.Invoke() => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Invoke is not implemented by RPF yet.");

    /// <inheritdoc/>
    ToggleState IToggleProvider.ToggleState
    {
        get => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.ToggleState is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void IToggleProvider.Toggle() => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Toggle is not implemented by RPF yet.");

    /// <inheritdoc/>
    bool ITransformProvider.CanMove
    {
        get => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.CanMove is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanResize
    {
        get => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.CanResize is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate
    {
        get => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.CanRotate is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Move is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height) => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Resize is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new NotSupportedException("RibbonMenuItemDataAutomationPeer.Rotate is not implemented by RPF yet.");
}
