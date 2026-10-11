// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Media.Animation;

/// <summary>Controls a root leaf clock on its owning dispatcher.</summary>
public sealed class ClockController : DispatcherObject
{
    /// <summary>Stores the clock controlled by this owner-thread object.</summary>
    private readonly Clock _clock;

    /// <summary>Initializes a new instance of the <see cref="ClockController"/> class.</summary>
    /// <param name="clock">The clock to operate on.</param>
    internal ClockController(Clock clock) => _clock = clock;

    /// <summary>Gets the controlled clock.</summary>
    public Clock Clock
    {
        get
        {
            _clock.VerifyAccess();
            return _clock;
        }
    }

    /// <summary>Gets or sets a nonnegative finite multiplier for timeline speed.</summary>
    public double SpeedRatio
    {
        get => _clock.InteractiveSpeed;
        set => _clock.SetInteractiveSpeed(value);
    }

    /// <summary>Restarts the clock, including its begin delay.</summary>
    public void Begin() => _clock.Begin();

    /// <summary>Pauses timing without changing the current value.</summary>
    public void Pause() => _clock.Pause();

    /// <summary>Stops and detaches the clock from animated properties.</summary>
    public void Remove() => _clock.Remove();

    /// <summary>Resumes timing from the held time.</summary>
    public void Resume() => _clock.Resume();

    /// <summary>Seeks at the next dispatcher animation tick.</summary>
    /// <param name="offset">The offset from the requested origin.</param>
    /// <param name="origin">The seek reference point.</param>
    public void Seek(TimeSpan offset, TimeSeekOrigin origin) => _clock.Seek(offset, origin, false);

    /// <summary>Seeks and publishes the new value immediately.</summary>
    /// <param name="offset">The offset from the requested origin.</param>
    /// <param name="origin">The seek reference point.</param>
    public void SeekAlignedToLastTick(TimeSpan offset, TimeSeekOrigin origin) => _clock.Seek(offset, origin, true);

    /// <summary>Moves to the end of a finite active interval.</summary>
    public void SkipToFill() => _clock.SkipToFill();

    /// <summary>Stops timing and restores animated properties' base values.</summary>
    public void Stop() => _clock.Stop();
}
