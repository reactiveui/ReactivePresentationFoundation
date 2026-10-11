// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf 10.0.13; retained source and license:
// validation/COHORTS.md (cohort DiagnosticCarriersParityV3607); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Diagnostics;

#nullable disable annotations

/// <summary>Provides the objects, index, and kind of a visual tree change.</summary>
public class VisualTreeChangeEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="VisualTreeChangeEventArgs"/> class.</summary>
    /// <param name="parent">The parent object.</param>
    /// <param name="child">The child object.</param>
    /// <param name="childIndex">The child's index.</param>
    /// <param name="changeType">The change kind.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves the canonical public metadata.")]
    public VisualTreeChangeEventArgs(
        DependencyObject parent,
        DependencyObject child,
        int childIndex,
        VisualTreeChangeType changeType)
    {
        Parent = parent;
        Child = child;
        ChildIndex = childIndex;
        ChangeType = changeType;
    }

    /// <summary>Gets the parent object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public DependencyObject Parent { get; private set; }

    /// <summary>Gets the child object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public DependencyObject Child { get; private set; }

    /// <summary>Gets the child's index.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public int ChildIndex { get; private set; }

    /// <summary>Gets the change kind.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1170", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2332", Justification = "The canonical private auto-setter and its compiler-generated accessor metadata must be preserved.")]
    public VisualTreeChangeType ChangeType { get; private set; }
}

#nullable restore annotations
