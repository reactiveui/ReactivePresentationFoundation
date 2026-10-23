// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="MenuItem"/> to automation clients.</summary>
public class MenuItemAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, IExpandCollapseProvider, IToggleProvider
{
    /// <summary>Initializes a new instance of the <see cref="MenuItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The menu item.</param>
    public MenuItemAutomationPeer(MenuItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState
    {
        get
        {
            if (!HasSubmenu)
            {
                return ExpandCollapseState.LeafNode;
            }

            return ((MenuItem)Owner).IsSubmenuOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }

    /// <inheritdoc/>
    public ToggleState ToggleState => ((MenuItem)Owner).IsChecked ? ToggleState.On : ToggleState.Off;

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <summary>Gets a value indicating whether the item opens a submenu.</summary>
    private bool HasSubmenu => !((MenuItem)Owner).Items.IsEmpty;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Invoke when !HasSubmenu && !((MenuItem)Owner).IsCheckable => this,
        PatternInterface.ExpandCollapse when HasSubmenu => this,
        PatternInterface.Toggle when ((MenuItem)Owner).IsCheckable => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    public void Collapse() => SetSubmenuOpen(false);

    /// <inheritdoc/>
    public void Expand() => SetSubmenuOpen(true);

    /// <inheritdoc/>
    public void Invoke() => Activate();

    /// <inheritdoc/>
    public void Toggle() => Invoke();

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(MenuItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((MenuItem)Owner).Header);

    /// <summary>Activates the item as a click or a submenu open would.</summary>
    private void Activate()
    {
        if (IsEnabled())
        {
            ((MenuItem)Owner).PerformAutomationActivate();
            return;
        }

        throw new ElementNotEnabledException();
    }

    /// <summary>Opens or closes the submenu.</summary>
    /// <param name="open">Whether the submenu should be open.</param>
    private void SetSubmenuOpen(bool open)
    {
        if (IsEnabled())
        {
            ((MenuItem)Owner).IsSubmenuOpen = open;
            return;
        }

        throw new ElementNotEnabledException();
    }
}
