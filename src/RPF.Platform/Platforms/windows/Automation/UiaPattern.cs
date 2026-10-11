// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>A managed pattern provider that native code reaches through a native pattern interface.</summary>
/// <typeparam name="TProvider">The managed pattern interface.</typeparam>
/// <param name="bridge">The bridge that owns the object.</param>
/// <param name="provider">The managed provider.</param>
internal sealed class UiaPattern<TProvider>(UiaBridge bridge, TProvider provider) : IUiaTarget
    where TProvider : class
{
    /// <inheritdoc/>
    public UiaBridge Bridge { get; } = bridge;

    /// <summary>Gets the managed provider.</summary>
    internal TProvider Provider { get; } = provider;
}
