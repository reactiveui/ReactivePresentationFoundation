// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes the header of a <see cref="DataGridColumn"/> to automation clients, also while the header is not realized.</summary>
public class DataGridColumnHeaderItemAutomationPeer : ItemAutomationPeer, IInvokeProvider, IScrollItemProvider, ITransformProvider
{
    /// <summary>Stores the message of the exceptions for unsupported operations.</summary>
    private const string NotSupportedMessage = "The operation cannot be performed.";

    /// <summary>Stores the column.</summary>
    private readonly DataGridColumn _column;

    /// <summary>Initializes a new instance of the <see cref="DataGridColumnHeaderItemAutomationPeer"/> class.</summary>
    /// <param name="item">The column.</param>
    /// <param name="column">The column whose header is exposed.</param>
    /// <param name="peer">The peer of the column headers presenter.</param>
    public DataGridColumnHeaderItemAutomationPeer(object item, DataGridColumn column, DataGridColumnHeadersPresenterAutomationPeer peer)
        : base(item, peer)
    {
        ArgumentNullException.ThrowIfNull(column);
        _column = column;
    }

    /// <inheritdoc/>
    bool ITransformProvider.CanMove => false;

    /// <inheritdoc/>
    bool ITransformProvider.CanResize => _column.CanUserResize;

    /// <inheritdoc/>
    bool ITransformProvider.CanRotate => false;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Invoke or PatternInterface.ScrollItem or PatternInterface.Transform ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        EnsureEnabled();
        if (GetWrapperPeer() is not DataGridColumnHeaderAutomationPeer peer)
        {
            ThrowElementNotAvailableException();
            return;
        }

        peer.PerformClick();
    }

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => RealizeCore();

    /// <inheritdoc/>
    void ITransformProvider.Move(double x, double y) => throw new InvalidOperationException(NotSupportedMessage);

    /// <inheritdoc/>
    void ITransformProvider.Resize(double width, double height)
    {
        EnsureEnabled();
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        if (!_column.CanUserResize)
        {
            throw new InvalidOperationException(NotSupportedMessage);
        }

        _column.Width = new(width);
    }

    /// <inheritdoc/>
    void ITransformProvider.Rotate(double degrees) => throw new InvalidOperationException(NotSupportedMessage);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.HeaderItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DataGridColumnHeader);

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;

    /// <summary>Throws when the owning grid is disabled.</summary>
    private void EnsureEnabled()
    {
        if (ItemsControlAutomationPeer.IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
