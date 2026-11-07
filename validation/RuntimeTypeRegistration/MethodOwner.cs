// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Supplies an attached owner whose method metadata is generated separately from initialization.</summary>
public static class MethodOwner
{
    /// <summary>Identifies an attached property.</summary>
    internal static readonly System.Windows.DependencyProperty ValueProperty = new();

    /// <summary>Records the owner's actual CLR initialization.</summary>
    static MethodOwner() => InitializationCounts.Record("Methods");

    /// <summary>Reads the target's owner state.</summary>
    /// <param name="target">The target instance.</param>
    /// <returns>Whether the target is an owner.</returns>
    public static bool GetValue(System.Windows.DependencyObject target) => target.IsOwner;
}
