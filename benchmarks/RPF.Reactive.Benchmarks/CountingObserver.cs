// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive.Benchmarks;

/// <summary>Counts values without allocating.</summary>
/// <typeparam name="T">The value type.</typeparam>
internal sealed class CountingObserver<T> : IObserver<T>
{
    /// <summary>Gets the number of values received.</summary>
    public long Count { get; private set; }

    /// <inheritdoc/>
    public void OnNext(T value)
    {
        _ = value;
        Count++;
    }

    /// <inheritdoc/>
    public void OnError(Exception error) => throw new InvalidOperationException("Unexpected error.", error);

    /// <inheritdoc/>
    public void OnCompleted()
    {
        // Completion carries nothing to count.
    }
}
