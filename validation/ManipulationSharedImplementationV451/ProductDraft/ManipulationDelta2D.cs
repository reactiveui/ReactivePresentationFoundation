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
    private readonly float translationX;
    private readonly float translationY;
    private readonly float rotation;
    private readonly float scaleX;
    private readonly float scaleY;
    private readonly float expansionX;
    private readonly float expansionY;

    internal ManipulationDelta2D(
        float translationX,
        float translationY,
        float rotation,
        float scaleX,
        float scaleY,
        float expansionX,
        float expansionY)
    {
        this.translationX = translationX;
        this.translationY = translationY;
        this.rotation = rotation;
        this.scaleX = scaleX;
        this.scaleY = scaleY;
        this.expansionX = expansionX;
        this.expansionY = expansionY;
    }

    /// <summary>Gets the translation along the x-axis, in coordinate units.</summary>
    public float TranslationX
    {
        get { return this.translationX; }
    }

    /// <summary>Gets the translation along the y-axis, in coordinate units.</summary>
    public float TranslationY
    {
        get { return this.translationY; }
    }

    /// <summary>Gets the rotation, in radians.</summary>
    public float Rotation
    {
        get { return this.rotation; }
    }

    /// <summary>Gets the scale factor along the x-axis.</summary>
    public float ScaleX
    {
        get { return this.scaleX; }
    }

    /// <summary>Gets the scale factor along the y-axis.</summary>
    public float ScaleY
    {
        get { return this.scaleY; }
    }

    /// <summary>Gets the expansion along the x-axis, in coordinate units.</summary>
    public float ExpansionX
    {
        get { return this.expansionX; }
    }

    /// <summary>Gets the expansion along the y-axis, in coordinate units.</summary>
    public float ExpansionY
    {
        get { return this.expansionY; }
    }
}
