// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Identifies a visual intersected by a hit test.</summary>
[SuppressMessage("StyleSharp", "SST1496", Justification = "The WPF public hit-testing contract requires this abstract base type and its internal constructor.")]
public abstract class HitTestResult
{
    /// <summary>Initializes a new instance of the <see cref="HitTestResult"/> class.</summary>
    internal HitTestResult()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HitTestResult"/> class with its retained visual.</summary>
    /// <param name="visualHit">The visual reference to retain without validation.</param>
#nullable disable annotations
    internal HitTestResult(DependencyObject visualHit) => HitVisual = visualHit;
#nullable restore annotations

    /// <summary>Gets the visual intersected by the query.</summary>
    public DependencyObject VisualHit => HitVisual!;

    /// <summary>Gets or sets the visual retained by this result.</summary>
    internal DependencyObject? HitVisual { get; set; }
}
