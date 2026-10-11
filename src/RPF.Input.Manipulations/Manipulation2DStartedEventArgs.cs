// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

using System;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Provides the origin of a started manipulation.</summary>
public class Manipulation2DStartedEventArgs : EventArgs
{
    /// <summary>Stores the origin x.</summary>
    private readonly float _originX;

    /// <summary>Stores the origin y.</summary>
    private readonly float _originY;

    /// <summary>Initializes a new instance of the <see cref="Manipulation2DStartedEventArgs"/> class.</summary>
    /// <param name="originX">The origin x.</param>
    /// <param name="originY">The origin y.</param>
    internal Manipulation2DStartedEventArgs(float originX, float originY)
    {
        _originX = originX;
        _originY = originY;
    }

    /// <summary>Gets the x-coordinate of the manipulation origin.</summary>
    public float OriginX
    {
        get { return _originX; }
    }

    /// <summary>Gets the y-coordinate of the manipulation origin.</summary>
    public float OriginY
    {
        get { return _originY; }
    }
}
