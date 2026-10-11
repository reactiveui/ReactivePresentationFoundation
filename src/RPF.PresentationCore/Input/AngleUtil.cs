// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Input;

/// <summary>Converts manipulation angles while preserving the canonical arithmetic order.</summary>
internal static class AngleUtil
{
    /// <summary>The number of degrees in a half turn.</summary>
    private const double DegreesPerHalfTurn = 180.0;

    /// <summary>Converts degrees to radians.</summary>
    /// <param name="degrees">The angle in degrees.</param>
    /// <returns>The angle in radians.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2324", Justification = "Preserve the canonical public method visibility on the internal AngleUtil type.")]
    public static double DegreesToRadians(double degrees) => degrees * Math.PI / DegreesPerHalfTurn;

    /// <summary>Converts radians to degrees.</summary>
    /// <param name="radians">The angle in radians.</param>
    /// <returns>The angle in degrees.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2324", Justification = "Preserve the canonical public method visibility on the internal AngleUtil type.")]
    public static double RadiansToDegrees(double radians) => radians * DegreesPerHalfTurn / Math.PI;
}
