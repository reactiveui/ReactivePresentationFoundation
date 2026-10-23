// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Removes owner event subscriptions and never captures the source in queued work.</summary>
internal sealed partial class SoftwareViewportSession
{
    /// <summary>Closes the managed session and removes its source event on the owner dispatcher.</summary>
    internal void Detach()
    {
        lock (_gate)
        {
            if (_detached)
            {
                return;
            }

            _detached = true;
        }

        Retire();
        if (_dispatcher.CheckAccess())
        {
            Unsubscribe();
            return;
        }

        var weak = new WeakReference<SoftwareViewportSession>(this);
        try
        {
            _ = _dispatcher.BeginInvoke(() => UnsubscribeWeak(weak));
        }
        catch (InvalidOperationException)
        {
            // CLR event removal does not query visual/DP state after dispatcher shutdown.
            Unsubscribe();
        }
    }

    /// <summary>Removes a surviving session subscription on its cached dispatcher.</summary>
    /// <param name="weak">The weak.</param>
    private static void UnsubscribeWeak(WeakReference<SoftwareViewportSession> weak)
    {
        if (!weak.TryGetTarget(out var session))
        {
            return;
        }

        session.Unsubscribe();
    }

    /// <summary>Removes the retirement subscriber without retaining the source.</summary>
    private void Unsubscribe()
    {
        if (!_source.TryGetTarget(out var source))
        {
            return;
        }

        source.TargetRetired -= OnRetired;
    }
}
