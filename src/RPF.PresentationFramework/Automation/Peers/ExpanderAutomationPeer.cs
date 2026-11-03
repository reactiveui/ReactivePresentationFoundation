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

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var expander = (Expander)Owner;
        if (expander.IsExpanded)
        {
            return base.GetChildrenCore();
        }

        // A collapsed expander hides its content, so only the header is exposed.
        List<AutomationPeer>? children = null;
        CollectHeaderChildren(expander, expander.ContentPresentation, ref children);
        return children ?? [];
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Expander);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => ((Expander)Owner).IsKeyboardFocusWithin;

    /// <summary>Adds the peers below a visual, skipping the content presenter and looking through elements that have no peer of their own.</summary>
    /// <param name="parent">The visual whose children are walked.</param>
    /// <param name="content">The content presenter to skip.</param>
    /// <param name="children">The list receiving peers, created when the first peer is found.</param>
    private static void CollectHeaderChildren(Visual parent, Visual content, ref List<AutomationPeer>? children)
    {
        var visuals = parent.VisualChildren;
        for (var index = 0; index < visuals.Count; index++)
        {
            var visual = visuals[index];
            if (ReferenceEquals(visual, content))
            {
                continue;
            }

            if (visual is UIElement element && CreatePeerForElement(element) is { } peer)
            {
                (children ??= []).Add(peer);
            }
            else
            {
                CollectHeaderChildren(visual, content, ref children);
            }
        }
    }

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
