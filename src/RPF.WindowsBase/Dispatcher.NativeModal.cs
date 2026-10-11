// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Services bounded managed work while a native modal loop owns the thread.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Explicitly permits nested processing for one bounded native modal loop iteration.</summary>
    /// <param name="maxOperations">The positive maximum number of operations to dequeue.</param>
    /// <param name="stopToken">Stops the slice before another operation is dequeued.</param>
    internal void PumpNativeModalSlice(int maxOperations, CancellationToken stopToken = default) =>
        PumpNativeModalSlice(maxOperations, null, stopToken);

    /// <summary>Processes a modal slice while checking native callback state before each operation.</summary>
    /// <param name="maxOperations">The positive maximum number of operations to dequeue.</param>
    /// <param name="checkpoint">Optionally checks native callback state before each operation.</param>
    /// <param name="stopToken">Stops the slice before another operation is dequeued.</param>
    internal void PumpNativeModalSlice(int maxOperations, Action? checkpoint, CancellationToken stopToken)
    {
        VerifyAccess();
        VerifyProcessingEnabled();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxOperations);
        if (HasShutdownStarted || stopToken.IsCancellationRequested)
        {
            return;
        }

        var wasPumping = _pumping;
        _pumping = true;
        try
        {
            PromoteDueOperations();
            for (var index = 0; index < maxOperations && !HasShutdownStarted && !stopToken.IsCancellationRequested; index++)
            {
                checkpoint?.Invoke();
                if (HasShutdownStarted || stopToken.IsCancellationRequested)
                {
                    break;
                }

                if (!TryDequeueOperation(out var operation))
                {
                    break;
                }

                ExecuteOperation(operation);
            }
        }
        finally
        {
            _pumping = wasPumping;
        }
    }
}
