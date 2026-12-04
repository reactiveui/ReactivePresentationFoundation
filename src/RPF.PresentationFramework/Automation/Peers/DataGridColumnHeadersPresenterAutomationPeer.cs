// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DataGridColumnHeadersPresenter"/> to automation clients.</summary>
public sealed class DataGridColumnHeadersPresenterAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DataGridColumnHeadersPresenterAutomationPeer"/> class.</summary>
    /// <param name="owner">The column headers presenter.</param>
    public DataGridColumnHeadersPresenterAutomationPeer(DataGridColumnHeadersPresenter owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) =>
        item is DataGridColumn column ? new DataGridColumnHeaderItemAutomationPeer(item, column, this) : null;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = new List<AutomationPeer>();
        foreach (var item in ((DataGridColumnHeadersPresenter)Owner).Items)
        {
            if (item is not null && FindOrCreateItemAutomationPeer(item) is { } peer)
            {
                children.Add(peer);
            }
        }

        return children;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
