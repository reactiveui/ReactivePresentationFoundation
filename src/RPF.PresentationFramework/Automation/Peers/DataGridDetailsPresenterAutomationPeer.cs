// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DataGridDetailsPresenter"/> to automation clients.</summary>
public sealed class DataGridDetailsPresenterAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DataGridDetailsPresenterAutomationPeer"/> class.</summary>
    /// <param name="owner">The details presenter.</param>
    public DataGridDetailsPresenterAutomationPeer(DataGridDetailsPresenter owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DataGridDetailsPresenter);
}
