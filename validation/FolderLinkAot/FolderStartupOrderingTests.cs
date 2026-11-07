// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks the detached Cocoa startup stages without AppKit.</summary>
public sealed class FolderStartupOrderingTests
{
    /// <summary>The synthetic shortcut path.</summary>
    private const string PlaceName = "place";

    /// <summary>The worker completion timeout.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Hints and root complete before the caller's places are read or resolved.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparesRootBeforeReadingPlaces()
    {
        var directory = Path.GetFullPath(Path.GetTempPath());
        var events = new ConcurrentQueue<string>();
        string? capturedDirectory = null;
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, directory, string.Empty, null, directory);
        IList<FileDialogCustomPlace>? Places()
        {
            events.Enqueue("capture");
            return [new FileDialogCustomPlace(PlaceName)];
        }

        string? Hint(string? path, string current)
        {
            _ = current;
            events.Enqueue("hint");
            return path;
        }

        string? Root(string path)
        {
            events.Enqueue("root");
            return path;
        }

        string? Place(FolderDialogPlaceSnapshot place, string current)
        {
            capturedDirectory = current;
            events.Enqueue(PlaceName);
            return place.Path;
        }

        var request = new FolderDialogStartupRequest(snapshot, directory, "name", Places, new(), Wait, default)
        {
            ResolveDirectory = Hint,
            ResolveRoot = Root,
            ResolvePlace = Place,
        };
        var success = FolderDialogStartupPreparation.Run(request, out var result, out var root);
        await Assert.That(success).IsTrue();
        await Assert.That(root).IsEqualTo(directory);
        await Assert.That(result!.InitialDirectory).IsEqualTo(directory);
        await Assert.That(capturedDirectory).IsEqualTo(directory);
        await Assert.That(result.Places.SequenceEqual([PlaceName])).IsTrue();
        await Assert.That(events.SequenceEqual(["hint", "root", "capture", PlaceName])).IsTrue();
    }

    /// <summary>A root failure or malformed name prevents the place collection from being read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlierFailuresPreventPlaceCapture()
    {
        var directory = Path.GetFullPath(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, directory);
        var reads = 0;
        var expected = new InvalidOperationException("root failed");
        IList<FileDialogCustomPlace>? Places()
        {
            reads++;
            return [];
        }
        var request = new FolderDialogStartupRequest(snapshot, directory, "\ud800", Places, new(), Wait, default) { ResolveRoot = _ => throw expected };
        var actual = await Assert.That(() => FolderDialogStartupPreparation.Run(request, out _, out _)).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(reads).IsEqualTo(0);
        var invalid = request with { Root = null };
        _ = await Assert.That(() => FolderDialogStartupPreparation.Run(invalid, out _, out _)).Throws<IOException>();
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>A failed hint prevents root resolution and collection callbacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HintFailurePreventsRootAndPlaces()
    {
        var directory = Path.GetFullPath(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, directory, string.Empty, null, directory);
        var expected = new InvalidOperationException("hint failed");
        var rootCalls = 0;
        var placeReads = 0;
        string? Root(string path)
        {
            rootCalls++;
            return path;
        }

        IList<FileDialogCustomPlace>? Places()
        {
            placeReads++;
            return [];
        }

        var request = new FolderDialogStartupRequest(snapshot, directory, "name", Places, new(), Wait, default)
        {
            ResolveDirectory = (_, _) => throw expected,
            ResolveRoot = Root,
        };
        var actual = await Assert.That(() => FolderDialogStartupPreparation.Run(request, out _, out _)).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(rootCalls).IsEqualTo(0);
        await Assert.That(placeReads).IsEqualTo(0);
    }

    /// <summary>Does not read places after cancellation in a prior stage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationStopsLaterStages()
    {
        var directory = Path.GetFullPath(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, directory, string.Empty, null, directory);
        using var cancellation = new CancellationTokenSource();
        var reads = 0;
        IList<FileDialogCustomPlace>? Places()
        {
            reads++;
            return [];
        }

        string? CancelHint(string? path, string current)
        {
            _ = current;
            cancellation.Cancel();
            return path;
        }

        bool WaitOrCancel(Func<bool> ready) => SpinWait.SpinUntil(() => cancellation.IsCancellationRequested || ready(), Timeout) && !cancellation.IsCancellationRequested;
        var request = new FolderDialogStartupRequest(snapshot, directory, "name", Places, new(), WaitOrCancel, cancellation.Token) { ResolveDirectory = CancelHint };
        var success = FolderDialogStartupPreparation.Run(request, out _, out _);
        await Assert.That(success).IsFalse();
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Owner closure during root resolution prevents shortcut capture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootCancellationStopsPlaceCapture()
    {
        var directory = Path.GetFullPath(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, directory);
        using var cancellation = new CancellationTokenSource();
        var reads = 0;
        IList<FileDialogCustomPlace>? Places()
        {
            reads++;
            return [];
        }

        string? CancelRoot(string path)
        {
            cancellation.Cancel();
            return path;
        }

        bool WaitOrCancel(Func<bool> ready) => SpinWait.SpinUntil(() => cancellation.IsCancellationRequested || ready(), Timeout) && !cancellation.IsCancellationRequested;
        var request = new FolderDialogStartupRequest(snapshot, directory, "name", Places, new(), WaitOrCancel, cancellation.Token) { ResolveRoot = CancelRoot };
        var success = FolderDialogStartupPreparation.Run(request, out _, out _);
        await Assert.That(success).IsFalse();
        await Assert.That(reads).IsEqualTo(0);
    }

    /// <summary>Polls worker delivery for the bounded fixture duration.</summary>
    /// <param name="ready">Consumes a completed result.</param>
    /// <returns>Whether delivery occurred.</returns>
    private static bool Wait(Func<bool> ready) => SpinWait.SpinUntil(ready, Timeout);
}
