// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using Microsoft.Win32;
using RPF.Platform.MacOS;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures managed folder settings capture and acceptance without AppKit or disk I/O.</summary>
public class MacFolderOptionsBenchmarks
{
    /// <summary>The reusable dialog model.</summary>
    private readonly OpenFolderDialog _dialog = new() { Title = "Select folders", FolderName = "/Applications", Multiselect = true };

    /// <summary>The simulated panel result.</summary>
    private string[] _names = [];

    /// <summary>Gets or sets the number of selected directories.</summary>
    [Params(1, 8)]
    public int Folders { get; set; }

    /// <summary>Creates the paths before timing selection.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _names = new string[Folders];
        for (var index = 0; index < Folders; index++)
        {
            _names[index] = $"/Applications/Folder{index}";
        }
    }

    /// <summary>Captures the original options and persists client history.</summary>
    /// <returns>Whether the commit succeeded.</returns>
    [Benchmark(Baseline = true)]
    public bool Original()
    {
        var snapshot = new StartupOptions(_dialog.DereferenceLinks, _dialog.Multiselect, _dialog.ShowHiddenItems, _dialog.Title, _dialog.FolderName, _dialog.RootDirectory, _dialog.ClientGuid);
        var accepted = PresentationRuntime.CompleteFolderDialogSelection(_dialog, static () => true);
        GC.KeepAlive(snapshot);
        return accepted;
    }

    /// <summary>Captures panel settings and dispatches one notification per selection.</summary>
    /// <returns>Whether the commit succeeded.</returns>
    [Benchmark]
    public bool Complete() => new MacFolderOptions(_dialog).Complete(_dialog, _names, static () => true, GC.KeepAlive, CancellationToken.None);

    /// <summary>The original reference-type snapshot.</summary>
    /// <param name="DereferenceLinks">Whether directory links are resolved.</param>
    /// <param name="Multiselect">Whether multiple folders may be selected.</param>
    /// <param name="ShowHiddenItems">Whether hidden folders are shown.</param>
    /// <param name="Title">The panel title.</param>
    /// <param name="FolderName">The initial name entry.</param>
    /// <param name="RootDirectory">The optional navigation root.</param>
    /// <param name="Client">The captured history client.</param>
    private sealed record StartupOptions(bool DereferenceLinks, bool Multiselect, bool ShowHiddenItems, string Title, string FolderName, string RootDirectory, Guid? Client);
}
