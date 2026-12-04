// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Runs the work of a provider call on the thread that owns the provider, because UI Automation calls providers from other threads.</summary>
internal interface IUiaThread
{
    /// <summary>Runs work on the thread of the providers and waits for it.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="state">The state that the work reads; it is handed over so that the work does not capture.</param>
    /// <param name="work">The work.</param>
    /// <returns>What the work returned.</returns>
    TResult Invoke<TState, TResult>(TState state, Func<TState, TResult> work);
}
