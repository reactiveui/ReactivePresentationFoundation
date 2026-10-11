// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Reports the commands of an ASF file when the playing position reaches their presentation times.</summary>
/// <param name="commands">The commands in presentation order.</param>
internal sealed class AsfScriptCommandTimeline(AsfScriptCommand[] commands)
{
    /// <summary>The index of the next command that has not been reported.</summary>
    private int _next;

    /// <summary>The traversal of the last position seen.</summary>
    private ulong _traversal;

    /// <summary>Whether a position was seen.</summary>
    private bool _started;

    /// <summary>Moves the timeline to a position and collects the commands that became due; a new traversal (a seek) skips the commands it passes.</summary>
    /// <param name="traversal">The traversal of the snapshot.</param>
    /// <param name="positionTicks">The presentation position in ticks.</param>
    /// <param name="playing">Whether the media plays; paused media reports nothing.</param>
    /// <param name="due">Receives the due commands in order.</param>
    internal void Advance(ulong traversal, long positionTicks, bool playing, List<AsfScriptCommand> due)
    {
        if (!_started || traversal != _traversal)
        {
            _started = true;
            _traversal = traversal;
            _next = FirstAfter(positionTicks);
            return;
        }

        if (!playing)
        {
            return;
        }

        while (_next < commands.Length && commands[_next].Ticks <= positionTicks)
        {
            due.Add(commands[_next]);
            _next++;
        }
    }

    /// <summary>Finds the index of the first command after a position; commands at the position are still due.</summary>
    /// <param name="positionTicks">The position in ticks.</param>
    /// <returns>The index of the first later command.</returns>
    private int FirstAfter(long positionTicks)
    {
        var index = 0;
        while (index < commands.Length && commands[index].Ticks < positionTicks)
        {
            index++;
        }

        return index;
    }
}
