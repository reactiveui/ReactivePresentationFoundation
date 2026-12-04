// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>An object that implements several interfaces, each through its own <see cref="ComCallable"/>, and hands out the right one when native code asks.</summary>
internal interface IComInterfaceSource : IComTarget
{
    /// <summary>Finds the interface pointer that answers an interface id.</summary>
    /// <param name="iid">The interface id.</param>
    /// <returns>The interface pointer, which the caller does not own, or zero when the object does not implement the interface.</returns>
    nint Find(in Guid iid);
}
