// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>An object that native code reaches through a <see cref="ComCallable"/>.</summary>
internal interface IComTarget
{
    /// <summary>Gets whether the object implements an interface.</summary>
    /// <param name="iid">The interface id.</param>
    /// <returns><see langword="true"/> when <c>QueryInterface</c> answers it.</returns>
    bool Implements(in Guid iid);

    /// <summary>Finds the callable that answers an interface, so that one object can offer several interfaces, each with its own function table.</summary>
    /// <param name="iid">The interface id.</param>
    /// <param name="self">The callable that was asked.</param>
    /// <returns>The callable that holds the function table of the interface, or null when the object does not implement it.</returns>
    ComCallable? Find(in Guid iid, ComCallable self) => Implements(iid) ? self : null;
}
