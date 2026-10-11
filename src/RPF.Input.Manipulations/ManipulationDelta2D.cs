// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Represents the result of a two-dimensional manipulation.</summary>
public class ManipulationDelta2D
{
    /// <summary>Stores the translation x.</summary>
    private readonly float _translationX;

    /// <summary>Stores the translation y.</summary>
    private readonly float _translationY;

    /// <summary>Stores the rotation.</summary>
    private readonly float _rotation;

    /// <summary>Stores the scale x.</summary>
    private readonly float _scaleX;

    /// <summary>Stores the scale y.</summary>
    private readonly float _scaleY;

    /// <summary>Stores the expansion x.</summary>
    private readonly float _expansionX;

    /// <summary>Stores the expansion y.</summary>
    private readonly float _expansionY;

    /// <summary>Initializes a new instance of the <see cref="ManipulationDelta2D"/> class.</summary>
    /// <param name="translationX">The translation x.</param>
    /// <param name="translationY">The translation y.</param>
    /// <param name="rotation">The rotation.</param>
    /// <param name="scaleX">The scale x.</param>
    /// <param name="scaleY">The scale y.</param>
    /// <param name="expansionX">The expansion x.</param>
    /// <param name="expansionY">The expansion y.</param>
    internal ManipulationDelta2D(
        float translationX,
        float translationY,
        float rotation,
        float scaleX,
        float scaleY,
        float expansionX,
        float expansionY)
    {
        _translationX = translationX;
        _translationY = translationY;
        _rotation = rotation;
        _scaleX = scaleX;
        _scaleY = scaleY;
        _expansionX = expansionX;
        _expansionY = expansionY;
    }

    /// <summary>Gets the translation along the x-axis, in coordinate units.</summary>
    public float TranslationX
    {
        get { return _translationX; }
    }

    /// <summary>Gets the translation along the y-axis, in coordinate units.</summary>
    public float TranslationY
    {
        get { return _translationY; }
    }

    /// <summary>Gets the rotation, in radians.</summary>
    public float Rotation
    {
        get { return _rotation; }
    }

    /// <summary>Gets the scale factor along the x-axis.</summary>
    public float ScaleX
    {
        get { return _scaleX; }
    }

    /// <summary>Gets the scale factor along the y-axis.</summary>
    public float ScaleY
    {
        get { return _scaleY; }
    }

    /// <summary>Gets the expansion along the x-axis, in coordinate units.</summary>
    public float ExpansionX
    {
        get { return _expansionX; }
    }

    /// <summary>Gets the expansion along the y-axis, in coordinate units.</summary>
    public float ExpansionY
    {
        get { return _expansionY; }
    }
}
