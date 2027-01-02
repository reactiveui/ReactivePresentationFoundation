// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using BenchmarkDotNet.Attributes;

namespace RPF.Xaml.Compiler.Benchmarks;

/// <summary>Measures code generation for a page whose elements use static resources.</summary>
[WarmupCount(5)]
[IterationCount(15)]
public class XamlStaticResourceBenchmarks
{
    /// <summary>The parsed page prepared before each benchmark case.</summary>
    private XamlElement _page = null!;

    /// <summary>Gets or sets the number of elements that use a static resource.</summary>
    [Params(1, 32, 256)]
    public int ElementCount { get; set; }

    /// <summary>Gets or sets a value indicating whether each element also declares resources of its own.</summary>
    [Params(false, true)]
    public bool OwnResources { get; set; }

    /// <summary>Prepares representative page sizes outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var page = new StringBuilder("""
            <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <StackPanel.Resources><SolidColorBrush x:Key="Accent" Color="Red" /></StackPanel.Resources>
            """);
        var element = OwnResources
            ? "<Border Background=\"{StaticResource Accent}\"><Border.Resources><SolidColorBrush x:Key=\"Edge\" Color=\"Blue\" /></Border.Resources></Border>"
            : "<Border Background=\"{StaticResource Accent}\" />";
        for (var index = 0; index < ElementCount; index++)
        {
            _ = page.Append(element);
        }

        _ = page.Append("</StackPanel>");
        _page = XamlDocument.Parse(page.ToString());
    }

    /// <summary>Generates the page's initialization code.</summary>
    /// <returns>The generated source.</returns>
    [Benchmark]
    public string EmitPage()
    {
        var emitter = new XamlEmitter(new("Page.xaml"));
        _ = emitter.Emit(_page, "this", false);
        return emitter.CompleteInitialization();
    }
}
