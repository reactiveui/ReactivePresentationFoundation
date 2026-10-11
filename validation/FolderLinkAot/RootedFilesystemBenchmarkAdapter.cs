// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Exercises rooted-drive parent checks against real Unix directories.</summary>
public sealed class RootedFilesystemBenchmarkAdapter : IDisposable
{
    /// <summary>The first literal parent name.</summary>
    private const string First = "C:\\rpf-parent";

    /// <summary>The second literal parent name.</summary>
    private const string Second = "C:\\rpf-parent\\child";

    /// <summary>The invalid descendant spelling.</summary>
    private const string Invalid = "C:\\rpf-parent\\child\\bad:first";

    /// <summary>The valid control selector.</summary>
    private const string Control = "control";

    /// <summary>The fixture's captured directory.</summary>
    private readonly string _root;

    /// <summary>The absolute control path.</summary>
    private readonly string _control;

    /// <summary>The detached shared descriptor.</summary>
    private readonly FolderDialogPlaceSnapshot _snapshot;

    /// <summary>The GTK descriptors.</summary>
    private readonly FileDialogCustomPlace[] _places;

    /// <summary>Initializes a new instance of the <see cref="RootedFilesystemBenchmarkAdapter"/> class.</summary>
    /// <param name="mode">The selected parent availability.</param>
    public RootedFilesystemBenchmarkAdapter(string mode)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("The fixture requires Unix literal colon and backslash names.");
        }

        _root = Directory.CreateTempSubdirectory("rpf-parent-bench-").FullName;
        _control = Path.Combine(_root, Second);
        if (mode is "missing-second" or "existing" or Control)
        {
            _ = Directory.CreateDirectory(Path.Combine(_root, First));
        }

        if (mode is "missing-first" or "existing" or Control)
        {
            _ = Directory.CreateDirectory(_control);
        }

        var path = mode == Control ? Second : Invalid;
        _snapshot = new(Guid.Empty, path, null);
        _places = [new(path), new(_root)];
    }

    /// <summary>Runs the real shared filesystem resolver.</summary>
    /// <returns>Zero for a skipped place, one for the control, or minus one for an invalid place.</returns>
    public int RunShared()
    {
        try
        {
            var result = FolderDialogPlaces.ResolveCancellable(_snapshot, _root, null, static () => false);
            if (result is null)
            {
                return 0;
            }

            return string.Equals(result, _control, StringComparison.Ordinal) ? 1 : throw new InvalidOperationException("Unexpected resolved path.");
        }
        catch (ArgumentException exception) when (exception.HResult == unchecked((int)0x80070057))
        {
            return -1;
        }
    }

    /// <summary>Runs the production GTK worker with real filesystem lookups.</summary>
    /// <returns>Zero for a skipped place, one for the control, or minus one for an invalid place.</returns>
    public int RunGtk()
    {
        using var probe = new GtkFolderCustomPlacesProbe(_places, useCapturedDirectory: true, capturedDirectory: _root);
        try
        {
            string[] paths;
            while (!probe.TryTake(out paths))
            {
                _ = Thread.Yield();
            }

            if (paths.Length == 1 && string.Equals(paths[0], _root, StringComparison.Ordinal))
            {
                return 0;
            }

            if (paths.Length == 2 && string.Equals(paths[0], _control, StringComparison.Ordinal) && string.Equals(paths[1], _root, StringComparison.Ordinal))
            {
                return 1;
            }

            throw new InvalidOperationException("Unexpected GTK shortcut order.");
        }
        catch (ArgumentException exception) when (exception.HResult == unchecked((int)0x80070057))
        {
            return -1;
        }
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_root, recursive: true);
}
