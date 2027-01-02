// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;
using RPF.Platform.MacOS;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures managed panel preparation and acceptance without timing user input.</summary>
public class MacFileDialogBenchmarks
{
    /// <summary>The options reused across presentations.</summary>
    private FileDialog _dialog = null!;

    /// <summary>The local URLs after conversion to paths.</summary>
    private string[] _names = null!;

    /// <summary>Gets or sets whether to open several files instead of saving one.</summary>
    [Params(false, true)]
    public bool Multiple { get; set; }

    /// <summary>Prepares stable local paths outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int SelectionCount = 16;
        var folder = Environment.CurrentDirectory;
        _dialog = Multiple ? new OpenFileDialog { Multiselect = true } : new SaveFileDialog { CreateTestFile = false };
        _dialog.InitialDirectory = folder;
        _dialog.Filter = "Documents|*.txt;*.md|Images|*.jpg;*.png;*.gif|All files|*.*";
        _names = new string[Multiple ? SelectionCount : 1];
        Array.Fill(_names, Multiple ? typeof(FileDialog).Assembly.Location : Path.Combine(folder, "dialog-benchmark-output"));
    }

    /// <summary>Uses the existing native acceptance entry point alone.</summary>
    /// <returns>Whether the selection was accepted.</returns>
    [Benchmark(Baseline = true)]
    public bool Accept() => TryAcceptFromNative(_dialog, _names, 1, static _ => true, static _ => { });

    /// <summary>Includes the new managed startup and result mapping before acceptance.</summary>
    /// <returns>Whether the selection was accepted.</returns>
    [Benchmark]
    public bool PrepareAndAccept()
    {
        var filters = MacFileFilter.Parse(_dialog.Filter);
        var folder = MacFileFilter.StartDirectory(_dialog);
        var extensions = filters[0].AllowedExtensions(_dialog);
        return folder is not null && extensions.Length > 0 &&
            AcceptPlatformSelection(_dialog, _names, MacFileFilter.ResultIndex(0, _dialog.FilterIndex), Multiple ? true : null, static _ => true, static _ => { });
    }

    /// <summary>Calls the existing framework entry point without reflection.</summary>
    /// <param name="dialog">The model.</param>
    /// <param name="names">The paths.</param>
    /// <param name="index">The active filter.</param>
    /// <param name="confirm">The confirmation handler.</param>
    /// <param name="message">The warning handler.</param>
    /// <returns>The acceptance result.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "TryAcceptFromNative")]
    private static extern bool TryAcceptFromNative(FileDialog dialog, string[] names, int index, Func<string, bool> confirm, Action<string> message);

    /// <summary>Calls the platform acceptance entry point without reflection.</summary>
    /// <param name="dialog">The model.</param>
    /// <param name="names">The paths.</param>
    /// <param name="index">The active filter.</param>
    /// <param name="readOnly">The checkbox state.</param>
    /// <param name="confirm">The confirmation handler.</param>
    /// <param name="message">The warning handler.</param>
    /// <returns>The acceptance result.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "AcceptPlatformSelection")]
    private static extern bool AcceptPlatformSelection(FileDialog dialog, string[] names, int index, bool? readOnly, Func<string, bool> confirm, Action<string> message);
}
