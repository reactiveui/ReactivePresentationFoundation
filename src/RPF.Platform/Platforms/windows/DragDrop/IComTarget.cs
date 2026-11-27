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
}
