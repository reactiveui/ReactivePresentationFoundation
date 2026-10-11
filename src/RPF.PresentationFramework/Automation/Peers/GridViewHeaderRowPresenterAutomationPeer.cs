// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="GridViewHeaderRowPresenter"/> to automation clients.</summary>
public class GridViewHeaderRowPresenterAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="GridViewHeaderRowPresenterAutomationPeer"/> class.</summary>
    /// <param name="owner">The header row presenter.</param>
    public GridViewHeaderRowPresenterAutomationPeer(GridViewHeaderRowPresenter owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(GridViewHeaderRowPresenter);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = new List<AutomationPeer>();
        foreach (var header in ((GridViewHeaderRowPresenter)Owner).ActualColumnHeaders)
        {
            if (CreatePeerForElement(header) is { } peer)
            {
                children.Add(peer);
            }
        }

        return children;
    }
}
