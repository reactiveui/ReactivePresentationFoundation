// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Exposes the source-linked custom-place probe to the benchmark project.</summary>
public sealed class GtkPlaceBenchmarkAdapter
{
    /// <summary>The preconstructed caller collection.</summary>
    private readonly FileDialogCustomPlace[] _places;

    /// <summary>The cached chooser-state callback.</summary>
    private readonly Func<bool> _canContinue;

    /// <summary>The state returned by the chooser-state callback.</summary>
    private bool _open;

    /// <summary>Initializes a new instance of the <see cref="GtkPlaceBenchmarkAdapter"/> class.</summary>
    /// <param name="count">The number of custom places.</param>
    public GtkPlaceBenchmarkAdapter(int count)
    {
        _places = new FileDialogCustomPlace[count];
        _canContinue = IsOpen;
        for (var i = 0; i < count; i++)
        {
            _places[i] = new("fixture");
        }
    }

    /// <summary>Runs the real probe until a result is available or closure is observed.</summary>
    /// <param name="open">Whether the chooser remains open.</param>
    public void Run(bool open)
    {
        _open = open;
        using var probe = new GtkFolderCustomPlacesProbe(_places, directoryExists: static _ => true, canContinue: _canContinue);
        if (open)
        {
            while (!probe.TryTake(out _))
            {
                _ = Thread.Yield();
            }
        }
    }

    /// <summary>Reports the current chooser state.</summary>
    /// <returns>Whether the chooser is open.</returns>
    private bool IsOpen() => _open;
}
