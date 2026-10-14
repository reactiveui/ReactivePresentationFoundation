// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace NativeMediaProbe;

/// <summary>Synthesizes the original independent raw bytes and invokes genuine FFmpeg with the published fixture settings.</summary>
internal static class FixtureGenerator
{
    /// <summary>Generates correctness, performance, UHD budget or exact raw color fixtures without Python.</summary>
    /// <param name="options">The output directory, kind and optional FFmpeg executable.</param>
    internal static void Run(Options options)
    {
        var kind = options.Value("kind", "correctness");
        ProbeSupport.Require(kind is "correctness" or "perf" or "budget" or "raw", "Unknown fixture kind.");
        _ = Directory.CreateDirectory(options.Fixture);
        var ffmpeg = options.Value("ffmpeg", "ffmpeg");
        if (kind is "correctness" or "raw")
        {
            Raw(options.Fixture);
        }

        if (kind == "correctness")
        {
            Generate(ffmpeg, options.Fixture, "video.mkv", ["-f", "lavfi", "-i", "testsrc2=size=96x64:rate=30000/1001:duration=1.2", "-an", "-c:v", "ffv1", "-threads", "1"]);
            Generate(ffmpeg, options.Fixture, "long-video.mkv", ["-f", "lavfi", "-i", "testsrc2=size=160x90:rate=60:duration=5", "-an", "-c:v", "ffv1", "-threads", "1"]);
            Generate(ffmpeg, options.Fixture, "audio.wav", ["-f", "lavfi", "-i", "sine=frequency=1000:sample_rate=48000:duration=1.2", "-ac", "2", "-c:a", "pcm_s16le"]);
            Generate(ffmpeg, options.Fixture, "av.mkv", ["-f", "lavfi", "-i", "testsrc2=size=96x64:rate=30:duration=1.2", "-f", "lavfi", "-i", "sine=frequency=1000:sample_rate=48000:duration=1.2", "-ac", "2", "-c:v", "ffv1", "-threads", "1", "-c:a", "pcm_s16le", "-shortest"]);
            File.WriteAllBytes(Path.Combine(options.Fixture, "corrupt.bin"), Encoding.UTF8.GetBytes("RPF independently authored invalid media fixture\n"));
            Generate(ffmpeg, options.Fixture, "rgba.mkv", ["-f", "rawvideo", "-pixel_format", "rgba", "-video_size", "64x16", "-framerate", "1", "-i", Path.Combine(options.Fixture, "rgba.raw"), "-frames:v", "1", "-c:v", "ffv1", "-level", "3", "-pix_fmt", "bgra", "-threads", "1"]);
            Generate(ffmpeg, options.Fixture, "limited709.mkv", ["-f", "rawvideo", "-pixel_format", "yuv420p", "-video_size", "64x16", "-framerate", "1", "-color_range", "tv", "-colorspace", "bt709", "-color_trc", "bt709", "-color_primaries", "bt709", "-i", Path.Combine(options.Fixture, "limited709.raw"), "-frames:v", "1", "-c:v", "ffv1", "-color_range", "tv", "-colorspace", "bt709", "-color_trc", "bt709", "-color_primaries", "bt709", "-threads", "1"]);
        }

        if (kind is "perf" or "budget")
        {
            string[] geometries = kind == "budget" ? ["3840x2160"] : ["1280x720", "1920x1080", "3840x2160"];
            foreach (var geometry in geometries)
            {
                Generate(ffmpeg, options.Fixture, $"{geometry}.mkv", ["-f", "lavfi", "-i", $"testsrc2=size={geometry}:rate=30:duration=3", "-an", "-c:v", "ffv1", "-threads", "1"]);
                if (kind == "perf")
                {
                    Generate(ffmpeg, options.Fixture, $"{geometry}.mp4", ["-f", "lavfi", "-i", $"testsrc2=size={geometry}:rate=30:duration=3", "-an", "-c:v", "libx264", "-preset", "fast", "-crf", "20", "-threads", "4", "-pix_fmt", "yuv420p", "-movflags", "+faststart"]);
                }
            }
        }

        var files = new List<object>();
        foreach (var path in Directory.GetFiles(options.Fixture))
        {
            using var stream = File.OpenRead(path);
            files.Add(new { path, bytes = stream.Length, sha256 = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant() });
        }

        ProbeSupport.Write(new { kind, directory = options.Fixture, fixtures = files, limits = "Independently synthesized fixtures; encoded hashes depend on the installed FFmpeg build. This is not native playback validation." });
    }

    /// <summary>Writes exactly the original RGBA and planar limited BT.709 raw inputs.</summary>
    /// <param name="directory">The output directory.</param>
    private static void Raw(string directory)
    {
        const int Width = 64;
        const int Height = 16;
        const int Channels = 4;
        const int StripeWidth = 16;
        byte[][] rgba = [[255, 0, 0, 255], [0, 255, 0, 128], [0, 0, 255, 0], [17, 33, 65, 77]];
        byte[][] yuv = [[16, 128, 128], [235, 128, 128], [63, 102, 240], [173, 42, 26]];
        var color = new byte[Width * Height * Channels];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                rgba[x / StripeWidth].CopyTo(color, ((y * Width) + x) * Channels);
            }
        }

        var planes = new byte[Width * Height + 2 * (Width / 2) * (Height / 2)];
        var offset = 0;
        for (var channel = 0; channel < 3; channel++)
        {
            var width = channel == 0 ? Width : Width / 2;
            var height = channel == 0 ? Height : Height / 2;
            var stripe = channel == 0 ? StripeWidth : StripeWidth / 2;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    planes[offset++] = yuv[x / stripe][channel];
                }
            }
        }

        File.WriteAllBytes(Path.Combine(directory, "rgba.raw"), color);
        File.WriteAllBytes(Path.Combine(directory, "limited709.raw"), planes);
    }

    /// <summary>Executes the real FFmpeg binary with literal argument-list entries and no shell interpolation.</summary>
    /// <param name="executable">The genuine installed FFmpeg.</param>
    /// <param name="directory">The output directory.</param>
    /// <param name="filename">The fixture output.</param>
    /// <param name="arguments">The published exact encoder settings.</param>
    private static void Generate(string executable, string directory, string filename, string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardError = true };
        foreach (var argument in new[] { "-hide_banner", "-loglevel", "error", "-y" })
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var output = Path.Combine(directory, filename);
        start.ArgumentList.Add(output);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not execute FFmpeg.");
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(120_000))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException($"FFmpeg fixture generation exceeded 120 seconds for {filename}.");
        }

        ProbeSupport.Require(process.ExitCode == 0 && File.Exists(output) && new FileInfo(output).Length != 0, $"FFmpeg failed for {filename}: {error.GetAwaiter().GetResult()}");
    }
}
