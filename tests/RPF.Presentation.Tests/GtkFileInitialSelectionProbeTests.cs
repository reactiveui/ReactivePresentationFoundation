// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks portable file chooser startup preparation without GTK state.</summary>
[NotInParallel]
public sealed partial class GtkFileInitialSelectionProbeTests
{
    /// <summary>The persistent-state call marker.</summary>
    private const string HistoryCall = "history";

    /// <summary>The deadline for worker synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Each usable hint stops all lower-precedence work.</summary>
    /// <param name="winner">The winning initial, remembered or default hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task DirectoryPrecedenceRemainsLazy(int winner)
    {
        var root = Path.GetTempPath();
        var initial = Path.Combine(root, "initial");
        var remembered = Path.Combine(root, "remembered");
        var fallback = Path.Combine(root, "fallback");
        string[] hints = [initial, remembered, fallback];
        var calls = new List<string>();
        var client = Guid.NewGuid();
        Guid? observedClient = null;
        using var probe = new GtkFileInitialSelectionProbe(
            initial,
            fallback,
            client,
            root,
            string.Empty,
            new()
            {
                ResolveDirectory = candidate =>
                {
                    calls.Add(candidate);
                    return candidate == hints[winner] ? candidate : null;
                },
                ReadRemembered = (key, _) =>
                {
                    observedClient = key;
                    calls.Add(HistoryCall);
                    return remembered;
                },
                DirectoryExists = static _ => true,
            });

        var result = await TakeAsync(probe);
        await Assert.That(result.Directory).IsEqualTo(hints[winner]);
        await Assert.That(result.Path).IsNull();
        string[] expected = winner switch
        {
            0 => [initial],
            1 => [initial, HistoryCall, remembered],
            _ => [initial, HistoryCall, remembered, fallback],
        };
        await Assert.That(calls.SequenceEqual(expected)).IsTrue();
        await Assert.That(observedClient).IsEqualTo(winner == 0 ? null : (Guid?)client);
        await Assert.That(probe.TryTake(out _, out _)).IsFalse();
    }

    /// <summary>A malformed unused fallback does not invalidate a successful initial or remembered hint.</summary>
    /// <param name="useHistory">Whether remembered state supplies the usable hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MalformedFallbackIsValidatedOnlyWhenVisited(bool useHistory)
    {
        var root = Path.GetTempPath();
        using var probe = new GtkFileInitialSelectionProbe(
            useHistory ? string.Empty : root,
            "\ud800",
            Guid.NewGuid(),
            root,
            string.Empty,
            new()
            {
                ResolveDirectory = static candidate => candidate,
                ReadRemembered = (_, _) => root,
            });

        await Assert.That((await TakeAsync(probe)).Directory).IsEqualTo(root);
    }

    /// <summary>Missing client identity skips history and empty hints skip all path resolvers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptySelectionCompletesSynchronouslyAndSkipsInjectedOperations()
    {
        using var probe = new GtkFileInitialSelectionProbe(
            string.Empty,
            string.Empty,
            null,
            string.Empty,
            string.Empty,
            new()
            {
                ResolveDirectory = static _ => throw new InvalidOperationException("No directory should be resolved."),
                ReadRemembered = static (_, _) => throw new InvalidOperationException("No history should be read."),
                ResolveEntry = static (_, _, _) => throw new InvalidOperationException("No name should be resolved."),
                DirectoryExists = static _ => throw new InvalidOperationException("No path should be read."),
            });

        await Assert.That(probe.TryTake(out var directory, out var path)).IsTrue();
        await Assert.That(directory).IsEmpty();
        await Assert.That(path).IsNull();
        probe.Dispose();
        probe.Dispose();
        await Assert.That(probe.TryTake(out directory, out path)).IsFalse();
        await Assert.That(directory).IsEmpty();
        await Assert.That(path).IsNull();
    }

    /// <summary>Injected resolvers receive the complete hint, including a NUL suffix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HintsAreNotTruncatedAtNul()
    {
        var root = Path.GetTempPath();
        var hint = Path.Combine(root, "initial\0suffix");
        string? observed = null;
        using var probe = new GtkFileInitialSelectionProbe(
            hint,
            string.Empty,
            null,
            root,
            string.Empty,
            new()
            {
                ResolveDirectory = candidate =>
                {
                    observed = candidate;
                    return null;
                },
            });

        await Assert.That((await TakeAsync(probe)).Directory).IsEmpty();
        await Assert.That(observed).IsEqualTo(hint);
    }

    /// <summary>Consumes a completed result while retaining worker failures.</summary>
    /// <param name="probe">The operation to consume.</param>
    /// <returns>The prepared native directory and file-name path.</returns>
    private static async Task<(string Directory, string? Path)> TakeAsync(GtkFileInitialSelectionProbe probe)
    {
        var directory = string.Empty;
        string? path = null;
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out directory, out path), Timeout)).IsTrue();
        return (directory, path);
    }

    /// <summary>Consumes the original worker failure on the polling thread.</summary>
    /// <param name="probe">The operation expected to fail.</param>
    /// <returns>The captured failure.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFileInitialSelectionProbe probe)
    {
        Exception? failure = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _, out _);
                }
                catch (Exception exception)
                {
                    failure = exception;
                    return true;
                }
            }, Timeout)).IsTrue();
        return failure;
    }
}
