// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Holds reserved budget bytes until disposed.</summary>
internal sealed class BudgetCharge : IDisposable
{
    /// <summary>The budget that lent the bytes.</summary>
    private readonly ViewportBudget _budget;

    /// <summary>The bytes still held.</summary>
    private ulong _bytes;

    /// <summary>Initializes a new instance of the <see cref="BudgetCharge"/> class.</summary>
    /// <param name="budget">The budget that lent the bytes.</param>
    /// <param name="bytes">The bytes held.</param>
    internal BudgetCharge(ViewportBudget budget, ulong bytes)
    {
        _budget = budget;
        _bytes = bytes;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        var bytes = _bytes;
        _bytes = 0;
        _budget.Return(bytes);
    }
}
