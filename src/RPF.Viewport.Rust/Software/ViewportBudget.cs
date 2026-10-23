// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Tracks the bytes a context keeps resident against its configured limit.</summary>
internal sealed class ViewportBudget
{
    /// <summary>The most bytes that may be resident.</summary>
    private readonly ulong _limit;

    /// <summary>The bytes currently reserved.</summary>
    private ulong _used;

    /// <summary>Initializes a new instance of the <see cref="ViewportBudget"/> class.</summary>
    /// <param name="limit">The most bytes that may be resident.</param>
    internal ViewportBudget(ulong limit) => _limit = limit;

    /// <summary>Gets the bytes currently reserved.</summary>
    internal ulong Used => _used;

    /// <summary>Reserves bytes until the returned charge is disposed.</summary>
    /// <param name="bytes">The byte count.</param>
    /// <returns>The charge that returns the bytes when disposed.</returns>
    /// <exception cref="ViewportStatusException">The reservation would exceed the limit.</exception>
    internal BudgetCharge Reserve(ulong bytes)
    {
        ViewportStatusException.Require(bytes <= _limit - _used, ViewportStatus.BudgetExceeded);
        _used += bytes;
        return new(this, bytes);
    }

    /// <summary>Returns bytes to the budget.</summary>
    /// <param name="bytes">The byte count.</param>
    internal void Return(ulong bytes) => _used -= bytes;
}
