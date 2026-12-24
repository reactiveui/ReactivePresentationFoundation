// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Distributes ideal units across eligible boundaries without storing their positions.</summary>
/// <param name="count">The number of boundaries on the line.</param>
/// <param name="extra">The total expansion in ideal units.</param>
/// <param name="emergency">Whether to carry fractional advances across letter boundaries.</param>
internal ref struct LineJustification(int count, int extra, bool emergency)
{
    /// <summary>The number of eligible boundaries on the line.</summary>
    private readonly int _count = count;

    /// <summary>The increase common to every boundary.</summary>
    private readonly int _share = extra / count;

    /// <summary>The ideal units left after equal division.</summary>
    private readonly int _remainder = extra % count;

    /// <summary>The accumulated fraction of the next ideal unit.</summary>
    private int _carry;

    /// <summary>Gets the number of remaining boundaries.</summary>
    internal int Remaining { get; private set; } = count;

    /// <summary>Gets a value indicating whether letter boundaries absorb the extra width.</summary>
    internal readonly bool Emergency => emergency;

    /// <summary>Consumes the next expansion in logical order.</summary>
    /// <returns>The advance to add in ideal units.</returns>
    internal int Take()
    {
        Remaining--;
        if (!Emergency)
        {
            return Remaining >= _count - _remainder ? _share + 1 : _share;
        }

        _carry += _remainder;
        if (_carry < _count)
        {
            return _share;
        }

        _carry -= _count;
        return _share + 1;
    }
}
