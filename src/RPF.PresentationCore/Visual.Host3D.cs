// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Links a visual hosted on a three-dimensional surface to the visual that owns it.</summary>
public partial class Visual
{
    /// <summary>Gets the surface visual that hosts this visual as its two-dimensional content, or null.</summary>
    internal Viewport2DVisual3D? Host3D { get; private set; }

    /// <summary>Gets the visual above this one for input: its visual parent, or for the root of a hosted visual the viewport that shows the surface.</summary>
    internal Visual? InputParentVisual => ParentVisual ?? Host3D?.OwningViewport;

    /// <summary>Gets the top of the tree that contains this visual, continuing above the surface that shows a hosted visual.</summary>
    internal Visual TopInputVisual
    {
        get
        {
            var top = this;
            while (top.InputParentVisual is { } parent)
            {
                top = parent;
            }

            return top;
        }
    }

    /// <summary>Stores or clears the hosting surface of this visual.</summary>
    /// <param name="host">The surface that hosts this visual, or null to release it.</param>
    internal void SetHost3D(Viewport2DVisual3D? host)
    {
        VerifyAccess();
        Host3D = host;
        _parentChangeVersion = unchecked(_parentChangeVersion + 1);
        IsEmptyPrecomputeDirty = true;
        IsPointPrecomputeDirty = true;
    }
}
