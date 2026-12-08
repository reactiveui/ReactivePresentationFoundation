// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace RPF.Platform.Tests;

/// <summary>Checks the bounded desktop-relative custom-place contract observed in WPF.</summary>
public sealed class FolderDialogRelativePlacesTests
{
    /// <summary>The shared child name used by the fixtures.</summary>
    private const string SharedName = "shared";

    /// <summary>The desktop fixture directory name.</summary>
    private const string DesktopName = "desktop";

    /// <summary>The current-directory fixture name.</summary>
    private const string CurrentName = "current";

    /// <summary>The nested child directory name.</summary>
    private const string ChildName = "child";

    /// <summary>The slash-separated fixture path.</summary>
    private const string SlashChild = "shared/child";

    /// <summary>The simulated process-directory failure message.</summary>
    private const string CurrentUnavailable = "Unavailable current directory";

    /// <summary>The unexpected desktop lookup message.</summary>
    private const string UnexpectedDesktopLookup = "No desktop lookup is expected";

    /// <summary>Nested Shell names resolve the Desktop child despite a colliding process-directory child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedBackslashUsesExistingDesktopChild()
    {
        var fixture = Directory.CreateTempSubdirectory("rpf-nested-place-").FullName;
        var desktop = Path.Combine(fixture, DesktopName);
        var current = Path.Combine(fixture, CurrentName);
        var desktopRoot = Path.Combine(desktop, SharedName);
        var currentRoot = Path.Combine(current, SharedName);
        var desktopChild = Path.Combine(desktopRoot, ChildName);
        var currentChild = Path.Combine(currentRoot, ChildName);
        _ = Directory.CreateDirectory(desktopChild);
        _ = Directory.CreateDirectory(currentChild);
        try
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, $"{SharedName}\\child", null),
                current,
                null,
                static () => false,
                _ => desktop);
            await Assert.That(result).IsEqualTo(desktopChild);

            Directory.Delete(desktopChild);
            var missing = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, $"{SharedName}\\child", null),
                current,
                null,
                static () => false,
                _ => desktop);
            await Assert.That(missing).IsNull();
        }
        finally
        {
            if (Directory.Exists(desktopChild))
            {
                Directory.Delete(desktopChild);
            }

            Directory.Delete(currentChild);
            Directory.Delete(desktopRoot);
            Directory.Delete(currentRoot);
            Directory.Delete(desktop);
            Directory.Delete(current);
            Directory.Delete(fixture);
        }
    }

    /// <summary>Deep Shell paths select the Desktop child even when the process directory has the same hierarchy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeepBackslashUsesExistingDesktopChild()
    {
        var fixture = Directory.CreateTempSubdirectory("rpf-deep-place-").FullName;
        var desktop = Path.Combine(fixture, DesktopName);
        var current = Path.Combine(fixture, CurrentName);
        var desktopLeaf = Path.Combine(desktop, SharedName, ChildName, "grandchild", "leaf");
        var currentLeaf = Path.Combine(current, SharedName, ChildName, "grandchild", "leaf");
        _ = Directory.CreateDirectory(desktopLeaf);
        _ = Directory.CreateDirectory(currentLeaf);
        try
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, "shared\\child\\grandchild\\leaf", null),
                current,
                null,
                static () => false,
                _ => desktop);
            await Assert.That(result).IsEqualTo(desktopLeaf);
            Directory.Delete(desktopLeaf);
            var missing = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, "shared\\child\\grandchild\\leaf", null),
                current,
                null,
                static () => false,
                _ => desktop);
            await Assert.That(missing).IsNull();
        }
        finally
        {
            foreach (var leaf in new[] { desktopLeaf, currentLeaf })
            {
                var directory = leaf;
                while (!string.Equals(directory, fixture, StringComparison.Ordinal))
                {
                    if (Directory.Exists(directory))
                    {
                        Directory.Delete(directory);
                    }

                    directory = Path.GetDirectoryName(directory)!;
                }
            }

            Directory.Delete(fixture);
        }
    }

    /// <summary>Embedded parent components skip backslash places and allow later descriptor errors to surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmbeddedParentBackslashSkipsAndContinues()
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, "shared\\child\\grandchild\\..\\grandchild\\leaf", null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup));
        await Assert.That(result).IsNull();

        var next = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, SharedName, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => Path.GetTempPath(),
            static (path, _, _, _) => path);
        await Assert.That(next).IsEqualTo(Path.Combine(Path.GetTempPath(), SharedName));
        await Assert.That(static () => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, "shared/child/grandchild/leaf", null),
            Path.GetTempPath(),
            null,
            static () => false)).Throws<ArgumentException>();
    }

    /// <summary>Skipping a parent-containing place does not hide failure in a later list entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmbeddedParentBackslashPreservesFollowingListFailure()
    {
        await Assert.That(static () => FolderDialogPlaces.Resolve(
            [
                new("shared\\child\\grandchild\\..\\grandchild\\leaf"),
                new("shared/child/grandchild/leaf"),
            ])).Throws<ArgumentException>();
    }

    /// <summary>Nested backslash paths truncate NUL and bypass a deferred process-directory error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedBackslashUsesDesktopWithUnavailableCurrentDirectory()
    {
        var desktop = Path.Combine(Path.GetTempPath(), DesktopName);
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, $"{SharedName}\\child\0/ignored", null),
            string.Empty,
            ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable)),
            static () => false,
            _ => desktop,
            static (path, _, _, _) => path);
        await Assert.That(result).IsEqualTo(Path.Combine(desktop, SharedName, ChildName));
    }

    /// <summary>Simple nested slash forms fail before desktop lookup and filesystem work.</summary>
    /// <param name="path">The relative slash form.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SlashChild)]
    [Arguments("shared/missing")]
    [Arguments("shared.name/child")]
    [Arguments("shared/child/grandchild/leaf")]
    [Arguments("shared/child/grandchild/../grandchild/leaf")]
    [Arguments("shared/./child")]
    [Arguments("shared//child")]
    [Arguments("shared/child\\\\grandchild\\leaf")]
    [Arguments("shared/child\\.\\grandchild\\leaf")]
    [Arguments("shared/child/grandchild\\leaf")]
    [Arguments("shared/child\\grandchild/leaf")]
    public async Task NestedSlashFailsBeforeResolution(string path)
    {
        await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable)),
            static () => false,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup),
            static (_, _, _, _) => throw new InvalidOperationException("No filesystem work is expected")))
            .Throws<ArgumentException>();
    }

    /// <summary>Unverified relative grammar retains its previous literal spelling.</summary>
    /// <param name="path">The unverified relative path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("shared:root/child")]
    public async Task NonSimpleNestedPathRetainsLiteral(string path)
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup),
            static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

    /// <summary>Trailing separator forms follow the observed desktop-relative Shell behavior.</summary>
    /// <param name="path">The relative custom place.</param>
    /// <param name="expectedKind">Zero resolves on Desktop, one throws, two skips.</param>
    /// <param name="exists">Whether the Desktop target exists.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("shared\\", 0, true)]
    [Arguments("shared\\", 0, false)]
    [Arguments("shared\\child\\", 0, true)]
    [Arguments("shared\\child\\", 0, false)]
    [Arguments("shared/", 1, true)]
    [Arguments("shared/", 1, false)]
    [Arguments("shared\\child/", 2, true)]
    [Arguments("shared\\child/", 2, false)]
    [Arguments("shared\\child\\grandchild\\leaf\\", 0, true)]
    [Arguments("shared\\child\\grandchild\\leaf\\", 0, false)]
    [Arguments("shared/child\\grandchild\\leaf\\", 1, true)]
    [Arguments("shared\\child\\grandchild\\leaf/", 2, true)]
    [Arguments("shared\\child\\grandchild\\leaf\\\\", 2, true)]
    [Arguments("shared\\child\\grandchild\\leaf/\\", 2, true)]
    public async Task TrailingPlaceUsesObservedShellBehavior(string path, int expectedKind, bool exists)
    {
        var fixture = Directory.CreateTempSubdirectory("rpf-trailing-place-");
        try
        {
            var desktop = Directory.CreateDirectory(Path.Combine(fixture.FullName, DesktopName)).FullName;
            var current = Directory.CreateDirectory(Path.Combine(fixture.FullName, CurrentName)).FullName;
            var relative = path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar).TrimEnd(Path.DirectorySeparatorChar);
            var target = Path.Combine(desktop, relative);
            if (exists)
            {
                _ = Directory.CreateDirectory(target);
            }
            else
            {
                _ = Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            }

            _ = Directory.CreateDirectory(Path.Combine(current, relative));
            if (expectedKind == 1)
            {
                await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                    new(Guid.Empty, path, null),
                    current,
                    null,
                    static () => false,
                    _ => desktop)).Throws<ArgumentException>();
                return;
            }

            var result = FolderDialogPlaces.ResolveCancellable(new(Guid.Empty, path, null), current, null, static () => false, _ => desktop);
            await Assert.That(result).IsEqualTo(expectedKind == 0 && exists ? target : null);
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }

    /// <summary>Observed mixed, repeated and dot components skip the place when the first separator is a backslash.</summary>
    /// <param name="path">The observed relative path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("shared\\child/grandchild\\leaf")]
    [Arguments("shared\\child\\grandchild/leaf")]
    [Arguments("shared\\child\\\\grandchild\\leaf")]
    [Arguments("shared\\child//grandchild/leaf")]
    [Arguments("shared\\child\\.\\grandchild\\leaf")]
    [Arguments("shared\\child/./grandchild/leaf")]
    [Arguments("shared\\child\\.\\leaf")]
    [Arguments("shared\\child\\\\leaf")]
    [Arguments("shared\\child/grandchild")]
    public async Task IrregularBackslashSkipsAndPreservesFollowingFailure(string path)
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup),
            static (value, _, _, _) => value);
        await Assert.That(result).IsNull();

        await Assert.That(() => FolderDialogPlaces.Resolve(
            [new(path), new(SlashChild)])).Throws<ArgumentException>();
    }

    /// <summary>Malformed components remain skipped without querying Desktop.</summary>
    /// <param name="path">The relative spelling to classify.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("shared\\.\\")]
    [Arguments("shared\\..\\")]
    [Arguments("shared\\\\child\\")]
    [Arguments("shared\\child\\..\\leaf")]
    public async Task MalformedComponentsSkipWithoutDesktopLookup(string path)
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup),
            static (value, _, _, _) => value);
        await Assert.That(result).IsNull();
    }

    /// <summary>Nested places preserve Desktop paths with or without a final separator.</summary>
    /// <param name="desktopHasSeparator">Whether the Desktop path ends with a separator.</param>
    /// <param name="placeHasSeparator">Whether the relative place ends with a separator.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NestedPlaceCombinesDesktopWithoutDuplicateSeparator(bool desktopHasSeparator, bool placeHasSeparator)
    {
        var desktop = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        if (desktopHasSeparator)
        {
            desktop += Path.DirectorySeparatorChar;
        }

        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, placeHasSeparator ? "shared\\child\\" : "shared\\child", null),
            Path.GetTempPath(),
            null,
            static () => false,
            _ => desktop,
            static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(Path.Combine(desktop, "shared", "child"));
    }

    /// <summary>Desktop roots and alternate separators retain native path-combination behavior.</summary>
    /// <param name="useRoot">Whether Desktop is a filesystem root.</param>
    /// <param name="trailingPlace">Whether the place ends with a separator.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NestedPlacePreservesDesktopSeparatorRules(bool useRoot, bool trailingPlace)
    {
        var desktop = useRoot
            ? Path.GetPathRoot(Path.GetTempPath())!
            : Path.TrimEndingDirectorySeparator(Path.GetTempPath()) + (OperatingSystem.IsWindows() ? '/' : '\\');
        var path = trailingPlace ? "shared\\child\\" : "shared\\child";
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            _ => desktop,
            static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(Path.Combine(desktop, "shared", "child"));
    }

    /// <summary>Cancellation suppresses nested syntax errors before examining a descriptor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationPrecedesNestedSlashError()
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, SlashChild, null),
            Path.GetTempPath(),
            null,
            static () => true,
            static _ => throw new InvalidOperationException(UnexpectedDesktopLookup));
        await Assert.That(result).IsNull();
    }

    /// <summary>A captured descriptor error precedes nested syntax validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DescriptorErrorPrecedesNestedSlashError()
    {
        await Assert.That(static () => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, SlashChild, ExceptionDispatchInfo.Capture(new IOException("Descriptor failure"))),
            Path.GetTempPath(),
            null,
            static () => false)).Throws<IOException>();
    }

    /// <summary>Desktop anchoring reaches the real filesystem despite a failed process-directory capture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BareNameResolvesExistingDesktopChild()
    {
        var existing = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        var desktop = Path.GetDirectoryName(existing);
        if (desktop is null)
        {
            Skip.Test("The temporary directory must have a parent for this fixture.");
            return;
        }

        var error = ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable));
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, Path.GetFileName(existing), null),
            string.Empty,
            error,
            static () => false,
            _ => desktop);
        await Assert.That(result).IsEqualTo(existing);
    }

    /// <summary>A bare name uses the desktop even when the captured process directory is unavailable.</summary>
    /// <param name="unavailableCurrentDirectory">Whether capturing the process directory failed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BareNameUsesDesktop(bool unavailableCurrentDirectory)
    {
        var desktop = Path.Combine(Path.GetTempPath(), DesktopName);
        var current = Path.Combine(Path.GetTempPath(), CurrentName);
        var error = unavailableCurrentDirectory ? ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable)) : null;
        Environment.SpecialFolder? requestedFolder = null;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, $"{SharedName}\0ignored", null),
            current,
            error,
            static () => false,
            folder =>
            {
                requestedFolder = folder;
                return desktop;
            },
            static (path, _, _, _) => path);
        await Assert.That(requestedFolder).IsEqualTo(Environment.SpecialFolder.DesktopDirectory);
        await Assert.That(result).IsEqualTo(Path.Combine(desktop, SharedName));
    }

    /// <summary>Explicit current- or parent-directory syntax fails before filesystem resolution.</summary>
    /// <param name="path">The Shell parsing syntax.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("./shared")]
    [Arguments(".\\shared")]
    [Arguments("..")]
    [Arguments("../")]
    [Arguments("..\\")]
    [Arguments("../shared")]
    [Arguments("..\\shared")]
    [Arguments("../shared/child")]
    [Arguments("..\\shared\\child")]
    [Arguments("..\\shared/child/")]
    public async Task ExplicitCurrentDirectoryFailsBeforeResolution(string path)
    {
        var resolved = false;
        await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException("No known-folder lookup is needed"),
            (_, _, _, _) =>
            {
                resolved = true;
                return null;
            })).Throws<ArgumentException>();
        await Assert.That(resolved).IsFalse();
    }

    /// <summary>Cancellation precedes a parent syntax error, which precedes a captured-directory failure.</summary>
    /// <param name="path">The parent-prefixed custom place.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("../shared")]
    [Arguments("..\\shared")]
    public async Task ParentSyntaxRespectsCancellationAndCapturedError(string path)
    {
        var error = ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable));
        var cancelled = FolderDialogPlaces.ResolveCancellable(new(Guid.Empty, path, null), string.Empty, error, static () => true);
        await Assert.That(cancelled).IsNull();
        await Assert.That(() => FolderDialogPlaces.ResolveCancellable(new(Guid.Empty, path, null), string.Empty, error, static () => false))
            .Throws<ArgumentException>();
    }

    /// <summary>An unavailable desktop never redirects a bare name to the process directory.</summary>
    /// <param name="path">The desktop-relative custom place.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SharedName)]
    [Arguments("shared\\child")]
    [Arguments("shared\\child\\")]
    [Arguments("shared\\child\\grandchild\\leaf")]
    public async Task UnavailableDesktopOmitsRelativeName(string path)
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => string.Empty);
        await Assert.That(result).IsNull();
    }

    /// <summary>Cancellation after desktop lookup prevents all filesystem work.</summary>
    /// <param name="path">The desktop-relative custom place.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SharedName)]
    [Arguments("shared\\child")]
    [Arguments("shared\\child\\")]
    [Arguments("shared\\child\\grandchild\\leaf")]
    public async Task CancellationAfterDesktopLookupStopsResolution(string path)
    {
        var cancelled = false;
        var resolved = false;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            () => cancelled,
            _ =>
            {
                cancelled = true;
                return Path.GetTempPath();
            },
            (_, _, _, _) =>
            {
                resolved = true;
                return null;
            });
        await Assert.That(result).IsNull();
        await Assert.That(resolved).IsFalse();
    }
}
