// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures public enumeration of an explicit regular font file.</summary>
public class FontLocationBenchmarks
{
    /// <summary>Number of repetitions for separate EventPipe captures.</summary>
    private const int ProfileIterations = 20_000;

    /// <summary>Requests per trace for warmed installed-family matching.</summary>
    private const int MatchingIterations = 200_000;

    /// <summary>The installed family selected during setup.</summary>
    private FontFamily _installed = new("Arial");

    /// <summary>The regular font location used by the picker.</summary>
    private string _font = string.Empty;

    /// <summary>A directory containing two separate copies of the same face.</summary>
    private DirectoryInfo? _folder;

    /// <summary>Repeats the operations for sampling outside the timing runs.</summary>
    /// <returns>A checksum of the results.</returns>
    public static int Profile()
    {
        var benchmark = new FontLocationBenchmarks();
        benchmark.Setup();
        var result = 0;
        for (var i = 0; i < ProfileIterations; i++)
        {
            result += benchmark.CountFaces() + benchmark.EnumerateFaces() + benchmark.CountDuplicateFaces();
        }

        for (var i = 0; i < MatchingIterations; i++)
        {
            result += (int)benchmark.ResolveOblique();
        }

        benchmark.Cleanup();
        return result;
    }

    /// <summary>Warms the file cache before enumeration.</summary>
    [GlobalSetup]
    public void Setup()
    {
        string[] paths =
        [
            @"C:\Windows\Fonts\arial.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/dejavu/DejaVuSans.ttf",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        for (var i = 0; i < paths.Length; i++)
        {
            if (File.Exists(paths[i]))
            {
                var location = new Uri(paths[i]);
                _font = location.AbsoluteUri;
                _installed = new(new GlyphTypeface(location).FamilyNames![System.Globalization.CultureInfo.GetCultureInfo("en-US")]);
                _folder = Directory.CreateTempSubdirectory("rpf-picker-");
                File.Copy(paths[i], Path.Combine(_folder.FullName, "first.ttf"));
                File.Copy(paths[i], Path.Combine(_folder.FullName, "second.ttf"));
                _ = ResolveOblique();
                _ = CountFaces();
                return;
            }
        }

        throw new FileNotFoundException("No regular font fixture was found.");
    }

    /// <summary>Removes the two font copies from the benchmark directory.</summary>
    [GlobalCleanup]
    public void Cleanup() => _folder?.Delete(recursive: true);

    /// <summary>Counts all styles for both sources of the same family.</summary>
    /// <returns>The number of faces.</returns>
    [Benchmark]
    public int CountDuplicateFaces() => Fonts.GetTypefaces(new Uri(_folder!.FullName + Path.DirectorySeparatorChar)).Count;

    /// <summary>Resolves an oblique request in an installed family with physical italic and upright faces.</summary>
    /// <returns>The simulation flags of the selected face.</returns>
    [Benchmark]
    public StyleSimulations ResolveOblique()
    {
        var typeface = new Typeface(_installed, System.Windows.FontStyles.Oblique, System.Windows.FontWeights.Normal, System.Windows.FontStretches.Normal);
        return typeface.TryGetGlyphTypeface(out var glyph) ? glyph.StyleSimulations : throw new InvalidOperationException("Expected a physical face.");
    }

    /// <summary>Counts the entries available to a font picker.</summary>
    /// <returns>The number of faces.</returns>
    [Benchmark]
    public int CountFaces() => Fonts.GetTypefaces(_font).Count;

    /// <summary>Reads every available style and weight.</summary>
    /// <returns>A checksum of the face traits.</returns>
    [Benchmark]
    public int EnumerateFaces()
    {
        var result = 0;
        foreach (var face in Fonts.GetTypefaces(_font))
        {
            result += face.Weight.ToOpenTypeWeight() + face.Style.GetHashCode();
        }

        return result;
    }
}
