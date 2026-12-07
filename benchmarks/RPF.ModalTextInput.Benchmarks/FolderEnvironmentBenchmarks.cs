// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using BenchmarkDotNet.Attributes;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures entered-folder resolution with and without an environment token.</summary>
public class FolderEnvironmentBenchmarks
{
    /// <summary>The isolated process environment variable used by this benchmark.</summary>
    private const string Variable = "RPF_FOLDER_BENCHMARK_ROOT";

    /// <summary>The existing folder selected by both cases.</summary>
    private string _folder = null!;

    /// <summary>The selected name supplied to the dialog.</summary>
    private string _entry = null!;

    /// <summary>The previous environment value.</summary>
    private string? _previous;

    /// <summary>Gets or sets whether the entered name contains an environment token.</summary>
    [Params(false, true)]
    public bool Token { get; set; }

    /// <summary>Prepares an existing folder and the process-local variable outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _folder = Path.GetTempPath();
        _previous = Environment.GetEnvironmentVariable(Variable);
        Environment.SetEnvironmentVariable(Variable, _folder);
        _entry = Token ? $"%{Variable}%" : _folder;
    }

    /// <summary>Restores the process-local variable after the benchmark.</summary>
    [GlobalCleanup]
    public void Cleanup() => Environment.SetEnvironmentVariable(Variable, _previous);

    /// <summary>Resolves an entered name through the real folder dialog state.</summary>
    /// <returns>The resolved folder paths.</returns>
    [Benchmark]
    public string[] Resolve()
    {
        var state = new FolderDialogNameState(string.Empty, _folder);
        state.EntryChanged(_entry, _folder);
        if (!state.TryResolve(_folder, [], out var names))
        {
            throw new InvalidOperationException("The benchmark folder could not be resolved.");
        }

        return names;
    }
}
