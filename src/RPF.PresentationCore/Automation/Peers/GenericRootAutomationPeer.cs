// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes the root of an automation tree that has no peer of its own.</summary>
public class GenericRootAutomationPeer : UIElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="GenericRootAutomationPeer"/> class.</summary>
    /// <param name="owner">The element that owns the root peer.</param>
    public GenericRootAutomationPeer(UIElement owner)
        : base(owner)
    {
    }

    /// <summary>Gets the control type of the root, which is a pane.</summary>
    /// <returns>The pane control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

    /// <summary>Gets the bounds of the root, which cover the owner's render size.</summary>
    /// <returns>The bounds of the root.</returns>
    protected override Rect GetBoundingRectangleCore() => new(default, Owner.RenderSize);

    /// <summary>Gets the class name of the root.</summary>
    /// <returns>The class name.</returns>
    protected override string GetClassNameCore() => nameof(GenericRootAutomationPeer);

    /// <summary>Gets the name of the root, which is the name of the owner's type.</summary>
    /// <returns>The name of the owner's type.</returns>
    protected override string GetNameCore() => Owner.GetType().Name;
}
