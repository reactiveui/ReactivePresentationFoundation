// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup.Localizer;
using BenchmarkDotNet.Attributes;
using RPF.Baml;
using RPF.Baml.Tests;

namespace RPF.BamlLocalization.Benchmarks;

/// <summary>Measures reading BAML that uses a shared property owner across multiple elements.</summary>
public class BamlReadBenchmarks
{
    /// <summary>The stream bytes prepared outside the benchmark.</summary>
    private byte[] _document = [];

    /// <summary>Gets or sets the number of localized elements.</summary>
    [Params(10, 200)]
    public int ButtonCount { get; set; }

    /// <summary>Gets or sets whether the property owner is defined by a type record.</summary>
    [Params(false, true)]
    public bool ExplicitOwner { get; set; }

    /// <summary>Creates a document with either known or explicitly mapped content properties.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var document = new BamlTestDocument().Start();
        if (ExplicitOwner)
        {
            _ = document.Add(BamlRecordType.AssemblyInfo, [0], typeof(ContentControl).Assembly.FullName!);
            _ = document.Add(BamlRecordType.TypeInfo, [0, 0], typeof(ContentControl).FullName!);
            _ = document.Add(BamlRecordType.AttributeInfo, [0, 0, 0], nameof(ContentControl.Content));
        }

        _ = document.Element("System.Windows.Controls.StackPanel");
        for (var index = 0; index < ButtonCount; index++)
        {
            _ = document.Element("System.Windows.Controls.Button", $"Button_{index}");
            if (ExplicitOwner)
            {
                _ = document.Add(BamlRecordType.Property, [0], "Hello");
            }
            else
            {
                _ = document.Property("ContentControl_Content", "Hello");
            }

            _ = document.EndElement();
        }

        _document = document.EndElement().End().ToBytes();
    }

    /// <summary>Reads all records and constructs the localizer tree.</summary>
    /// <returns>The new localizer.</returns>
    [Benchmark]
    public BamlLocalizer Read()
    {
        using var input = new MemoryStream(_document, writable: false);
        return new(input);
    }
}
