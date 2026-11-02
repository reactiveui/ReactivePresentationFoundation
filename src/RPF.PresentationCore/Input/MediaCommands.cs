// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides the standard media commands, such as play, pause, volume and track changes.</summary>
public static class MediaCommands
{
    /// <summary>Gets the command that boosts the bass level.</summary>
    public static RoutedUICommand BoostBass { get; } = new("Boost Bass", nameof(BoostBass), typeof(MediaCommands), new());

    /// <summary>Gets the command that moves to the next channel down.</summary>
    public static RoutedUICommand ChannelDown { get; } = new("Channel Down", nameof(ChannelDown), typeof(MediaCommands), new());

    /// <summary>Gets the command that moves to the next channel up.</summary>
    public static RoutedUICommand ChannelUp { get; } = new("Channel Up", nameof(ChannelUp), typeof(MediaCommands), new());

    /// <summary>Gets the command that decreases the bass level.</summary>
    public static RoutedUICommand DecreaseBass { get; } = new("Decrease Bass", nameof(DecreaseBass), typeof(MediaCommands), new());

    /// <summary>Gets the command that decreases the microphone volume.</summary>
    public static RoutedUICommand DecreaseMicrophoneVolume { get; } = new("Decrease Microphone Volume", nameof(DecreaseMicrophoneVolume), typeof(MediaCommands), new());

    /// <summary>Gets the command that decreases the treble level.</summary>
    public static RoutedUICommand DecreaseTreble { get; } = new("Decrease Treble", nameof(DecreaseTreble), typeof(MediaCommands), new());

    /// <summary>Gets the command that decreases the volume.</summary>
    public static RoutedUICommand DecreaseVolume { get; } = new("Decrease Volume", nameof(DecreaseVolume), typeof(MediaCommands), new() { new KeyGesture(Key.VolumeDown) });

    /// <summary>Gets the command that fast forwards playback.</summary>
    public static RoutedUICommand FastForward { get; } = new("Fast Forward", nameof(FastForward), typeof(MediaCommands), new());

    /// <summary>Gets the command that increases the bass level.</summary>
    public static RoutedUICommand IncreaseBass { get; } = new("Increase Bass", nameof(IncreaseBass), typeof(MediaCommands), new());

    /// <summary>Gets the command that increases the microphone volume.</summary>
    public static RoutedUICommand IncreaseMicrophoneVolume { get; } = new("Increase Microphone Volume", nameof(IncreaseMicrophoneVolume), typeof(MediaCommands), new());

    /// <summary>Gets the command that increases the treble level.</summary>
    public static RoutedUICommand IncreaseTreble { get; } = new("Increase Treble", nameof(IncreaseTreble), typeof(MediaCommands), new());

    /// <summary>Gets the command that increases the volume.</summary>
    public static RoutedUICommand IncreaseVolume { get; } = new("Increase Volume", nameof(IncreaseVolume), typeof(MediaCommands), new() { new KeyGesture(Key.VolumeUp) });

    /// <summary>Gets the command that mutes the microphone.</summary>
    public static RoutedUICommand MuteMicrophoneVolume { get; } = new("Mute Microphone Volume", nameof(MuteMicrophoneVolume), typeof(MediaCommands), new());

    /// <summary>Gets the command that mutes the volume.</summary>
    public static RoutedUICommand MuteVolume { get; } = new("Mute Volume", nameof(MuteVolume), typeof(MediaCommands), new() { new KeyGesture(Key.VolumeMute) });

    /// <summary>Gets the command that moves to the next track.</summary>
    public static RoutedUICommand NextTrack { get; } = new("Next Track", nameof(NextTrack), typeof(MediaCommands), new() { new KeyGesture(Key.MediaNextTrack) });

    /// <summary>Gets the command that pauses playback.</summary>
    public static RoutedUICommand Pause { get; } = new("Pause", nameof(Pause), typeof(MediaCommands), new());

    /// <summary>Gets the command that starts playback.</summary>
    public static RoutedUICommand Play { get; } = new("Play", nameof(Play), typeof(MediaCommands), new());

    /// <summary>Gets the command that moves to the previous track.</summary>
    public static RoutedUICommand PreviousTrack { get; } = new("Previous Track", nameof(PreviousTrack), typeof(MediaCommands), new() { new KeyGesture(Key.MediaPreviousTrack) });

    /// <summary>Gets the command that records media.</summary>
    public static RoutedUICommand Record { get; } = new("Record", nameof(Record), typeof(MediaCommands), new());

    /// <summary>Gets the command that rewinds playback.</summary>
    public static RoutedUICommand Rewind { get; } = new("Rewind", nameof(Rewind), typeof(MediaCommands), new());

    /// <summary>Gets the command that selects the media item.</summary>
    public static RoutedUICommand Select { get; } = new("Select", nameof(Select), typeof(MediaCommands), new());

    /// <summary>Gets the command that stops playback.</summary>
    public static RoutedUICommand Stop { get; } = new("Stop", nameof(Stop), typeof(MediaCommands), new() { new KeyGesture(Key.MediaStop) });

    /// <summary>Gets the command that toggles the microphone on or off.</summary>
    public static RoutedUICommand ToggleMicrophoneOnOff { get; } = new("Toggle Microphone On Off", nameof(ToggleMicrophoneOnOff), typeof(MediaCommands), new());

    /// <summary>Gets the command that toggles between playing and pausing.</summary>
    public static RoutedUICommand TogglePlayPause { get; } = new("Toggle Play Pause", nameof(TogglePlayPause), typeof(MediaCommands), new() { new KeyGesture(Key.MediaPlayPause) });
}
