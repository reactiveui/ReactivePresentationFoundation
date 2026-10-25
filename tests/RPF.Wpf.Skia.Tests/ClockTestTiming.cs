// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Publishes real dispatcher frames using a deterministic monotonic time provider.</summary>
internal sealed class ClockTestTiming : IDisposable
{
    /// <summary>The dispatcher thread's previous ambient dispatcher.</summary>
    private readonly object? _previousDispatcher;

    /// <summary>The isolated dispatcher used by this scenario.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The independently constructed monotonic time source.</summary>
    private readonly ManualTimeProvider _time = new();

    /// <summary>Initializes a new instance of the <see cref="ClockTestTiming"/> class.</summary>
    public ClockTestTiming()
    {
        var current = typeof(Dispatcher).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!;
        _previousDispatcher = current.GetValue(null);
        _dispatcher = new(_time);
        current.SetValue(null, _dispatcher);
    }

    /// <summary>Shuts down the scenario dispatcher and restores its predecessor.</summary>
    public void Dispose()
    {
        _dispatcher.InvokeShutdown();
        typeof(Dispatcher).GetField("_current", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, _previousDispatcher);
    }

    /// <summary>Advances and pumps one genuine scheduler frame.</summary>
    internal void Frame()
    {
        _time.Advance();
        _dispatcher.Pump();
    }

    /// <summary>Removes a clock and publishes its deferred detachment on a scheduler frame.</summary>
    /// <param name="clock">The clock to detach from its animated resource.</param>
    internal void Remove(AnimationClock clock)
    {
        clock.Controller!.Remove();
        Frame();
    }

    /// <summary>Provides deterministic time independently of dispatcher ownership.</summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        /// <summary>The frame interval exceeds the shared animation timer cadence.</summary>
        private const int FrameMilliseconds = 17;

        /// <summary>The manually advanced timestamp.</summary>
        private long _ticks;

        /// <summary>Gets the timestamp frequency in ticks per second.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Gets the current deterministic timestamp.</summary>
        /// <returns>The monotonic timestamp.</returns>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances time by one animation frame.</summary>
        internal void Advance() => _ticks += TimeSpan.FromMilliseconds(FrameMilliseconds).Ticks;
    }
}
