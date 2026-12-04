// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Platform.MacOS;

/// <summary>A set of notifications that one refresh of a node calls for.</summary>
/// <param name="Bits">One bit for each <see cref="MacNotification"/>, at the position of its number.</param>
[DebuggerDisplay("MacNotificationSet: {Bits}")]
internal readonly record struct MacNotificationSet(uint Bits)
{
    /// <summary>Gets the set without any notification.</summary>
    internal static MacNotificationSet Empty => default;

    /// <summary>Tells whether the set holds a notification.</summary>
    /// <param name="notification">The notification.</param>
    /// <returns>Whether it does.</returns>
    internal bool Contains(MacNotification notification) => (Bits & (1U << (int)notification)) != 0;

    /// <summary>Makes a set with one more notification.</summary>
    /// <param name="notification">The notification.</param>
    /// <returns>The new set.</returns>
    internal MacNotificationSet With(MacNotification notification) => new(Bits | (1U << (int)notification));
}
