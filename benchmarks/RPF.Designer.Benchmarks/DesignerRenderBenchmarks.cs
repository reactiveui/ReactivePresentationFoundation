// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using BenchmarkDotNet.Attributes;
using RPF.Designer.Host;

namespace RPF.Designer.Benchmarks;

/// <summary>Measures the real designer build, temporary directory lifetime, and render path.</summary>
[WarmupCount(5)]
[IterationCount(15)]
public class DesignerRenderBenchmarks
{
    /// <summary>The isolated synthetic project directory.</summary>
    private string _project = null!;

    /// <summary>The prepared preview request.</summary>
    private RenderRequest _request = null!;

    /// <summary>The reused designer session.</summary>
    private DesignerSession _session = null!;

    /// <summary>Gets or sets the number of ordinary XAML children in the preview.</summary>
    [Params(1, 16)]
    public int Elements { get; set; }

    /// <summary>Creates project metadata and XAML outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _project = Directory.CreateTempSubdirectory("rpf-designer-benchmark-").FullName;
        var projectFile = Path.Combine(_project, "Preview.csproj");
        File.WriteAllText(projectFile, "<Project><PropertyGroup><AssemblyName>RpfDesignerBenchmark</AssemblyName></PropertyGroup></Project>");

        var xaml = new StringBuilder("""
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    x:Class="RpfDesignerBenchmark.MainWindow"><StackPanel>
            """);
        for (var index = 0; index < Elements; index++)
        {
            _ = xaml.Append("<TextBlock Text=\"Item ").Append(index).Append("\" />");
        }

        _ = xaml.Append("</StackPanel></Window>");
        _request = new()
        {
            Xaml = xaml.ToString(),
            ProjectDirectory = _project,
            FilePath = Path.Combine(_project, "Preview.xaml"),
        };
        _session = new();
        var warmup = _session.Handle(_request);
        if (!warmup.Ok)
        {
            throw new InvalidOperationException($"Designer warmup failed: {string.Join(" | ", warmup.Diagnostics)}");
        }
    }

    /// <summary>Compiles and renders a preview using the real designer entry point.</summary>
    /// <returns>The rendered preview response.</returns>
    [Benchmark]
    public RenderResponse Render() => _session.Handle(_request);

    /// <summary>Removes only this benchmark's synthetic project.</summary>
    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(_project, recursive: true);
}
