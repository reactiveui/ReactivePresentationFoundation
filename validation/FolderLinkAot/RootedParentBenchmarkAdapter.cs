// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Exposes rooted parent resolution to the benchmark project.</summary>
public sealed class RootedParentBenchmarkAdapter
{
    /// <summary>The first literal parent.</summary>
    private const string First = "C:\\parent";

    /// <summary>The second literal parent.</summary>
    private const string Second = "C:\\parent\\child";

    /// <summary>The invalid later component.</summary>
    private const string Invalid = "C:\\parent\\child\\bad:first";

    /// <summary>The following valid place.</summary>
    private const string Next = "/rpf-next-place";

    /// <summary>The valid control selector.</summary>
    private const string Control = "control";

    /// <summary>Whether the first parent exists.</summary>
    private readonly bool _firstExists;

    /// <summary>Whether the second parent exists.</summary>
    private readonly bool _secondExists;

    /// <summary>The GTK descriptors.</summary>
    private readonly FileDialogCustomPlace[] _places;

    /// <summary>The shared descriptor.</summary>
    private readonly FolderDialogPlaceSnapshot _snapshot;

    /// <summary>The cached GTK lookup.</summary>
    private readonly Func<string, bool> _exists;

    /// <summary>The cached shared lookup.</summary>
    private readonly Func<string?, string?, System.Runtime.ExceptionServices.ExceptionDispatchInfo?, Func<bool>, string?> _resolve;

    /// <summary>Initializes a new instance of the <see cref="RootedParentBenchmarkAdapter"/> class.</summary>
    /// <param name="mode">The selected parent availability.</param>
    public RootedParentBenchmarkAdapter(string mode)
    {
        _firstExists = mode is "missing-second" or "existing" or Control;
        _secondExists = mode is "missing-first" or "existing" or Control;
        var path = mode == Control ? Second : Invalid;
        _places = [new(path), new(Next)];
        _snapshot = new(Guid.Empty, path, null);
        _exists = Exists;
        _resolve = Resolve;
    }

    /// <summary>Runs the shared resolver and reports whether it avoided an exception.</summary>
    /// <returns>Whether resolution did not throw.</returns>
    public bool RunShared()
    {
        try
        {
            _ = FolderDialogPlaces.ResolveCancellable(_snapshot, "/rpf-current", null, static () => false, resolvePath: _resolve);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Runs the production GTK worker and reports whether it avoided an exception.</summary>
    /// <returns>Whether the probe did not throw.</returns>
    public bool RunGtk()
    {
        using var probe = new GtkFolderCustomPlacesProbe(_places, directoryExists: _exists);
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

    /// <summary>Checks one fixture path.</summary>
    /// <param name="path">The requested path.</param>
    /// <returns>Whether the path exists in the fixture.</returns>
    private bool Exists(string path) => path switch
    {
        First => _firstExists,
        Second => _secondExists,
        Next => true,
        _ => false,
    };

    /// <summary>Resolves one fixture path.</summary>
    /// <param name="path">The requested path.</param>
    /// <param name="current">The captured directory.</param>
    /// <param name="error">The captured directory error.</param>
    /// <param name="cancelled">The cancellation check.</param>
    /// <returns>The path when it exists.</returns>
    private string? Resolve(string? path, string? current, System.Runtime.ExceptionServices.ExceptionDispatchInfo? error, Func<bool> cancelled)
        => path is not null && Exists(path) ? path : null;
}
