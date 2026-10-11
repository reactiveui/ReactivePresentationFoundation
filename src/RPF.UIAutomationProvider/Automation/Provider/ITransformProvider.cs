// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an element's ability to change its position, size, or orientation.</summary>
[ComVisible(true)]
[Guid("6829ddc4-4f91-4ffa-b86f-bd3e2987cb4c")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface ITransformProvider
{
    /// <summary>Moves the element to the specified absolute screen position.</summary>
    /// <param name="x">The horizontal screen position of the top left corner.</param>
    /// <param name="y">The vertical screen position of the top left corner.</param>
    void Move(
        double x,
        double y);

    /// <summary>Changes the element's screen dimensions.</summary>
    /// <param name="width">The requested width of the element.</param>
    /// <param name="height">The requested height of the element.</param>
    void Resize(
        double width,
        double height);

    /// <summary>Rotates the element by the specified number of degrees.</summary>
    /// <param name="degrees">The angle of rotation, with positive values rotating clockwise.</param>
    void Rotate(double degrees);

    /// <summary>Gets a value indicating whether the element can be moved.</summary>
    bool CanMove
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether the element can be resized.</summary>
    bool CanResize
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether the element can be rotated.</summary>
    bool CanRotate
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }
}
