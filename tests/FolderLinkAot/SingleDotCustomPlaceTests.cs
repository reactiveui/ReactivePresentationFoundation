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
    /// <param name="path">The literal place and optional NUL suffix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(".")]
    [Arguments(".\0")]
    [Arguments(".\0ignored")]
    public async Task GtkRejectsSingleDotBeforeFilesystemChecks(string path)
    {
        var checks = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new(path), new("later")],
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
    /// <param name="path">The literal place and optional NUL suffix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(".")]
    [Arguments(".\0")]
    [Arguments(".\0ignored")]
    public async Task SharedResolverRejectsSingleDotBeforeFilesystemChecks(string path)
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
            new(Guid.Empty, path, null),
            string.Empty,
            null,
            static () => false,
            resolvePath: Resolve)).Throws<ArgumentException>();
        await Assert.That(observed!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(checks).IsEqualTo(0);
    }

    /// <summary>Both synchronous shared resolver entry points reject a single-dot place.</summary>
    /// <param name="path">The literal place and optional NUL suffix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(".")]
    [Arguments(".\0")]
    [Arguments(".\0ignored")]
    public async Task SharedSynchronousResolversRejectSingleDot(string path)
    {
        _ = await Assert.That(() => FolderDialogPlaces.Resolve(new(Guid.Empty, path, null), string.Empty)).Throws<ArgumentException>();
        _ = await Assert.That(() => FolderDialogPlaces.Resolve([new FileDialogCustomPlace(path)])).Throws<ArgumentException>();
    }

    /// <summary>A known-folder identifier takes precedence over the unused literal path.</summary>
    /// <param name="path">The unused literal place.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(".")]
    [Arguments(".\0ignored")]
    public async Task KnownFolderTakesPrecedenceOverSingleDot(string path)
    {
        var expected = Path.GetPathRoot(Environment.CurrentDirectory)!;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(FileDialogCustomPlaces.Documents.KnownFolder, path, null),
            string.Empty,
            null,
            static () => false,
            _ => expected,
            static (path, _, _, _) => path);

        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>A dot occurring after a different prefix does not trigger single-dot rejection.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task NonDotPrefixBeforeNulIsNotRejected()
    {
        var calls = 0;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, "name\0.", null),
            string.Empty,
            null,
            static () => false,
            resolvePath: (path, _, _, _) =>
            {
                calls++;
                return path;
            });

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(result).IsNotNull();
    }
}
