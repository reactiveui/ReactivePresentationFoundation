// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DataGridColumnHeader"/> to automation clients.</summary>
public sealed class DataGridColumnHeaderAutomationPeer : ButtonBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DataGridColumnHeaderAutomationPeer"/> class.</summary>
    /// <param name="owner">The column header.</param>
    public DataGridColumnHeaderAutomationPeer(DataGridColumnHeader owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.HeaderItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
