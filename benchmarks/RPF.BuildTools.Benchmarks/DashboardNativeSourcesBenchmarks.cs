// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using BenchmarkDotNet.Attributes;

namespace RPF.BuildTools.Benchmarks;

/// <summary>Measures the native dashboard's real linked-source copy entry point.</summary>
[WarmupCount(5)]
[IterationCount(15)]
public class DashboardNativeSourcesBenchmarks
{
    /// <summary>The repository sample directory name.</summary>
    private const string Samples = "samples";

    /// <summary>The repository validation directory name.</summary>
    private const string Validation = "validation";

    /// <summary>The content of synthetic project files.</summary>
    private const string EmptyProject = "<Project />";

    /// <summary>The isolated synthetic repository root.</summary>
    private string _repositoryRoot = null!;

    /// <summary>The synthetic native dashboard's sample directory.</summary>
    private string _baselineSamples = null!;

    /// <summary>Gets or sets the number of linked C# inputs in addition to a validation asset.</summary>
    [Params(1, 26)]
    public int LinkedSources { get; set; }

    /// <summary>Prepares a complete small dashboard source fixture outside the measured copy.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var scratch = Directory.CreateTempSubdirectory("rpf-buildtools-benchmark-").FullName;
        _repositoryRoot = Path.Combine(scratch, "source");
        _baselineSamples = Path.Combine(scratch, "baseline", "dashboard", Samples);
        var project = Path.Combine(_repositoryRoot, Samples, "OperationsDashboard", "OperationsDashboard.App", "OperationsDashboard.App.csproj.before");
        var document = new StringBuilder("<Project><ItemGroup>");
        for (var index = 0; index < LinkedSources; index++)
        {
            var name = $"Item{index:D2}.cs";
            _ = document.Append("<Compile Include=\"../../Linked/").Append(name).Append("\" />");
            Write(Path.Combine(_repositoryRoot, Samples, "Linked", name), $"internal static class Item{index:D2} {{ }}");
        }

        _ = document.Append("<None Include=\"../../../validation/IccMatrixProfile/Genuine/Profile.icc\" />");
        _ = document.Append("</ItemGroup></Project>");
        Write(project, document.ToString());
        Write(Path.Combine(_repositoryRoot, Validation, "IccMatrixProfile", "Genuine", "Profile.icc"), "synthetic-profile");

        // DashboardNativeSources.Copy also copies these fixed native-baseline dependencies.
        Write(Path.Combine(_repositoryRoot, Samples, "CompatibilityControls", "CompatibilityControls.csproj.before"), EmptyProject);
        Write(Path.Combine(_repositoryRoot, Samples, "CompatibilityControls", "Themes", "Colors.xaml"), "<ResourceDictionary />");
        Write(Path.Combine(_repositoryRoot, Samples, "Directory.Build.props"), EmptyProject);
        Write(Path.Combine(_repositoryRoot, Validation, "BitmapSignedComponentResources", "BitmapSignedComponentResources.csproj"), EmptyProject);
        Write(Path.Combine(_repositoryRoot, Validation, "BitmapSignedComponentResources", "SignedBitmapMarker.cs"), "// synthetic");
        Write(Path.Combine(_repositoryRoot, Validation, "BitmapSourcePixelOracle", "ApplicationBitmap.g.resources"), "synthetic-resource");
        Write(Path.Combine(_repositoryRoot, "build", "keys", "microsoft-wpf-public.snk"), "synthetic-key");
    }

    /// <summary>Copies linked inputs and fixed native dependencies to the baseline workspace.</summary>
    [Benchmark]
    public void Copy() => DashboardNativeSources.Copy(_repositoryRoot, _baselineSamples);

    /// <summary>Removes the benchmark's own scratch directory after all measured copies.</summary>
    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(Path.GetDirectoryName(_repositoryRoot)!, recursive: true);

    /// <summary>Writes one synthetic fixture file and creates its parent directory.</summary>
    /// <param name="path">The synthetic file path.</param>
    /// <param name="content">The synthetic file content.</param>
    private static void Write(string path, string content)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
