// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using BenchmarkDotNet.Attributes;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures folder selection reconciliation across a navigation notification.</summary>
public class FolderMixedSelectionBenchmarks
{
    /// <summary>The previously displayed folder.</summary>
    private string _oldFolder = null!;

    /// <summary>The newly displayed folder.</summary>
    private string _newFolder = null!;

    /// <summary>The previous selection.</summary>
    private string[] _previous = null!;

    /// <summary>The reported selection.</summary>
    private string[] _reported = null!;

    /// <summary>Gets or sets the number of newly selected children.</summary>
    [Params(1, 4, 16)]
    public int Children { get; set; }

    /// <summary>Gets or sets whether the report includes a previous-folder path.</summary>
    [Params(false, true)]
    public bool Mixed { get; set; }

    /// <summary>Prepares stable paths outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _oldFolder = Path.Combine(Path.GetTempPath(), "rpf-selection-benchmark", "old");
        _newFolder = Path.Combine(Path.GetTempPath(), "rpf-selection-benchmark", "new");
        _previous = [Path.Combine(_oldFolder, "previous")];
        _reported = new string[Children + (Mixed ? 1 : 0)];
        for (var index = 0; index < Children; index++)
        {
            _reported[index] = Path.Combine(_newFolder, $"child-{index}");
        }

        if (Mixed)
        {
            _reported[^1] = _previous[0];
        }
    }

    /// <summary>Runs the actual managed state transitions for a chooser selection report.</summary>
    /// <returns>The resulting entry text.</returns>
    [Benchmark]
    public string ReconcileSelection()
    {
        var state = new FolderDialogNameState(string.Empty, _oldFolder, multiselect: true, trackStaleSelection: true);
        state.SelectionChanged(_oldFolder, _previous);
        state.FolderChanged(_newFolder);
        state.SelectionChanged(_newFolder, _reported);
        return state.Text;
    }
}
