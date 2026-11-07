// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.RuntimeRegistration.Jit.Tests;

/// <summary>Supplies an attached owner for a switch disabled after module initialization.</summary>
public static class LateSwitchOwner
{
    /// <summary>The framework identity field.</summary>
    public static readonly System.Windows.DependencyProperty ValueProperty = new();

    /// <summary>Returns the supplied value.</summary>
    /// <param name="value">The input.</param>
    /// <returns>The input value.</returns>
    public static int GetValue(int value) => value;
}
