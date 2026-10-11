// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Text;

/// <summary>Specifies animation styles for text.</summary>
[ComVisible(true)]
[Guid("B6C08F15-AA5E-4754-9E4C-AA279D3F36D4")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1154", Justification = "Preserve the genuine WPF declaration order, with Other = -1 last.")]
public enum AnimationStyle
{
    /// <summary>No animation.</summary>
    None = 0,

    /// <summary>Las Vegas lights.</summary>
    LasVegasLights = 1,

    /// <summary>A blinking background.</summary>
    BlinkingBackground = 2,

    /// <summary>Sparkling text.</summary>
    SparkleText = 3,

    /// <summary>Marching black ants.</summary>
    MarchingBlackAnts = 4,

    /// <summary>Marching red ants.</summary>
    MarchingRedAnts = 5,

    /// <summary>Shimmering text.</summary>
    Shimmer = 6,

    /// <summary>Another animation style.</summary>
    Other = -1,
}
