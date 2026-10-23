// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ViewportDesktopProbe;

/// <summary>Pumps the genuine owner dispatcher and native host under a bounded deadline.</summary>
/// <param name="host">The unmodified native window host.</param>
internal sealed class OwnerLoop(PlatformWpfWindow host)
{
    /// <summary>Waits for an observable condition while servicing real dispatcher and desktop work.</summary>
    /// <param name="ready">The condition to observe.</param>
    internal void Until(Func<bool> ready)
    {
        var deadline = Environment.TickCount64 + ProbeScene.DeadlineMilliseconds;
        while (!ready())
        {
            ProbeChecks.Require(Environment.TickCount64 < deadline, "A genuine desktop/native observation exceeded its 15-second deadline.");
            Dispatcher.CurrentDispatcher.Pump();
            if (host.IsOpen)
            {
                host.Pump();
            }

            Thread.Sleep(ProbeScene.PollMilliseconds);
        }
    }

    /// <summary>Retains only a frame whose changed sequence and independent pixels match the requested camera phase.</summary>
    /// <param name="provider">The actual native provider.</param>
    /// <param name="source">The source belonging to the displayed control.</param>
    /// <param name="previous">The earlier frame sequence, or zero.</param>
    /// <param name="moved">Whether the shifted camera is requested.</param>
    /// <returns>An actual independently disposable native image lease.</returns>
    internal IViewportFrameLease Acquire(SoftwareViewportProvider provider, ViewportSceneSource source, ulong previous, bool moved)
    {
        IViewportFrameLease? acquired = null;
        Until(() =>
        {
            var candidate = provider.AcquireFrame(source, 1, 1);
            if (candidate is null)
            {
                return false;
            }

            var expected = moved ? default : new Color(byte.MaxValue, byte.MaxValue, 0, 0);
            if (candidate.Sequence != previous && ProbeChecks.PixelMatches(candidate, ProbeScene.Center, ProbeScene.Center, expected))
            {
                acquired = candidate;
                return true;
            }

            candidate.Dispose();
            return false;
        });
        return acquired ?? throw new InvalidOperationException("A successful frame wait did not retain a native image.");
    }
}
