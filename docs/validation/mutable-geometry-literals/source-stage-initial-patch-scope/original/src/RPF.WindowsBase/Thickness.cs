// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides thickness behavior.</summary>
/// <param name = "Left">The Left value.</param>
/// <param name = "Top">The Top value.</param>
/// <param name = "Right">The Right value.</param>
/// <param name = "Bottom">The Bottom value.</param>
public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
{
    /// <summary>Initializes a new instance of the <see cref="Thickness"/> class.</summary>
    /// <param name = "uniformLength">The uniformLength value.</param>
    public Thickness(double uniformLength)
        : this(uniformLength, uniformLength, uniformLength, uniformLength)
    {
    }
}
