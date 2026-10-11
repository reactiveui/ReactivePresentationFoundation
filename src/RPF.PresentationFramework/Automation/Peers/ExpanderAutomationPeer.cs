// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes an <see cref="Expander"/> to automation clients.</summary>
public class ExpanderAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="ExpanderAutomationPeer"/> class.</summary>
    /// <param name="owner">The expander.</param>
    public ExpanderAutomationPeer(Expander owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => ((Expander)Owner).IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand()
    {
        EnsureEnabled();
        ((Expander)Owner).IsExpanded = true;
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse()
    {
        EnsureEnabled();
        ((Expander)Owner).IsExpanded = false;
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.ExpandCollapse ? this : base.GetPattern(patternInterface);

    /// <summary>Raises the property change of the expand and collapse state.</summary>
    /// <param name="oldValue">Whether the expander was expanded.</param>
    /// <param name="newValue">Whether the expander is expanded.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var toggleButton = ((Expander)Owner).ExpanderToggleButton;
        foreach (var child in children)
        {
            if (child is UIElementAutomationPeer peer && ReferenceEquals(peer.Owner, toggleButton))
            {
                peer.EventsSource = EventsSource ?? this;
                break;
            }
        }

        return children;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Expander);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => ((Expander)Owner).IsExpanderToggleButtonFocused || base.HasKeyboardFocusCore();

    /// <summary>Throws when the expander is disabled.</summary>
    private void EnsureEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
