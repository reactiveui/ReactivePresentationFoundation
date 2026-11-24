// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Tracks independent held-key gestures and owns their seat identities.</summary>
/// <param name="retain">Retains a seat while its first key is held.</param>
/// <param name="release">Releases a seat after its final key is retired.</param>
internal sealed class GtkStartupSeatKeys(Action<nint> retain, Action<nint> release)
{
    /// <summary>Held key bits indexed by retained seat identity.</summary>
    private readonly Dictionary<nint, int> _held = [];

    /// <summary>Gets whether any seat still has a guarded gesture.</summary>
    internal bool Any => _held.Count != 0;

    /// <summary>Checks one seat's held key.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Whether that seat holds that key.</returns>
    internal bool IsHeld(nint seat, int bit) => _held.TryGetValue(seat, out var held) && (held & bit) != 0;

    /// <summary>Records a consumed key, retaining a newly tracked seat.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="bit">The key bit.</param>
    internal void Press(nint seat, int bit)
    {
        if (!_held.TryGetValue(seat, out var held))
        {
            retain(seat);
            try
            {
                _held.Add(seat, bit);
            }
            catch
            {
                release(seat);
                throw;
            }

            return;
        }

        _held[seat] = held | bit;
    }

    /// <summary>Retires a released key without changing another seat.</summary>
    /// <param name="seat">The native seat identity.</param>
    /// <param name="bit">The key bit.</param>
    /// <returns>Whether the key was held.</returns>
    internal bool Release(nint seat, int bit)
    {
        if (!_held.TryGetValue(seat, out var held) || (held & bit) == 0)
        {
            return false;
        }

        held &= ~bit;
        if (held == 0)
        {
            Leave(seat);
        }
        else
        {
            _held[seat] = held;
        }

        return true;
    }

    /// <summary>Retires a seat's gestures at a real native keyboard leave.</summary>
    /// <param name="seat">The native seat identity.</param>
    internal void Leave(nint seat)
    {
        if (!_held.Remove(seat))
        {
            return;
        }

        release(seat);
    }

    /// <summary>Releases every remaining seat when the chooser guard closes.</summary>
    internal void Clear()
    {
        foreach (var seat in _held.Keys)
        {
            release(seat);
        }

        _held.Clear();
    }
}
