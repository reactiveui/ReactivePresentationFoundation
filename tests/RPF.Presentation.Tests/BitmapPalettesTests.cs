// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks every predefined palette against the colors captured from serviced WPF 10.0.13.</summary>
public sealed class BitmapPalettesTests
{
    /// <summary>Bounds a worker observation if a regression blocks palette access.</summary>
    private const int WorkerTimeoutSeconds = 30;

    /// <summary>Checks the complete public property inventory and every ARGB value in its original order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllPublicPropertiesMatchEveryWpfColorInOrder()
    {
        using var snapshot = await ReadSnapshotAsync();
        var expected = snapshot.RootElement;
        var properties = typeof(BitmapPalettes).GetProperties(BindingFlags.Public | BindingFlags.Static);
        var readers = GetPaletteReaders();
        await Assert.That(expected.GetProperty("runtimeVersion").GetString()).IsEqualTo("10.0.13");
        await Assert.That(properties.Length).IsEqualTo(expected.GetProperty("propertyCount").GetInt32());
        await Assert.That(properties.Length).IsEqualTo(readers.Length);
        await Assert.That(typeof(BitmapPalettes).IsAbstract && typeof(BitmapPalettes).IsSealed).IsTrue();
        await Assert.That(typeof(BitmapPalette).BaseType!.FullName).IsEqualTo(expected.GetProperty("paletteBaseType").GetString());

        var propertyIndex = 0;
        foreach (var entry in expected.GetProperty("palettes").EnumerateArray())
        {
            var name = entry.GetProperty("name").GetString()!;
            var property = typeof(BitmapPalettes).GetProperty(name, BindingFlags.Public | BindingFlags.Static)!;
            await Assert.That(property.PropertyType).IsEqualTo(typeof(BitmapPalette));
            await Assert.That(property.CanRead).IsTrue();
            await Assert.That(property.CanWrite).IsFalse();
            await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
            var reader = readers[propertyIndex];
            propertyIndex++;
            await Assert.That(reader.Name).IsEqualTo(name);
            var colors = reader.Read().Colors;
            await Assert.That(colors.Count).IsEqualTo(entry.GetProperty("count").GetInt32()).Because(name);
            var index = 0;
            foreach (var expectedColor in entry.GetProperty(nameof(colors)).EnumerateArray())
            {
                var color = colors[index];
                var argb = string.Create(CultureInfo.InvariantCulture, $"{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");
                await Assert.That(argb).IsEqualTo(expectedColor.GetString()).Because($"{name}[{index}]");
                index++;
            }

            await Assert.That(index).IsEqualTo(colors.Count).Because(name);
        }
    }

    /// <summary>Checks repeated reads and every pair of properties, including separate opaque and transparent variants.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedInstancesHaveExactlyTheWpfAliases()
    {
        using var snapshot = await ReadSnapshotAsync();
        var aliases = new HashSet<string>(StringComparer.Ordinal);
        foreach (var alias in snapshot.RootElement.GetProperty(nameof(aliases)).EnumerateArray())
        {
            _ = aliases.Add(alias.GetString()!);
        }

        var readers = GetPaletteReaders();
        var palettes = new BitmapPalette[readers.Length];
        for (var index = 0; index < readers.Length; index++)
        {
            palettes[index] = readers[index].Read();
        }

        for (var first = 0; first < readers.Length; first++)
        {
            await Assert.That(ReferenceEquals(palettes[first], readers[first].Read())).IsTrue().Because(readers[first].Name);
            await Assert.That(ReferenceEquals(palettes[first].Colors, palettes[first].Colors)).IsTrue().Because(readers[first].Name);
            for (var second = first + 1; second < readers.Length; second++)
            {
                var pair = $"{readers[first].Name}={readers[second].Name}";
                await Assert.That(ReferenceEquals(palettes[first], palettes[second])).IsEqualTo(aliases.Contains(pair)).Because(pair);
            }
        }
    }

    /// <summary>Checks both collection interfaces reject mutation and a foreign thread can read the complete collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryPaletteHasAnImmutableCrossThreadReadableColorCollection()
    {
        foreach (var reader in GetPaletteReaders())
        {
            var palette = reader.Read();
            var colors = palette.Colors;
            var original = CopyColors(colors);
            await Assert.That(colors.GetType()).IsEqualTo(typeof(ReadOnlyCollection<Color>));
            await Assert.That(colors.IsReadOnly).IsTrue();
            var list = (IList)colors;
            await Assert.That(list.IsReadOnly).IsTrue();
            await Assert.That(list.IsFixedSize).IsTrue();
            await Assert.That(() => colors[0] = Colors.Red).Throws<NotSupportedException>();
            await Assert.That(() => colors.Add(Colors.Red)).Throws<NotSupportedException>();
            await Assert.That(() => colors.Insert(0, Colors.Red)).Throws<NotSupportedException>();
            await Assert.That(() => colors.Remove(colors[0])).Throws<NotSupportedException>();
            await Assert.That(() => colors.RemoveAt(0)).Throws<NotSupportedException>();
            await Assert.That(colors.Clear).Throws<NotSupportedException>();
            await Assert.That(() => list[0] = Colors.Red).Throws<NotSupportedException>();
            await Assert.That(() => list.Add(Colors.Red)).Throws<NotSupportedException>();
            await Assert.That(() => list.Insert(0, Colors.Red)).Throws<NotSupportedException>();
            await Assert.That(() => list.Remove(list[0])).Throws<NotSupportedException>();
            await Assert.That(() => list.RemoveAt(0)).Throws<NotSupportedException>();
            await Assert.That(list.Clear).Throws<NotSupportedException>();
            await Assert.That(CopyColors(colors).AsSpan().SequenceEqual(original)).IsTrue().Because(reader.Name);

            var completion = new TaskCompletionSource<Color[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    completion.SetResult(CopyColors(reader.Read().Colors));
                }
                catch (Exception exception)
                {
                    completion.SetException(exception);
                }
            }) { IsBackground = true };
            thread.Start();
            var otherColors = await completion.Task.WaitAsync(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
            await Assert.That(otherColors.AsSpan().SequenceEqual(original)).IsTrue().Because(reader.Name);
        }
    }

    /// <summary>Copies every collection entry through its supported read-only interface.</summary>
    /// <param name="colors">The immutable collection to read.</param>
    /// <returns>A complete independent copy of the collection.</returns>
    private static Color[] CopyColors(IList<Color> colors)
    {
        var copy = new Color[colors.Count];
        colors.CopyTo(copy, 0);
        return copy;
    }

    /// <summary>Provides compile-time coverage of each public predefined palette getter.</summary>
    /// <returns>The property names and their corresponding getters, in ordinal name order.</returns>
    private static (string Name, Func<BitmapPalette> Read)[] GetPaletteReaders() =>
    [
        (nameof(BitmapPalettes.BlackAndWhite), static () => BitmapPalettes.BlackAndWhite),
        (nameof(BitmapPalettes.BlackAndWhiteTransparent), static () => BitmapPalettes.BlackAndWhiteTransparent),
        (nameof(BitmapPalettes.Gray16), static () => BitmapPalettes.Gray16),
        (nameof(BitmapPalettes.Gray16Transparent), static () => BitmapPalettes.Gray16Transparent),
        (nameof(BitmapPalettes.Gray256), static () => BitmapPalettes.Gray256),
        (nameof(BitmapPalettes.Gray256Transparent), static () => BitmapPalettes.Gray256Transparent),
        (nameof(BitmapPalettes.Gray4), static () => BitmapPalettes.Gray4),
        (nameof(BitmapPalettes.Gray4Transparent), static () => BitmapPalettes.Gray4Transparent),
        (nameof(BitmapPalettes.Halftone125), static () => BitmapPalettes.Halftone125),
        (nameof(BitmapPalettes.Halftone125Transparent), static () => BitmapPalettes.Halftone125Transparent),
        (nameof(BitmapPalettes.Halftone216), static () => BitmapPalettes.Halftone216),
        (nameof(BitmapPalettes.Halftone216Transparent), static () => BitmapPalettes.Halftone216Transparent),
        (nameof(BitmapPalettes.Halftone252), static () => BitmapPalettes.Halftone252),
        (nameof(BitmapPalettes.Halftone252Transparent), static () => BitmapPalettes.Halftone252Transparent),
        (nameof(BitmapPalettes.Halftone256), static () => BitmapPalettes.Halftone256),
        (nameof(BitmapPalettes.Halftone256Transparent), static () => BitmapPalettes.Halftone256Transparent),
        (nameof(BitmapPalettes.Halftone27), static () => BitmapPalettes.Halftone27),
        (nameof(BitmapPalettes.Halftone27Transparent), static () => BitmapPalettes.Halftone27Transparent),
        (nameof(BitmapPalettes.Halftone64), static () => BitmapPalettes.Halftone64),
        (nameof(BitmapPalettes.Halftone64Transparent), static () => BitmapPalettes.Halftone64Transparent),
        (nameof(BitmapPalettes.Halftone8), static () => BitmapPalettes.Halftone8),
        (nameof(BitmapPalettes.Halftone8Transparent), static () => BitmapPalettes.Halftone8Transparent),
        (nameof(BitmapPalettes.WebPalette), static () => BitmapPalettes.WebPalette),
        (nameof(BitmapPalettes.WebPaletteTransparent), static () => BitmapPalettes.WebPaletteTransparent),
    ];

    /// <summary>Loads the genuine WPF fixture from an explicit override, copied output, or the current repository checkout.</summary>
    /// <returns>The parsed immutable snapshot.</returns>
    private static async Task<JsonDocument> ReadSnapshotAsync()
    {
        var explicitPath = Environment.GetEnvironmentVariable("RPF_WPF_PALETTE_SNAPSHOT");
        if (!string.IsNullOrEmpty(explicitPath))
        {
            return JsonDocument.Parse(await File.ReadAllTextAsync(explicitPath));
        }

        var copiedPath = Path.Combine(AppContext.BaseDirectory, "wpf-10.0.13-palettes.json");
        if (File.Exists(copiedPath))
        {
            return JsonDocument.Parse(await File.ReadAllTextAsync(copiedPath));
        }

        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "validation", "BitmapPalettesOracle", "wpf-10.0.13-palettes.json");
                if (File.Exists(path))
                {
                    return JsonDocument.Parse(await File.ReadAllTextAsync(path));
                }
            }
        }

        throw new FileNotFoundException("Set RPF_WPF_PALETTE_SNAPSHOT to the genuine WPF 10.0.13 palette fixture when running outside the checkout.");
    }
}
