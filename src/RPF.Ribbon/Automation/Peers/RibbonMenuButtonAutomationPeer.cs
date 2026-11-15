// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonMenuButtonAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for <see cref="RibbonMenuButton"/>.</summary>
public class RibbonMenuButtonAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider, ITransformProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonMenuButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The button.</param>
    public RibbonMenuButtonAutomationPeer(RibbonMenuButton owner)
        : base(owner)
    {
    }

    /// <summary>Gets the button the peer automates.</summary>
    private RibbonMenuButton OwningMenuButton => (RibbonMenuButton)Owner;

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState
    {
        get
        {
            if (!OwningMenuButton.HasItems)
            {
                return ExpandCollapseState.LeafNode;
            }

            return OwningMenuButton.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanMove => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanResize => IsEnabled() && (OwningMenuButton.CanUserResizeVertically || OwningMenuButton.CanUserResizeHorizontally);

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate => false;

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface)
    {
        var owner = OwningMenuButton;
        return patternInterface switch
        {
            PatternInterface.ExpandCollapse when owner.HasItems => this,
            PatternInterface.Transform when (owner.CanUserResizeHorizontally || owner.CanUserResizeVertically) && owner.IsDropDownOpen => this,
            _ => base.GetPattern(patternInterface),
        };
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => SetDropDownOpen(false);

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => SetDropDownOpen(true);

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new InvalidOperationException();

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if (!((ITransformProvider)this).CanResize || width <= 0 || height <= 0)
        {
            throw new InvalidOperationException();
        }

        if (OwningMenuButton.ResizePopupInternal(width, height))
        {
            return;
        }

        throw new InvalidOperationException();
    }

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new InvalidOperationException();

    /// <summary>Raises the property changed event for the state of the button that expands and collapses.</summary>
    /// <param name="oldValue">Whether the drop down was open.</param>
    /// <param name="newValue">Whether the drop down is open.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();

        // The toggle button is among the children.
        if (OwningMenuButton.PartToggleButton is not { } toggleButton || CreatePeerForElement(toggleButton) is not { } peer)
        {
            return children;
        }

        children ??= [with(1)];
        children.Insert(0, peer);
        return children;
    }

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = OwningMenuButton.KeyTip;
        return string.IsNullOrEmpty(accessKey) ? base.GetAccessKeyCore() : accessKey;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (string.IsNullOrEmpty(name))
        {
            name = OwningMenuButton.Label;
        }

        // The content of the toggle button.
        if (string.IsNullOrEmpty(name) && OwningMenuButton.PartToggleButton is { } toggleButton && CreatePeerForElement(toggleButton) is { } buttonPeer)
        {
            name = buttonPeer.GetName();
        }

        return name;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && OwningMenuButton.ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuBar;

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonMenuItemDataAutomationPeer(item, this);

    /// <summary>Opens or closes the drop down of the button.</summary>
    /// <param name="open">Whether to open the drop down.</param>
    private void SetDropDownOpen(bool open)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        var owner = OwningMenuButton;
        if (!owner.HasItems)
        {
            throw new InvalidOperationException();
        }

        owner.IsDropDownOpen = open;
    }
}
