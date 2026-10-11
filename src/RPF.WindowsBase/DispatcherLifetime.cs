// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Threading;

/// <summary>Protects synchronous owner-thread operations from dispatcher shutdown.</summary>
public static class DispatcherLifetime
{
    /// <summary>Rejects shutdown until the returned scope is disposed on the owner thread.</summary>
    /// <param name="dispatcher">The live owner dispatcher.</param>
    /// <returns>An idempotent scope; nested scopes protect shutdown independently.</returns>
    public static IDisposable PreventShutdown(Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        return new ShutdownPrevention(dispatcher);
    }

    /// <summary>Releases its dispatcher only after owner-thread disposal succeeds.</summary>
    private sealed class ShutdownPrevention : IDisposable
    {
        /// <summary>The dispatcher retained by this operation.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>Records completed disposal.</summary>
        private int _disposed;

        /// <summary>Initializes a new instance of the <see cref="ShutdownPrevention"/> class.</summary>
        /// <param name="dispatcher">The live owner dispatcher.</param>
        internal ShutdownPrevention(Dispatcher dispatcher)
        {
            dispatcher.PreventShutdown();
            _dispatcher = dispatcher;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            _dispatcher.VerifyAccess();
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _dispatcher.AllowShutdown();
        }
    }
}
