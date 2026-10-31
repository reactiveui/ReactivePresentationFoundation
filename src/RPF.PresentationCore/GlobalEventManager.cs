// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.Windows;

/// <summary>Allocates process-wide indices for <see cref="EventPrivateKey"/> instances.</summary>
internal static class GlobalEventManager
{
    /// <summary>The next index to hand out.</summary>
    private static int _nextIndex;

    /// <summary>Returns a new index that no earlier call returned.</summary>
    /// <returns>A unique non-negative index.</returns>
    internal static int GetNextAvailableGlobalIndex() => Interlocked.Increment(ref _nextIndex) - 1;
}
