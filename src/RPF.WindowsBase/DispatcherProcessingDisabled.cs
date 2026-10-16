// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Restores dispatcher processing after a processing suppression scope.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve canonical public members without added readonly metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "Canonical public metadata implements IDisposable only.")]
public struct DispatcherProcessingDisabled : IDisposable
{
    /// <summary>Identifies the dispatcher whose processing this value suppresses.</summary>
    private ProcessingScope? _scope;

    /// <summary>Initializes a new instance of the <see cref="DispatcherProcessingDisabled"/> struct.</summary>
    /// <param name="dispatcher">The owner of this processing scope.</param>
    internal DispatcherProcessingDisabled(Dispatcher dispatcher) => _scope = new(dispatcher);

    /// <summary>Determines whether two values refer to the same dispatcher.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether both values identify the same dispatcher.</returns>
    public static bool operator ==(DispatcherProcessingDisabled left, DispatcherProcessingDisabled right)
        => ReferenceEquals(left._scope?.Dispatcher, right._scope?.Dispatcher);

    /// <summary>Determines whether two values refer to different dispatchers.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values identify different dispatchers.</returns>
    public static bool operator !=(DispatcherProcessingDisabled left, DispatcherProcessingDisabled right)
        => !ReferenceEquals(left._scope?.Dispatcher, right._scope?.Dispatcher);

    /// <summary>Re-enables processing for this scope on its owning thread.</summary>
    public void Dispose()
    {
        if (_scope is null)
        {
            return;
        }

        _scope.Dispose();
        _scope = null;
    }

    /// <summary>Determines whether another value identifies the same dispatcher.</summary>
    /// <param name="obj">The value to compare.</param>
    /// <returns>Whether the values are equal.</returns>
#nullable disable annotations
    public override bool Equals(object obj)
#nullable restore annotations
        => obj is DispatcherProcessingDisabled other && this == other;

    /// <summary>Gets a hash code consistent with this value's dispatcher identity.</summary>
    /// <returns>The value's hash code.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1482", Justification = "Disposal changes the canonical mutable value identity; hashing describes its current value.")]
    public override int GetHashCode() => _scope?.Dispatcher.GetHashCode() ?? base.GetHashCode();

    /// <summary>Shares a single release between copies of one scope value.</summary>
    /// <param name="dispatcher">The dispatcher owning the scope.</param>
    private sealed class ProcessingScope(Dispatcher dispatcher)
    {
        /// <summary>Tracks whether this scope has already restored processing.</summary>
        private bool _disposed;

        /// <summary>Gets the owning dispatcher used for access and value identity.</summary>
        internal Dispatcher Dispatcher { get; } = dispatcher;

        /// <summary>Releases this scope once, requiring ownership even for stale copies.</summary>
        internal void Dispose()
        {
            Dispatcher.VerifyAccess();
            if (_disposed)
            {
                return;
            }

            Dispatcher.EnableProcessing();
            _disposed = true;
        }
    }
}
