// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Tracks independent held-key gestures and owns their seat and source identities.</summary>
/// <param name="retain">Retains a native object while its tuple has held keys.</param>
/// <param name="release">Releases a retained native object.</param>
internal sealed class GtkStartupSeatKeys(Action<nint> retain, Action<nint> release)
{
    /// <summary>The GDK keyboard input category.</summary>
    private const int KeyboardInputSource = 4;

    /// <summary>The GDK slave device kind.</summary>
    private const int SlaveDeviceType = 1;

    /// <summary>The GDK floating device kind used after removal.</summary>
    private const int FloatingDeviceType = 2;

    /// <summary>Held key bits indexed by retained seat and source keyboard identities.</summary>
    private readonly Dictionary<(nint Seat, nint Source), int> _held = [];

    /// <summary>Removed keyboard tombstones retained until the guard closes.</summary>
    private readonly HashSet<(nint Seat, nint Source)> _removed = [];

    /// <summary>Seats waiting for verified current keyboard focus.</summary>
    private readonly HashSet<nint> _awaiting = [];

    /// <summary>Gets whether any keyboard still has a guarded gesture.</summary>
    internal bool Any => _held.Count != 0 || _removed.Count != 0;

    /// <summary>Classifies native keyboard sources across device removal.</summary>
    /// <param name="deviceType">The GDK device type.</param>
    /// <param name="inputSource">The GDK input source category.</param>
    /// <param name="entering">Whether this is a current focus entry.</param>
    /// <returns>Whether the device can identify the keyboard event.</returns>
    internal static bool IsKeyboardSource(int deviceType, int inputSource, bool entering) =>
        inputSource == KeyboardInputSource && (deviceType == SlaveDeviceType || (!entering && deviceType == FloatingDeviceType));

    /// <summary>Marks a removal independently of queued key delivery.</summary>
    /// <param name="seat">The native seat.</param>
    /// <param name="source">The removed keyboard.</param>
    internal void DeviceRemoved(nint seat, nint source)
    {
        if (_removed.Contains((seat, source)))
        {
            return;
        }

        retain(seat);
        try
        {
            retain(source);
            try
            {
                _ = _removed.Add((seat, source));
                _ = _awaiting.Add(seat);
            }
            catch
            {
                _ = _removed.Remove((seat, source));
                release(source);
                throw;
            }
        }
        catch
        {
            release(seat);
            throw;
        }
    }

    /// <summary>Checks whether a seat is waiting for a current keyboard entry.</summary>
    /// <param name="seat">The native seat.</param>
    /// <returns>Whether presses on the seat must be consumed.</returns>
    internal bool IsAwaitingEntry(nint seat) => _awaiting.Contains(seat);

    /// <summary>Checks whether a retained source has been removed.</summary>
    /// <param name="seat">The native seat.</param>
    /// <param name="source">The source keyboard.</param>
    /// <returns>Whether the source is retired.</returns>
    internal bool IsRemoved(nint seat, nint source) => _removed.Contains((seat, source));

    /// <summary>Restores a seat after a verified current replacement keyboard enters.</summary>
    /// <param name="seat">The native seat.</param>
    /// <param name="source">The verified current keyboard.</param>
    internal void Enter(nint seat, nint source)
    {
        if (source == 0 || _removed.Contains((seat, source)))
        {
            return;
        }

        foreach (var identity in _held.Keys)
        {
            if (identity.Seat == seat && _removed.Contains(identity))
            {
                Leave(identity.Seat, identity.Source);
            }
        }

        _ = _awaiting.Remove(seat);
    }

    /// <summary>Checks one keyboard's held key.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="source">The native source keyboard identity.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Whether that keyboard holds that key.</returns>
    internal bool IsHeld(nint seat, nint source, int bit) => _held.TryGetValue((seat, source), out var held) && (held & bit) != 0;

    /// <summary>Checks a seat conservatively when an event has no trustworthy source.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Whether any retained source on that seat holds the key.</returns>
    internal bool IsHeld(nint seat, int bit)
    {
        foreach (var entry in _held)
        {
            if (entry.Key.Seat == seat && (entry.Value & bit) != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Records a consumed key, retaining both identities of a new tuple.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="source">The native source keyboard identity.</param>
    /// <param name="bit">The key bit.</param>
    internal void Press(nint seat, nint source, int bit)
    {
        var identity = (seat, source);
        if (_held.TryGetValue(identity, out var held))
        {
            _held[identity] = held | bit;
            return;
        }

        retain(seat);
        try
        {
            retain(source);
            try
            {
                _held.Add(identity, bit);
            }
            catch
            {
                release(source);
                throw;
            }
        }
        catch
        {
            release(seat);
            throw;
        }
    }

    /// <summary>Retires a released key without changing another source.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="source">The native source keyboard identity.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Whether the key was held.</returns>
    internal bool Release(nint seat, nint source, int bit)
    {
        var identity = (seat, source);
        if (!_held.TryGetValue(identity, out var held) || (held & bit) == 0)
        {
            return false;
        }

        held &= ~bit;
        if (held == 0)
        {
            Leave(seat, source);
        }
        else
        {
            _held[identity] = held;
        }

        return true;
    }

    /// <summary>Retires only the keyboard named by a real native leave.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="source">The native source keyboard identity.</param>
    internal void Leave(nint seat, nint source)
    {
        if (!_held.Remove((seat, source)))
        {
            return;
        }

        try
        {
            release(source);
        }
        finally
        {
            release(seat);
        }
    }

    /// <summary>Releases every retained identity when the chooser guard closes.</summary>
    internal void Clear()
    {
        Exception? failure = null;
        while (_held.Count != 0)
        {
            using var held = _held.GetEnumerator();
            _ = held.MoveNext();
            var identity = held.Current.Key;
            try
            {
                Leave(identity.Seat, identity.Source);
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }

        while (_removed.Count != 0)
        {
            using var removed = _removed.GetEnumerator();
            _ = removed.MoveNext();
            var identity = removed.Current;
            _ = _removed.Remove(identity);
            try
            {
                try
                {
                    release(identity.Source);
                }
                finally
                {
                    release(identity.Seat);
                }
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }

        _awaiting.Clear();
        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
