// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.

namespace System.Windows.Input;

/// <summary>Converts command names using standard command lookup.</summary>
public sealed partial class CommandConverter
{
    /// <summary>Looks up a standard Media command.</summary>
    /// <param name="name">The command name.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand? GetMediaCommand(string name) => name switch
    {
        "Play" => MediaCommands.Play,
        "Pause" => MediaCommands.Pause,
        "Stop" => MediaCommands.Stop,
        "Record" => MediaCommands.Record,
        "NextTrack" => MediaCommands.NextTrack,
        "PreviousTrack" => MediaCommands.PreviousTrack,
        "FastForward" => MediaCommands.FastForward,
        "Rewind" => MediaCommands.Rewind,
        "ChannelUp" => MediaCommands.ChannelUp,
        "ChannelDown" => MediaCommands.ChannelDown,
        "TogglePlayPause" => MediaCommands.TogglePlayPause,
        "IncreaseVolume" => MediaCommands.IncreaseVolume,
        "DecreaseVolume" => MediaCommands.DecreaseVolume,
        "MuteVolume" => MediaCommands.MuteVolume,
        "IncreaseTreble" => MediaCommands.IncreaseTreble,
        "DecreaseTreble" => MediaCommands.DecreaseTreble,
        "IncreaseBass" => MediaCommands.IncreaseBass,
        "DecreaseBass" => MediaCommands.DecreaseBass,
        "BoostBass" => MediaCommands.BoostBass,
        "IncreaseMicrophoneVolume" => MediaCommands.IncreaseMicrophoneVolume,
        "DecreaseMicrophoneVolume" => MediaCommands.DecreaseMicrophoneVolume,
        "MuteMicrophoneVolume" => MediaCommands.MuteMicrophoneVolume,
        "ToggleMicrophoneOnOff" => MediaCommands.ToggleMicrophoneOnOff,
        "Select" => MediaCommands.Select,
        _ => null
    };
}
