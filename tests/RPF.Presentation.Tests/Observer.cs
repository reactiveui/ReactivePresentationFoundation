// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Forwards observable values to a test callback.</summary>
/// <typeparam name = "T">The observed value type.</typeparam>
internal sealed class Observer<T> : IObserver<T>
{
    /// <summary>The callback receiving observed values.</summary>
    private readonly Action<T> _next;

    /// <summary>Initializes a new instance of the <see cref="Observer{T}"/> class.</summary>
    /// <param name = "next">The callback receiving observed values.</param>
    public Observer(Action<T> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _next = next;
    }

    /// <summary>Forwards the next observed value.</summary>
    /// <param name = "value">The value supplied to the operation.</param>
    public void OnNext(T value) => _next(value);

    /// <summary>Propagates the observed error.</summary>
    /// <param name = "error">The error supplied to the operation.</param>
    public void OnError(Exception error) => throw error;

    /// <summary>Accepts completion without additional work.</summary>
    public void OnCompleted()
    {
    }
}
