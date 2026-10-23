// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.Rust.Audio.CoreAudio;
using RPF.Media.Rust.Audio.Pulse;
using RPF.Media.Rust.Audio.WinMm;

namespace RPF.Media.Rust.Audio;

/// <summary>Opens the audio device of the current operating system.</summary>
internal static class AudioSinkFactory
{
    /// <summary>Opens the default output device.</summary>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">No desktop audio output device could be opened.</exception>
    internal static IAudioSink Open()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return new WinMmSink();
            }

            return OperatingSystem.IsMacOS() ? new CoreAudioSink() : new PulseSink();
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            throw new InvalidOperationException("No desktop audio output device", error);
        }
    }
}
