// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the page scaling factor range.</summary>
public sealed class PageScalingFactorRange
{
    /// <summary>Initializes a new instance of the <see cref="PageScalingFactorRange"/> class.</summary>
    internal PageScalingFactorRange()
    {
    }

    /// <summary>Gets the maximum scale.</summary>
    public int MaximumScale { get; }

    /// <summary>Gets the minimum scale.</summary>
    public int MinimumScale { get; }

    /// <summary>Performs the to string operation.</summary>
    /// <returns>The string.</returns>
    public override string ToString() => throw new NotSupportedException("PageScalingFactorRange.ToString is not implemented by RPF yet.");
}
