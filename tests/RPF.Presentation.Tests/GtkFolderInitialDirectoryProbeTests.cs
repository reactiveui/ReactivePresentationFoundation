// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous folder hint discovery without creating GTK objects.</summary>
[NotInParallel]
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>The initial directory name used by precedence tests.</summary>
    private const string InitialDirectoryName = "initial";

    /// <summary>The fallback directory name used by precedence tests.</summary>
    private const string FallbackDirectoryName = "fallback";

    /// <summary>The remembered directory name used by precedence tests.</summary>
    private const string RememberedDirectoryName = "remembered";

    /// <summary>The child directory name used by traversal tests.</summary>
    private const string ChildDirectoryName = "child";

    /// <summary>The deadline for worker synchronization.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Default preparation precedes initial selection and remembered state remains lazy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialHintWinsAfterDefaultPreparationWithoutReadingRemembered()
    {
        var path = Path.Combine(Path.GetTempPath(), InitialDirectoryName);
        var fallback = Path.Combine(Path.GetTempPath(), FallbackDirectoryName);
        var calls = new List<string>();
        using var probe = new GtkFolderInitialDirectoryProbe(
            path,
            fallback,
            Guid.NewGuid(),
            Path.GetTempPath(),
            candidate =>
            {
                calls.Add(candidate);
                return candidate;
            },
            static _ => throw new InvalidOperationException("Remembered state must remain lazy."));

        await Assert.That(await TakeAsync(probe)).IsEqualTo(path);
        await Assert.That(calls.SequenceEqual([fallback, path])).IsTrue();
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>A remembered hint follows an unusable initial hint and precedes the default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RememberedHintWinsAfterInitialIsUnusable()
    {
        var directory = Path.GetTempPath();
        var initial = Path.Combine(directory, InitialDirectoryName);
        var remembered = Path.Combine(directory, RememberedDirectoryName);
        var fallback = Path.Combine(directory, FallbackDirectoryName);
        var client = Guid.NewGuid();
        Guid? observedClient = null;
        var calls = new List<string>();
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial,
            fallback,
            client,
            directory,
            candidate =>
            {
                calls.Add(candidate);
                return candidate == initial ? null : candidate;
            },
            key =>
            {
                observedClient = key;
                return remembered;
            });

        await Assert.That(await TakeAsync(probe)).IsEqualTo(remembered);
        await Assert.That(observedClient).IsEqualTo(client);
        await Assert.That(calls.SequenceEqual([fallback, initial, remembered])).IsTrue();
    }

    /// <summary>An unusable remembered hint selects the already prepared default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultHintWinsAfterUnusableInitialAndRememberedHints()
    {
        var directory = Path.GetTempPath();
        var initial = Path.Combine(directory, InitialDirectoryName);
        var remembered = Path.Combine(directory, RememberedDirectoryName);
        var fallback = Path.Combine(directory, FallbackDirectoryName);
        var calls = new List<string>();
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial,
            fallback,
            Guid.NewGuid(),
            directory,
            candidate =>
            {
                calls.Add(candidate);
                return candidate == fallback ? candidate : null;
            },
            _ => remembered);

        await Assert.That(await TakeAsync(probe)).IsEqualTo(fallback);
        await Assert.That(calls.SequenceEqual([fallback, initial, remembered])).IsTrue();
    }

    /// <summary>A null resolver result falls through, while an empty result is still selected.</summary>
    /// <param name="initialResult">The initial resolver result.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task NullAndEmptyInitialResultsHaveDifferentPrecedence(string? initialResult)
    {
        var directory = Path.GetTempPath();
        var initial = Path.Combine(directory, InitialDirectoryName);
        var fallback = Path.Combine(directory, FallbackDirectoryName);
        var remembered = Path.Combine(directory, RememberedDirectoryName);
        var rememberedReads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            initial,
            fallback,
            Guid.NewGuid(),
            directory,
            candidate => candidate == initial ? initialResult : candidate,
            key =>
            {
                _ = Interlocked.Increment(ref rememberedReads);
                return remembered;
            });

        await Assert.That(await TakeAsync(probe)).IsEqualTo(initialResult is null ? remembered : string.Empty);
        await Assert.That(rememberedReads).IsEqualTo(initialResult is null ? 1 : 0);
    }

    /// <summary>No client identity means the remembered state operation is never invoked.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingClientSkipsRememberedState()
    {
        var fallback = Path.Combine(Path.GetTempPath(), FallbackDirectoryName);
        using var probe = new GtkFolderInitialDirectoryProbe(
            string.Empty,
            fallback,
            null,
            Path.GetTempPath(),
            static candidate => candidate,
            static _ => throw new InvalidOperationException("There is no client to read."));

        await Assert.That(await TakeAsync(probe)).IsEqualTo(fallback);
    }

    /// <summary>Empty hints skip filesystem resolution and complete with an empty result.</summary>
    /// <param name="remembered">An absent or empty remembered hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task EmptyHintsDoNotReachFilesystem(string? remembered)
    {
        var rememberedReads = 0;
        using var probe = new GtkFolderInitialDirectoryProbe(
            string.Empty,
            string.Empty,
            Guid.NewGuid(),
            Path.GetTempPath(),
            static _ => throw new InvalidOperationException("There is no path to resolve."),
            key =>
            {
                _ = Interlocked.Increment(ref rememberedReads);
                return remembered;
            });

        await Assert.That(await TakeAsync(probe)).IsEmpty();
        await Assert.That(rememberedReads).IsEqualTo(1);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Relative hints use the dialog's captured directory and preserve parent traversal.</summary>
    /// <param name="position">The precedence position containing the relative hint.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task RelativeHintsUseCapturedDirectoryWithoutLexicalNormalization(int position)
    {
        const int DefaultHintPosition = 2;
        var captured = Path.Combine(Path.GetTempPath(), "captured-directory");
        var relative = Path.Combine("link", "..", ChildDirectoryName);
        var expected = Path.Combine(captured, relative);
        string? observed = null;
        using var probe = new GtkFolderInitialDirectoryProbe(
            position == 0 ? relative : string.Empty,
            position == DefaultHintPosition ? relative : string.Empty,
            position == 1 ? Guid.NewGuid() : null,
            captured,
            candidate =>
            {
                observed = candidate;
                return candidate;
            },
            _ => relative);

        await Assert.That(await TakeAsync(probe)).IsEqualTo(expected);
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>Default resolution recognizes existing folders and ignores unavailable hints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultResolverFallsBackToExistingDirectory()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-initial-hint-");
        try
        {
            using var probe = new GtkFolderInitialDirectoryProbe(
                Path.Combine(directory.FullName, "missing"),
                directory.FullName,
                null,
                directory.FullName);

            await Assert.That(await TakeAsync(probe)).IsEqualTo(directory.FullName);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Actual Unix traversal honors directory links and rejects missing parent components.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultResolverPreservesUnixParentTraversal()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        var directory = GtkFolderTestPaths.CreateTempSubdirectory("rpf-initial-link-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(directory.FullName, "target"));
            var inner = Directory.CreateDirectory(Path.Combine(target.FullName, "inner"));
            var actual = Directory.CreateDirectory(Path.Combine(target.FullName, ChildDirectoryName));
            _ = Directory.CreateDirectory(Path.Combine(directory.FullName, ChildDirectoryName));
            _ = Directory.CreateSymbolicLink(Path.Combine(directory.FullName, "link"), inner.FullName);
            using var linked = new GtkFolderInitialDirectoryProbe("link/../child", string.Empty, null, directory.FullName);
            using var missing = new GtkFolderInitialDirectoryProbe("missing/../child", string.Empty, null, directory.FullName);

            await Assert.That(await TakeAsync(linked)).IsEqualTo(actual.FullName);
            await Assert.That(await TakeAsync(missing)).IsEmpty();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Consumes a completed probe while preserving worker exceptions.</summary>
    /// <param name="probe">The probe to consume.</param>
    /// <returns>The resolved hint or empty result.</returns>
    private static async Task<string> TakeAsync(GtkFolderInitialDirectoryProbe probe)
    {
        var result = string.Empty;
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        return result;
    }
}
