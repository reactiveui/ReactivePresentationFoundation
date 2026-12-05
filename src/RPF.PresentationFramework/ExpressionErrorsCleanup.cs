// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Owns source handlers through the binding's weak lifetime rather than the source's lifetime.</summary>
internal sealed class ExpressionErrorsCleanup
{
    /// <summary>Counts event-accessor failures that could not safely escape the finalizer.</summary>
    private static int _cleanupFailureCount;

    /// <summary>Stores subscriptions created while the binding resolves changing owners and values.</summary>
    private readonly List<ExpressionErrorsSubscription> _subscriptions = [];

    /// <summary>Finalizes an instance of the <see cref="ExpressionErrorsCleanup"/> class.</summary>
    ~ExpressionErrorsCleanup()
    {
        foreach (var subscription in _subscriptions)
        {
            try
            {
                subscription.Dispose();
            }
            catch (Exception)
            {
                _ = System.Threading.Interlocked.Increment(ref _cleanupFailureCount);
            }
        }
    }

    /// <summary>Tracks one subscription without retaining the binding key.</summary>
    /// <param name="subscription">The source handler to retire with the binding lifetime.</param>
    internal void Add(ExpressionErrorsSubscription subscription)
    {
        for (var index = _subscriptions.Count - 1; index >= 0; index--)
        {
            if (_subscriptions[index].IsDisposed)
            {
                _subscriptions.RemoveAt(index);
            }
        }

        _subscriptions.Add(subscription);
    }
}
