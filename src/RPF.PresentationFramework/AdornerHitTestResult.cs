// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Describes a point hit on an adorner.</summary>
public class AdornerHitTestResult : PointHitTestResult
{
    /// <summary>Initializes a new instance of the <see cref="AdornerHitTestResult"/> class.</summary>
    /// <param name="adorner">The adorner that was hit.</param>
    /// <param name="pointHit">The point that was hit, in the layer's coordinates.</param>
    internal AdornerHitTestResult(Adorner adorner, Point pointHit)
        : base(adorner, pointHit) => Adorner = adorner;

    /// <summary>Gets the adorner that was hit.</summary>
    public Adorner Adorner { get; }
}

#nullable restore annotations
