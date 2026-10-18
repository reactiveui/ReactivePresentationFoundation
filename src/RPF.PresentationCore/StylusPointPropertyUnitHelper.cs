// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 StylusPointPropertyUnit.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Input;

/// <summary>Validates the defined stylus point property units.</summary>
internal static class StylusPointPropertyUnitHelper
{
    /// <summary>Determines whether a unit is within the canonical enum range.</summary>
    /// <param name="unit">The unit to inspect.</param>
    /// <returns>Whether the unit is defined.</returns>
    internal static bool IsDefined(StylusPointPropertyUnit unit) =>
        unit is >= StylusPointPropertyUnit.None and <= StylusPointPropertyUnit.Grams;
}
