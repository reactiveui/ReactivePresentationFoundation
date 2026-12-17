// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF;

/// <summary>
/// Makes the cached general reflection switch follow the changes that tests make. The framework reads RPF.ReflectionFallbackEnabled once and keeps it,
/// so a test that changes a switch must forget the cached value before the next gate is read; tests change switches through <see cref="SetSwitch"/>.
/// </summary>
public static class ReflectionFallbackCacheIsolation
{
    /// <summary>The internal hook of the registry that forgets the cached switch.</summary>
    private static readonly Action ResetCache = typeof(XamlValueSerializerRegistry)
        .GetMethod("ResetReflectionFallbackCache", BindingFlags.NonPublic | BindingFlags.Static)!
        .CreateDelegate<Action>();

    /// <summary>Sets a runtime switch and forgets the cached general switch.</summary>
    /// <param name="switchName">The switch name.</param>
    /// <param name="isEnabled">The new value.</param>
    public static void SetSwitch(string switchName, bool isEnabled)
    {
        AppContext.SetSwitch(switchName, isEnabled);
        ResetCache();
    }

    /// <summary>Forgets the cached switch so the next gate reads the current value.</summary>
    [BeforeEvery(Test)]
    [AfterEvery(Test)]
    public static void Reset() => ResetCache();
}
