// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks the single-dot custom-place behavior observed in WPF.</summary>
public sealed class SingleDotCustomPlaceTests
{
    /// <summary>The maximum time allowed for worker completion.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>GTK rejects the single-dot place before checking it or a later place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GtkRejectsSingleDotBeforeFilesystemChecks()
    {
        var checks = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new("."), new("later")],
            directoryExists: path =>
            {
                _ = path;
                _ = Interlocked.Increment(ref checks);
                return true;
            });

        var error = await Assert.That(() => SpinWait.SpinUntil(() => probe.TryTake(out _), Timeout)).Throws<ArgumentException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(checks).IsEqualTo(0);
    }

    /// <summary>The shared folder resolver rejects the single-dot place before filesystem lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedResolverRejectsSingleDotBeforeFilesystemChecks()
    {
        var checks = 0;
        string? Resolve(string? path, string? current, System.Runtime.ExceptionServices.ExceptionDispatchInfo? error, Func<bool> cancelled)
        {
            _ = path;
            _ = current;
            _ = error;
            _ = cancelled;
            checks++;
            return null;
        }

        var observed = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, ".", null),
            string.Empty,
            null,
            static () => false,
            resolvePath: Resolve)).Throws<ArgumentException>();
        await Assert.That(observed!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(checks).IsEqualTo(0);
    }

    /// <summary>Both synchronous shared resolver entry points reject a single-dot place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedSynchronousResolversRejectSingleDot()
    {
        _ = await Assert.That(static () => FolderDialogPlaces.Resolve(new(Guid.Empty, ".", null), string.Empty)).Throws<ArgumentException>();
        _ = await Assert.That(static () => FolderDialogPlaces.Resolve([new FileDialogCustomPlace(".")])).Throws<ArgumentException>();
    }

    /// <summary>A known-folder identifier takes precedence over the unused literal path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownFolderTakesPrecedenceOverSingleDot()
    {
        var expected = Path.GetPathRoot(Environment.CurrentDirectory)!;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(FileDialogCustomPlaces.Documents.KnownFolder, ".", null),
            string.Empty,
            null,
            static () => false,
            _ => expected,
            static (path, _, _, _) => path);

        await Assert.That(result).IsEqualTo(expected);
    }
}
