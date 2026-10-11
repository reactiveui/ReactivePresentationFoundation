// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Automation;

/// <summary>Ends the observation of the text of a surface when it is disposed.</summary>
/// <param name="unsubscribe">Removes the handler.</param>
internal sealed class TextChangeSubscription(Action unsubscribe) : IDisposable
{
    /// <summary>Removes the handler, once.</summary>
    private Action? _unsubscribe = unsubscribe;

    /// <inheritdoc/>
    public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
}
