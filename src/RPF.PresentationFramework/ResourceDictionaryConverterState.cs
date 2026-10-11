// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Tracks the converter registration performed by application type initialization.</summary>
internal static class ResourceDictionaryConverterState
{
    /// <summary>Whether application initialization has registered dictionary converters.</summary>
    private static bool _initialized;

    /// <summary>Gets whether the converters have been registered.</summary>
    internal static bool IsInitialized => Volatile.Read(ref _initialized);

    /// <summary>Publishes converter registration to source-loading threads.</summary>
    internal static void Initialize() => Volatile.Write(ref _initialized, true);
}
