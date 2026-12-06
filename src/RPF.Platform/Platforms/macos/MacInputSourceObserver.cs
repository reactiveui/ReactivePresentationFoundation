// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Reads the selection of a keyboard input source into the open status of the input method, from the selection notification of <see cref="NSTextInputContext"/>.</summary>
/// <param name="selected">Called on the main thread with whether the selected input source types ASCII.</param>
internal sealed class MacInputSourceObserver(Action<bool> selected) : IDisposable
{
    /// <summary>The observer of the notification, or null while not listening.</summary>
    private NSObject? _observer;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_observer is null)
        {
            return;
        }

        NSNotificationCenter.DefaultCenter.RemoveObserver(_observer);
        _observer.Dispose();
        _observer = null;
    }

    /// <summary>Starts listening, once.</summary>
    internal void Start() =>
        _observer ??= NSNotificationCenter.DefaultCenter.AddObserver(NSTextInputContext.KeyboardSelectionDidChangeNotification, OnNotification);

    /// <summary>Reports the selected input source.</summary>
    /// <param name="notification">The notification.</param>
    private void OnNotification(NSNotification notification) => selected(MacTextInputSources.IsCurrentAsciiCapable());
}
