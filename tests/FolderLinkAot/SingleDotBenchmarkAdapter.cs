// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Exposes real single-place resolution to the benchmark project.</summary>
public sealed class SingleDotBenchmarkAdapter
{
    /// <summary>The preconstructed custom place.</summary>
    private readonly FileDialogCustomPlace[] _places;

    /// <summary>The matching shared resolver input.</summary>
    private readonly FolderDialogPlaceSnapshot _snapshot;

    /// <summary>The configured Desktop fixture root.</summary>
    private readonly string _desktop;

    /// <summary>The cached known-folder resolver.</summary>
    private readonly Func<Environment.SpecialFolder, string> _knownFolder;

    /// <summary>Initializes a new instance of the <see cref="SingleDotBenchmarkAdapter"/> class.</summary>
    /// <param name="path">The supplied custom-place path.</param>
    public SingleDotBenchmarkAdapter(string path)
    {
        _places = [new(path)];
        _snapshot = new(Guid.Empty, path, null);
        _desktop = Path.GetPathRoot(Environment.CurrentDirectory)!;
        _knownFolder = GetDesktop;
    }

    /// <summary>Runs a complete GTK probe and reports whether it succeeded.</summary>
    /// <returns>False when the place is rejected.</returns>
    public bool RunGtk()
    {
        using var probe = new GtkFolderCustomPlacesProbe(_places, directoryExists: static _ => true);
        try
        {
            while (!probe.TryTake(out _))
            {
                _ = Thread.Yield();
            }

            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Runs the shared resolver without filesystem I/O.</summary>
    /// <returns>False when the place is rejected.</returns>
    public bool RunShared()
    {
        try
        {
            _ = FolderDialogPlaces.ResolveCancellable(_snapshot, _desktop, null, static () => false, _knownFolder, static (path, _, _, _) => path);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Gets the shared result for benchmark setup verification.</summary>
    /// <returns>The resolved path.</returns>
    public string? InspectShared() => FolderDialogPlaces.ResolveCancellable(
        _snapshot,
        _desktop,
        null,
        static () => false,
        _knownFolder,
        static (path, _, _, _) => path);

    /// <summary>Gets the GTK results for benchmark setup verification.</summary>
    /// <returns>The ordered resolved paths.</returns>
    public string[] InspectGtk()
    {
        using var probe = new GtkFolderCustomPlacesProbe(_places, directoryExists: static _ => true);
        string[] paths;
        while (!probe.TryTake(out paths))
        {
            _ = Thread.Yield();
        }

        return paths;
    }

    /// <summary>Returns the prepared Desktop path.</summary>
    /// <param name="folder">The requested known folder.</param>
    /// <returns>The fixture root.</returns>
    private string GetDesktop(Environment.SpecialFolder folder) => _desktop;
}
