// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Text.Json;

namespace BitmapPalettesOracle;

/// <summary>Reproduces the genuine WPF palette snapshot.</summary>
internal static class Program
{
    /// <summary>Provides the stable readable snapshot formatting.</summary>
    private static readonly JsonSerializerOptions SnapshotOptions = new() { WriteIndented = true };

    /// <summary>Writes the observations into the requested output directory.</summary>
    /// <param name="args">No arguments are accepted.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task Main(string[] args)
    {
        if (args.Length != 0)
        {
            throw new ArgumentException("No output path is accepted.", nameof(args));
        }

        var outputDirectory = Directory.CreateTempSubdirectory("rpf-palettes-").FullName;
        await using var standardOutput = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        await standardOutput.WriteLineAsync(outputDirectory);
        var snapshot = await PaletteProbe.CaptureAsync();
        var snapshotPath = Path.Combine(outputDirectory, "wpf-10.0.13-palettes.json");
        var json = snapshot.ToJsonString(SnapshotOptions).Replace("\r\n", "\n", StringComparison.Ordinal);
        await using var stream = new FileStream(snapshotPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync($"{json}\n");
    }
}
