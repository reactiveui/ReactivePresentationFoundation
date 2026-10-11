// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks captured-directory and file-name resolution semantics.</summary>
public sealed partial class GtkFileInitialSelectionProbeTests
{
    /// <summary>Relative directory hints keep parent components and use the captured working directory.</summary>
    /// <param name="position">The precedence position containing the relative hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task RelativeDirectoryUsesCapturedBaseWithoutErasingParents(int position)
    {
        const int DefaultPosition = 2;
        var root = Path.GetTempPath();
        var relative = Path.Combine("link", "..", "child");
        string? observed = null;
        using var probe = new GtkFileInitialSelectionProbe(
            position == 0 ? relative : string.Empty,
            position == DefaultPosition ? relative : string.Empty,
            position == 1 ? Guid.NewGuid() : null,
            root,
            string.Empty,
            new()
            {
                ResolveDirectory = candidate =>
                {
                    observed = candidate;
                    return null;
                },
                ReadRemembered = (_, _) => relative,
            });

        _ = await TakeAsync(probe);
        await Assert.That(observed).IsEqualTo(Path.Combine(root, relative));
    }

    /// <summary>The injected name resolver receives the original name, selected base and cancellation check.</summary>
    /// <param name="hasDirectory">Whether a directory hint is usable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NameResolutionUsesSelectedFolderOrCapturedBase(bool hasDirectory)
    {
        var root = Path.GetTempPath();
        var selected = Path.Combine(root, "selected");
        const string Name = "link/../name\0suffix";
        string? observedName = null;
        string? observedFolder = null;
        Func<bool>? observedCancellation = null;
        using var probe = new GtkFileInitialSelectionProbe(
            hasDirectory ? selected : string.Empty,
            string.Empty,
            null,
            root,
            Name,
            new()
            {
                ResolveDirectory = static candidate => candidate,
                ResolveEntry = (name, folder, cancelled) =>
                {
                    observedName = name;
                    observedFolder = folder;
                    observedCancellation = cancelled;
                    return "prepared-name";
                },
                DirectoryExists = static candidate => candidate.Length != 0,
            });

        var result = await TakeAsync(probe);
        await Assert.That(result.Path).IsEqualTo("prepared-name");
        await Assert.That(observedName).IsEqualTo(Name);
        await Assert.That(observedFolder).IsEqualTo(hasDirectory ? selected : root);
        await Assert.That(observedCancellation!()).IsFalse();
        probe.Dispose();
        await Assert.That(observedCancellation()).IsTrue();
    }

    /// <summary>Current-directory capture failures are needed only by visited relative hints and nonempty names without a folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentDirectoryCaptureErrorRemainsDeferred()
    {
        var root = Path.GetTempPath();
        var failure = new DirectoryNotFoundException("working directory missing");
        var captured = ExceptionDispatchInfo.Capture(failure);
        using var empty = new GtkFileInitialSelectionProbe(string.Empty, string.Empty, null, string.Empty, string.Empty, currentDirectoryError: captured);
        using var absolute = new GtkFileInitialSelectionProbe(root, string.Empty, null, string.Empty, string.Empty, currentDirectoryError: captured);
        using var relative = new GtkFileInitialSelectionProbe("relative", string.Empty, null, string.Empty, string.Empty, currentDirectoryError: captured);
        using var named = new GtkFileInitialSelectionProbe(string.Empty, string.Empty, null, string.Empty, Path.Combine(root, "absolute-name"), currentDirectoryError: captured);

        await Assert.That((await TakeAsync(empty)).Directory).IsEmpty();
        await Assert.That((await TakeAsync(absolute)).Directory).IsEqualTo(root);
        await Assert.That(await TakeFailureAsync(relative)).IsSameReferenceAs(failure);
        await Assert.That(await TakeFailureAsync(named)).IsSameReferenceAs(failure);
    }

    /// <summary>Visited malformed UTF-16 reaches the owner as an I/O failure.</summary>
    /// <param name="position">The malformed initial, history, default or name position.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task MalformedVisitedPathsAreRejected(int position)
    {
        const string Malformed = "\ud800";
        const int DefaultPosition = 2;
        const int NamePosition = 3;
        using var probe = new GtkFileInitialSelectionProbe(
            position == 0 ? Malformed : string.Empty,
            position == DefaultPosition ? Malformed : string.Empty,
            position == 1 ? Guid.NewGuid() : null,
            Path.GetTempPath(),
            position == NamePosition ? Malformed : string.Empty,
            new()
            {
                ResolveDirectory = static candidate => candidate,
                ReadRemembered = static (_, _) => Malformed,
            });

        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<IOException>();
    }

    /// <summary>A disappeared selected folder causes the file name to use the captured process directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NameRechecksSelectedDirectoryBeforeChoosingItsBase()
    {
        const int ExpectedReads = 2;
        var root = Path.GetTempPath();
        var selected = Path.Combine(root, "selected");
        var reads = 0;
        string? observedFolder = null;
        using var probe = new GtkFileInitialSelectionProbe(
            selected,
            string.Empty,
            null,
            root,
            "name",
            new()
            {
                ResolveDirectory = static candidate => candidate,
                ResolveEntry = (_, folder, _) => observedFolder = folder,
                DirectoryExists = _ => Interlocked.Increment(ref reads) == 1,
            });

        var result = await TakeAsync(probe);
        await Assert.That(result.Directory).IsEqualTo(selected);
        await Assert.That(observedFolder).IsEqualTo(root);
        await Assert.That(reads).IsEqualTo(ExpectedReads);
    }
}
