// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures insertion checks on empty list scopes.</summary>
public class EmptyListInsertionBenchmarks
{
    /// <summary>The retained list scope.</summary>
    private List? _list;

    /// <summary>Creates the document outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var document = new FlowDocument();
        _list = new();
        document.Blocks.Add(_list);
    }

    /// <summary>Reads the real public insertion predicate.</summary>
    /// <returns>Whether the empty list admits insertion.</returns>
    [Benchmark]
    public bool IsInsertionPosition() => _list!.ContentStart.IsAtInsertionPosition;
}
