// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Invokes the shared custom-place resolver without filesystem I/O.</summary>
public sealed class NestedPlaceBenchmarkAdapter
{
    /// <summary>The prepared custom-place snapshot.</summary>
    private readonly FolderDialogPlaceSnapshot _snapshot;

    /// <summary>The deterministic Desktop path.</summary>
    private readonly string _desktop;

    /// <summary>The cached known-folder callback.</summary>
    private readonly Func<Environment.SpecialFolder, string> _knownFolder;

    /// <summary>Initializes a new instance of the <see cref="NestedPlaceBenchmarkAdapter"/> class.</summary>
    /// <param name="path">The relative custom-place input.</param>
    public NestedPlaceBenchmarkAdapter(string path)
    {
        _snapshot = new(Guid.Empty, path, null);
        _desktop = Path.GetPathRoot(Environment.CurrentDirectory)!;
        _knownFolder = GetDesktop;
    }

    /// <summary>Resolves the prepared input with a deterministic path callback.</summary>
    /// <returns>The resolved path, or null when the place is skipped.</returns>
    public string? Run() => FolderDialogPlaces.ResolveCancellable(_snapshot, _desktop, null, static () => false, _knownFolder, static (path, _, _, _) => path);

    /// <summary>Returns the fixture Desktop path.</summary>
    /// <param name="folder">The requested known folder.</param>
    /// <returns>The prepared Desktop path.</returns>
    private string GetDesktop(Environment.SpecialFolder folder) => _desktop;
}
