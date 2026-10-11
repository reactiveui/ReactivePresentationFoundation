// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Reports a two-dimensional visual intersected by a geometry hit test.</summary>
[SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF result supports public derivation.")]
public class GeometryHitTestResult : HitTestResult
{
    /// <summary>Stores the unvalidated intersection-detail bit pattern.</summary>
    [SuppressMessage("Roslynator", "RCS1169", Justification = "Preserves the canonical WPF mutable private field metadata.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserves the canonical WPF mutable private field metadata.")]
    private IntersectionDetail _intersectionDetail;

    /// <summary>Initializes a new instance of the <see cref="GeometryHitTestResult"/> class.</summary>
    /// <param name="visualHit">The intersected visual, or null for the canonical oblivious edge case.</param>
    /// <param name="intersectionDetail">The intersection-detail bit pattern to retain.</param>
    public GeometryHitTestResult(Visual visualHit, IntersectionDetail intersectionDetail)
        : base(visualHit) => _intersectionDetail = intersectionDetail;

    /// <summary>Gets the retained intersection-detail bit pattern.</summary>
    public IntersectionDetail IntersectionDetail => _intersectionDetail;

    /// <summary>Gets the intersected object strongly typed as a two-dimensional visual.</summary>
    public new Visual VisualHit => (Visual)base.VisualHit;
}

#nullable restore annotations
