// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Exercises GTK custom-place preparation with representative lookup counts.</summary>
public sealed class GtkPreflightBenchmarkAdapter : IDisposable
{
    /// <summary>The number of places in the larger fixture.</summary>
    private const int ManyPlaces = 16;

    /// <summary>The number of places in the medium fixture.</summary>
    private const int MediumPlaces = 4;

    /// <summary>The captured existing directory.</summary>
    private readonly string _root;

    /// <summary>The path expected from each successful lookup.</summary>
    private readonly string _expectedPath;

    /// <summary>The detached place descriptors.</summary>
    private readonly FileDialogCustomPlace[] _places;

    /// <summary>The optional injected filesystem lookup.</summary>
    private readonly Func<string, bool>? _exists;

    /// <summary>The expected number of returned paths.</summary>
    private readonly int _expectedCount;

    /// <summary>Whether the fixture expects an invalid-place exception.</summary>
    private readonly bool _expectsError;

    /// <summary>Initializes a new instance of the <see cref="GtkPreflightBenchmarkAdapter"/> class.</summary>
    /// <param name="mode">The lookup fixture to exercise.</param>
    public GtkPreflightBenchmarkAdapter(string mode)
    {
        _root = Directory.CreateTempSubdirectory("rpf-gtk-preflight-bench-").FullName;
        var count = mode switch
        {
            "empty" => 0,
            "one" or "rooted-missing" or "rooted-existing" => 1,
            "four" => MediumPlaces,
            "many" or "injected" or "known" => ManyPlaces,
            _ => throw new ArgumentException("Unknown benchmark fixture.", nameof(mode)),
        };
        var (descriptor, expectedPath, exists) = CreateInput(mode, _root);
        _expectedPath = expectedPath;
        _places = new FileDialogCustomPlace[count];
        for (var index = 0; index < count; index++)
        {
            _places[index] = descriptor;
        }

        _exists = exists;
        _expectedCount = count;
        if (mode is "rooted-missing" or "rooted-existing")
        {
            _ = Directory.CreateDirectory(Path.Combine(_root, "C:\\rpf-parent"));
            if (mode == "rooted-existing")
            {
                _ = Directory.CreateDirectory(Path.Combine(_root, "C:\\rpf-parent\\child"));
                _expectsError = true;
            }

            _places[0] = new("C:\\rpf-parent\\child\\bad:first");
            _expectedCount = 0;
        }
    }

    /// <summary>Runs the production worker and verifies its ordered output.</summary>
    /// <returns>The number of available places.</returns>
    public int Run()
    {
        using var probe = new GtkFolderCustomPlacesProbe(GtkFolderCustomPlacesProbe.CaptureForDialog(_places), directoryExists: _exists, useCapturedDirectory: true, capturedDirectory: _root);
        try
        {
            string[] paths;
            while (!probe.TryTake(out paths))
            {
                _ = Thread.Yield();
            }

            if (_expectsError || paths.Length != _expectedCount)
            {
                throw new InvalidOperationException("Unexpected shortcut count.");
            }

            for (var index = 0; index < paths.Length; index++)
            {
                if (!string.Equals(paths[index], _expectedPath, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Unexpected shortcut path.");
                }
            }

            return paths.Length;
        }
        catch (ArgumentException exception) when (_expectsError && exception.HResult == unchecked((int)0x80070057))
        {
            return -1;
        }
    }

    /// <summary>Samples allocations on the worker across sixteen real directory checks.</summary>
    /// <returns>The allocation delta between the first and seventeenth descriptor callbacks.</returns>
    public long MeasureWorkerAllocations()
    {
        var places = new FileDialogCustomPlace[ManyPlaces + 1];
        for (var index = 0; index < places.Length; index++)
        {
            places[index] = new(_root);
        }

        var recorder = new AllocationRecorder(ManyPlaces);
        using var probe = new GtkFolderCustomPlacesProbe(places, recorder.Resolve, useCapturedDirectory: true, capturedDirectory: _root);
        while (!probe.TryTake(out _))
        {
            _ = Thread.Yield();
        }

        return recorder.Result;
    }

    /// <summary>Samples the worker allocations for one missing-second-parent place.</summary>
    /// <returns>The allocation delta before the following descriptor is resolved.</returns>
    public long MeasureRootedWorkerAllocations()
    {
        var recorder = new AllocationRecorder(1);
        using var probe = new GtkFolderCustomPlacesProbe([_places[0], new(_root)], recorder.Resolve, useCapturedDirectory: true, capturedDirectory: _root);
        string[] paths;
        while (!probe.TryTake(out paths))
        {
            _ = Thread.Yield();
        }

        if (paths.Length != 1 || !string.Equals(paths[0], _root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Unexpected rooted-place result.");
        }

        return recorder.Result;
    }

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Prepares the expected mapping outside the timed probe.</summary>
    /// <param name="mode">The requested input.</param>
    /// <param name="root">The temporary folder.</param>
    /// <returns>The descriptor, expected path and optional existence check.</returns>
    private static (FileDialogCustomPlace Descriptor, string Path, Func<string, bool>? Exists) CreateInput(string mode, string root)
    {
        if (mode != "known")
        {
            return (new(root), root, mode == "injected" ? static _ => true : null);
        }

        var place = FileDialogCustomPlaces.Music;
        var path = GtkKnownFolders.Resolve(place);
        if (string.IsNullOrEmpty(path))
        {
            place = FileDialogCustomPlaces.Contacts;
            path = GtkKnownFolders.Resolve(place);
        }

        return (place, path ?? throw new InvalidOperationException("No profile directory is available."), static _ => true);
    }

    /// <summary>Captures allocation counters on the worker that resolves the descriptors.</summary>
    /// <param name="measuredDescriptors">The number of descriptors before the final marker.</param>
    private sealed class AllocationRecorder(int measuredDescriptors)
    {
        /// <summary>The number of descriptors measured before the final marker.</summary>
        private readonly int _measuredDescriptors = measuredDescriptors;

        /// <summary>The number of callbacks seen on the worker.</summary>
        private int _count;

        /// <summary>The thread that resolved the first descriptor.</summary>
        private int _thread;

        /// <summary>The initial worker allocation counter.</summary>
        private long _first;

        /// <summary>The final worker allocation counter.</summary>
        private long _last;

        /// <summary>Gets the measured worker-thread allocation delta.</summary>
        public long Result => _count == _measuredDescriptors + 1 ? _last - _first : throw new InvalidOperationException("The worker did not complete every descriptor.");

        /// <summary>Records counters around real filesystem lookups while retaining the supplied path.</summary>
        /// <param name="knownFolder">The known-folder identifier.</param>
        /// <param name="path">The descriptor path.</param>
        /// <returns>The unchanged path.</returns>
        public string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            if (_count == 0)
            {
                _thread = Environment.CurrentManagedThreadId;
                _first = GC.GetAllocatedBytesForCurrentThread();
            }
            else if (Environment.CurrentManagedThreadId != _thread)
            {
                throw new InvalidOperationException("Descriptor resolution changed worker threads.");
            }
            else if (_count == _measuredDescriptors)
            {
                _last = GC.GetAllocatedBytesForCurrentThread();
            }

            _count++;
            return path;
        }
    }
}
