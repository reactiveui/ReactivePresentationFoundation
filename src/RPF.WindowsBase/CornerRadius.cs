// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides corner radius behavior.</summary>
/// <param name = "TopLeft">The TopLeft value.</param>
/// <param name = "TopRight">The TopRight value.</param>
/// <param name = "BottomRight">The BottomRight value.</param>
/// <param name = "BottomLeft">The BottomLeft value.</param>
public readonly record struct CornerRadius(double TopLeft, double TopRight, double BottomRight, double BottomLeft)
{
    /// <summary>Initializes a new instance of the <see cref="CornerRadius"/> class.</summary>
    /// <param name = "uniformRadius">The uniformRadius value.</param>
    public CornerRadius(double uniformRadius)
        : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius)
    {
    }
}
