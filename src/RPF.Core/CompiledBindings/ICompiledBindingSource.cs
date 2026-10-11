// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Supplies typed source access without runtime property discovery.</summary>
/// <typeparam name="T">The leaf value type.</typeparam>
public interface ICompiledBindingSource<T> : IDisposable
{
    /// <summary>Occurs when the observed route may have changed.</summary>
    event EventHandler? Changed;

    /// <summary>Reads the source route and rebuilds its subscriptions.</summary>
    /// <param name="value">The available leaf value.</param>
    /// <returns>Whether the route was available.</returns>
    bool TryGetValue(out T value);

    /// <summary>Writes a typed value through the generated setter.</summary>
    /// <param name="value">The proposed source value.</param>
    /// <returns>Whether a setter and compatible root were available.</returns>
    bool TrySetValue(T value);

    /// <summary>Replaces the root and detaches its old subscriptions.</summary>
    /// <param name="source">The new source root.</param>
    void SetSource(object? source);
}
