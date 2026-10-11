// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Xml;
using BenchmarkDotNet.Attributes;

namespace RPF.Xaml.Compiler.Benchmarks;

/// <summary>Measures the compiler's real XML-to-XAML parse entry point.</summary>
[WarmupCount(5)]
[IterationCount(15)]
public class XamlDocumentBenchmarks
{
    /// <summary>The valid page prepared before each benchmark case.</summary>
    private string _valid = null!;

    /// <summary>The DTD-bearing page prepared before each benchmark case.</summary>
    private string _doctype = null!;

    /// <summary>Gets or sets the number of ordinary child elements in a page.</summary>
    [Params(1, 32, 256)]
    public int ChildCount { get; set; }

    /// <summary>Prepares representative page sizes outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var page = new StringBuilder("<Page>");
        for (var index = 0; index < ChildCount; index++)
        {
            _ = page.Append("<TextBlock Text=\"ordinary text\" />");
        }

        _ = page.Append("</Page>");
        _valid = page.ToString();
        _doctype = $"<!DOCTYPE Page [<!ENTITY item \"ordinary text\">]>{_valid}";
    }

    /// <summary>Parses an ordinary page.</summary>
    /// <returns>The parsed root.</returns>
    [Benchmark]
    public object ParseValid() => XamlDocument.Parse(_valid);

    /// <summary>Parses a page with a DTD, returning whether the reader rejected it.</summary>
    /// <returns>True when the DTD is rejected.</returns>
    [Benchmark]
    public bool ParseDoctype()
    {
        try
        {
            _ = XamlDocument.Parse(_doctype);
            return false;
        }
        catch (XmlException)
        {
            return true;
        }
    }
}
