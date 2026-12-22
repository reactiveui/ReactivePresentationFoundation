// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Media.FFmpeg;

namespace RPF.Media.Decoder.Tests;

/// <summary>Generates short test clips with the ffmpeg command line and removes them afterwards.</summary>
internal sealed class ClipFixture : IDisposable
{
    /// <summary>The frames per second of generated video.</summary>
    internal const int FramesPerSecond = 30;

    /// <summary>The length of generated clips in seconds.</summary>
    internal const int Seconds = 2;

    /// <summary>The generated picture width.</summary>
    internal const int Width = 320;

    /// <summary>The generated picture height.</summary>
    internal const int Height = 180;

    /// <summary>The width of the large clip, whose file is bigger than a network read buffer.</summary>
    internal const int LargeWidth = 640;

    /// <summary>The video source, which is a test pattern.</summary>
    private const string VideoSource = "-f lavfi -i testsrc=duration=2:size=320x180:rate=30";

    /// <summary>The large video source, whose random pixels make the file bigger than the network read buffer.</summary>
    private const string LargeVideoSource = "-f lavfi -i color=c=black:s=640x360:d=2:r=30 -vf geq=random(1)*255:128:128";

    /// <summary>The audio source, which is a sine tone.</summary>
    private const string AudioSource = "-f lavfi -i sine=frequency=440:duration=2";

    /// <summary>The video encoder settings; a keyframe every half second lets seek tests land on distinct positions.</summary>
    private const string VideoCodec = "-c:v libx264 -pix_fmt yuv420p -g 15";

    /// <summary>The longest time allowed for generating a clip.</summary>
    private static readonly TimeSpan GenerationTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The directory holding the clips.</summary>
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-media-{Guid.NewGuid():N}");

    /// <summary>Gets the path of a clip with video and audio.</summary>
    internal string AudioVideoPath => Path.Combine(_directory, "av.mp4");

    /// <summary>Gets the path of a clip with video only.</summary>
    internal string VideoOnlyPath => Path.Combine(_directory, "video.mp4");

    /// <summary>Gets the path of a video-only clip larger than the network read buffer, with its index at the end of the file.</summary>
    internal string LargePath => Path.Combine(_directory, "large.mp4");

    /// <summary>Gets the path of an audio-only waveform file, which can be read from the front without seeking.</summary>
    internal string WavePath => Path.Combine(_directory, "tone.wav");

    /// <summary>Gets the path of a file that is not media.</summary>
    internal string TextPath => Path.Combine(_directory, "note.txt");

    /// <inheritdoc />
    public void Dispose()
    {
        if (!Directory.Exists(_directory))
        {
            return;
        }

        Directory.Delete(_directory, true);
    }

    /// <summary>Creates the clips if ffmpeg and its libraries are available.</summary>
    /// <returns>The fixture, or null when the machine cannot decode media.</returns>
    internal static async Task<ClipFixture?> TryCreateAsync()
    {
        if (!FFmpegLibraries.TryInitialize())
        {
            return null;
        }

        ClipFixture fixture = new();
        _ = Directory.CreateDirectory(fixture._directory);
        await File.WriteAllTextAsync(fixture.TextPath, "not media");
        var made = await RunAsync($"-v error -y {VideoSource} {AudioSource} {VideoCodec} -c:a aac \"{fixture.AudioVideoPath}\"")
            && await RunAsync($"-v error -y {VideoSource} {VideoCodec} \"{fixture.VideoOnlyPath}\"")
            && await RunAsync($"-v error -y {LargeVideoSource} -c:v libx264 -crf 28 -pix_fmt yuv420p -g 15 \"{fixture.LargePath}\"")
            && await RunAsync($"-v error -y {AudioSource} \"{fixture.WavePath}\"");
        if (made)
        {
            return fixture;
        }

        fixture.Dispose();
        return null;
    }

    /// <summary>Generates a video-only ASF with a timed caption for public player tests.</summary>
    /// <returns>The path to the clip, owned by this fixture.</returns>
    internal async Task<string> CreateCaptionedVideoAsync()
    {
        var path = Path.Combine(_directory, "captioned.asf");
        var generated = await RunAsync($"-v error -y {VideoSource} -c:v msmpeg4v2 -pix_fmt yuv420p \"{path}\"");
        await Assert.That(generated).IsTrue();
        await AsfScriptCommandTests.AddCaptionAsync(path);
        return path;
    }

    /// <summary>Runs ffmpeg.</summary>
    /// <param name="arguments">The command line.</param>
    /// <returns>Whether it exited successfully.</returns>
    private static async Task<bool> RunAsync(string arguments)
    {
        ProcessStartInfo start = new("ffmpeg", arguments) { UseShellExecute = false, RedirectStandardError = true };
        using CancellationTokenSource timeout = new(GenerationTimeout);
        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return false;
            }

#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            return status.Signal is null && status.ExitCode == 0;
#else
            await process.WaitForExitAsync(timeout.Token);
            return process.ExitCode == 0;
#endif
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
