// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Rebuilds an installed font catalog containing copies of the four built-in composite fonts.</summary>
public class SystemCompositeCatalogBenchmarks
{
    /// <summary>The catalog test seam, bound once outside the measured operation.</summary>
    private Action<IReadOnlyList<string>?> _useDirectories = null!;

    /// <summary>The temporary font directory.</summary>
    private string _folder = string.Empty;

    /// <summary>The directory list reused for every catalog construction.</summary>
    private string[] _directories = [];

    /// <summary>Gets or sets the number of other composite families alongside the four installed copies.</summary>
    [Params(0, 32)]
    public int CustomFamilies { get; set; }

    /// <summary>Writes representative installed composite files and initializes built-in data.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var catalog = typeof(Fonts).Assembly.GetType("System.Windows.Media.SystemFontCatalog", throwOnError: true)!;
        _useDirectories = catalog.GetMethod("UseDirectories", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Action<IReadOnlyList<string>?>>();
        _folder = Path.Combine(Path.GetTempPath(), $"rpf-composite-benchmark-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(_folder);
        _directories = [_folder];
        string[] names = ["Global User Interface", "Global Monospace", "Global Sans Serif", "Global Serif"];
        for (var i = 0; i < names.Length + CustomFamilies; i++)
        {
            var name = i < names.Length ? names[i] : $"Rpf Custom {i}";
            File.WriteAllText(Path.Combine(_folder, $"{i:D3}.compositefont"), $$"""
                <FontFamily xmlns="http://schemas.microsoft.com/winfx/2006/xaml/composite-font"
                            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                            xmlns:s="clr-namespace:System;assembly=mscorlib" Baseline="0.5" LineSpacing="1">
                  <FontFamily.FamilyNames><s:String x:Key="en-US">{{name}}</s:String></FontFamily.FamilyNames>
                  <FontFamily.FamilyTypefaces><FamilyTypeface Weight="Normal" /></FontFamily.FamilyTypefaces>
                  <FontFamily.FamilyMaps><FontFamilyMap Target="Arial" /></FontFamily.FamilyMaps>
                </FontFamily>
                """);
        }

        _ = EnumerateInstalledComposites();
    }

    /// <summary>Rebuilds the catalog and enumerates the public family and typeface collections.</summary>
    /// <returns>The total collection sizes.</returns>
    [Benchmark]
    public int EnumerateInstalledComposites()
    {
        _useDirectories(_directories);
        return Fonts.SystemFontFamilies.Count + Fonts.SystemTypefaces.Count;
    }

    /// <summary>Restores the platform catalog and deletes the temporary files.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _useDirectories(null);
        Directory.Delete(_folder, recursive: true);
    }
}
