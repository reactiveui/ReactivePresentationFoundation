// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit file-dialog shortcut semantics without GTK state.</summary>
public sealed class GtkFileCustomPlacesProbeTests
{
    /// <summary>The relative child-directory fixture name.</summary>
    private const string ChildName = "child";

    /// <summary>The nested parent-directory fixture name.</summary>
    private const string ParentName = "parent";

    /// <summary>The desktop fixture directory name.</summary>
    private const string DesktopName = "desktop";

    /// <summary>The current-directory fixture name.</summary>
    private const string CurrentName = "current";

    /// <summary>The bounded worker wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>File and folder shortcuts use the prefix visible to a native string.</summary>
    /// <param name="fileDialog">Whether to select file-dialog semantics.</param>
    /// <param name="knownFolder">Whether the resolver supplies the path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task BothModesUseEmbeddedNullPrefix(bool fileDialog, bool knownFolder)
    {
        const string PathText = "place\0suffix";
        string? observed = null;
        using var probe = new GtkFolderCustomPlacesProbe(
            [knownFolder ? FileDialogCustomPlaces.Documents : new FileDialogCustomPlace(PathText)],
            knownFolder ? static (_, _) => PathText : null,
            candidate =>
            {
                observed = candidate;
                return true;
            },
            fileDialog: fileDialog ? new() : null);
        const string expected = "place";
        await Assert.That((await TakeAsync(probe)).SequenceEqual([expected])).IsTrue();
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>A file shortcut uses the existing directory before its NUL terminator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeUsesNullTerminatedExistingDirectory()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-nul-");
        try
        {
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace($"{root.FullName}\0suffix"), new FileDialogCustomPlace(root.FullName)],
                fileDialog: new());
            await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName, root.FullName])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Malformed text after NUL does not change the native shortcut prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeIgnoresMalformedNullSuffix()
    {
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("place\0\ud800")],
            directoryExists: candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return true;
            },
            fileDialog: new());
        await Assert.That((await TakeAsync(probe)).SequenceEqual(["place"])).IsTrue();
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>File-mode bare names resolve against the desktop directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeUsesDesktopForBareNames()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-cwd-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, ChildName)).FullName;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(ChildName), new FileDialogCustomPlace("missing"), new FileDialogCustomPlace(ChildName)],
                (knownFolder, path) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? root.FullName : path,
                useCapturedDirectory: true,
                capturedDirectory: root.FullName,
                fileDialog: new());
            await Assert.That((await TakeAsync(probe)).SequenceEqual([child, child])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A dot-prefixed place fails before the later place is resolved.</summary>
    /// <param name="place">The tested Shell-style relative syntax.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("./child")]
    [Arguments(".\\child")]
    public async Task DotPrefixedPlaceStopsResolution(string place)
    {
        var resolved = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(place), new FileDialogCustomPlace("later")],
            (knownFolder, path) =>
            {
                _ = knownFolder;
                _ = Interlocked.Increment(ref resolved);
                return path;
            },
            directoryExists: static _ => true);
        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
        await Assert.That(resolved).IsEqualTo(1);
    }

    /// <summary>An unavailable desktop does not fall back to the process directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BareNameSkipsUnavailableDesktop()
    {
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace(ChildName)],
            static (knownFolder, path) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? string.Empty : path,
            useCapturedDirectory: true,
            capturedDirectory: Path.GetTempPath());
        await Assert.That((await TakeAsync(probe)).Length).IsEqualTo(0);
    }

    /// <summary>A nested backslash path selects the desktop child rather than the current-directory child.</summary>
    /// <param name="fileDialog">Whether to use file-dialog semantics.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedBackslashUsesDesktop(bool fileDialog)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-nested-desktop-");
        try
        {
            var desktop = Directory.CreateDirectory(Path.Combine(root.FullName, DesktopName)).FullName;
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var expected = Directory.CreateDirectory(Path.Combine(desktop, ParentName, ChildName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(current, ParentName, ChildName));
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace($"{ParentName}\\{ChildName}")],
                (knownFolder, path) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? desktop : path,
                useCapturedDirectory: true,
                capturedDirectory: current,
                fileDialog: fileDialog ? new() : null);
            await Assert.That((await TakeAsync(probe)).SequenceEqual([expected])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A nested forward-slash path reports the observed Shell parsing error.</summary>
    /// <param name="fileDialog">Whether to use file-dialog semantics.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedForwardSlashFails(bool fileDialog)
    {
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace($"{ParentName}/{ChildName}")],
            directoryExists: static _ => true,
            fileDialog: fileDialog ? new() : null);
        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
    }

    /// <summary>A deeper backslash path resolves from the desktop despite a current-directory collision.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeepBackslashUsesDesktop()
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-deep-desktop-");
        try
        {
            var desktop = Directory.CreateDirectory(Path.Combine(root.FullName, DesktopName)).FullName;
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var expected = Directory.CreateDirectory(Path.Combine(desktop, ParentName, ChildName, "leaf")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(current, ParentName, ChildName, "leaf"));
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace($"{ParentName}\\{ChildName}\\leaf")],
                (knownFolder, path) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? desktop : path,
                useCapturedDirectory: true,
                capturedDirectory: current);
            await Assert.That((await TakeAsync(probe)).SequenceEqual([expected])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Backslash parent components are skipped; slash paths fail before later places.</summary>
    /// <param name="slash">Whether the path uses forward slashes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmbeddedParentFollowsShellBehavior(bool slash)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-parent-place-");
        try
        {
            var path = slash ? $"{ParentName}/{ChildName}/../leaf" : $"{ParentName}\\{ChildName}\\..\\leaf";
            using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(path), new FileDialogCustomPlace(root.FullName)]);
            if (slash)
            {
                await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
            }
            else
            {
                await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName])).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Mixed, repeated and dot components follow the observed first-separator behavior.</summary>
    /// <param name="path">The relative custom-place path.</param>
    /// <param name="throws">Whether Shell reports an argument failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("parent\\child/grandchild\\leaf", false)]
    [Arguments("parent\\child\\grandchild/leaf", false)]
    [Arguments("parent\\child\\\\grandchild\\leaf", false)]
    [Arguments("parent\\child//grandchild/leaf", false)]
    [Arguments("parent\\child\\.\\grandchild\\leaf", false)]
    [Arguments("parent/child\\grandchild/leaf", true)]
    [Arguments("parent/child\\\\grandchild\\leaf", true)]
    [Arguments("parent/child\\.\\grandchild\\leaf", true)]
    public async Task MixedRelativePathFollowsShellBehavior(string path, bool throws)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-mixed-place-");
        try
        {
            using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(path), new FileDialogCustomPlace(root.FullName)]);
            if (throws)
            {
                await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
            }
            else
            {
                await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName])).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Leading parent custom places fail before later places or captured-directory errors.</summary>
    /// <param name="path">The relative parent-prefixed place.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("..")]
    [Arguments("../")]
    [Arguments("..\\")]
    [Arguments("../parent")]
    [Arguments("..\\parent")]
    [Arguments("../parent/child")]
    [Arguments("..\\parent\\child")]
    [Arguments("..\\parent/child/")]
    public async Task LeadingParentPlaceFailsBeforeResolution(string path)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-parent-prefix-");
        try
        {
            var error = ExceptionDispatchInfo.Capture(new IOException("Captured directory unavailable"));
            using var probe = new GtkFolderCustomPlacesProbe([new(path), new(root.FullName)], useCapturedDirectory: true, fileDialog: new(error));
            await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the tested trailing separators against desktop and working-directory collisions.</summary>
    /// <param name="path">The relative custom place.</param>
    /// <param name="kind">Zero resolves on Desktop, one throws, two skips.</param>
    /// <param name="exists">Whether the Desktop target exists.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("parent\\", 0, true)]
    [Arguments("parent\\", 0, false)]
    [Arguments("parent\\child\\", 0, true)]
    [Arguments("parent\\child\\", 0, false)]
    [Arguments("parent/", 1, true)]
    [Arguments("parent/", 1, false)]
    [Arguments("parent\\child/", 2, true)]
    [Arguments("parent\\child/", 2, false)]
    [Arguments("parent\\child\\grandchild\\leaf\\", 0, true)]
    [Arguments("parent\\child\\grandchild\\leaf\\", 0, false)]
    [Arguments("parent/child\\grandchild\\leaf\\", 1, true)]
    [Arguments("parent\\child\\grandchild\\leaf/", 2, true)]
    [Arguments("parent\\child\\grandchild\\leaf\\\\", 2, true)]
    [Arguments("parent\\child\\grandchild\\leaf/\\", 2, true)]
    public async Task TrailingPlaceFollowsShellBehavior(string path, int kind, bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-trailing-");
        try
        {
            var desktop = Directory.CreateDirectory(Path.Combine(root.FullName, DesktopName)).FullName;
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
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
            Func<Guid, string?, string?> resolve = (knownFolder, value) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? desktop : value;
            using var probe = new GtkFolderCustomPlacesProbe([new(path), new(root.FullName)], resolve, useCapturedDirectory: true, capturedDirectory: current);
            var expectedFirst = kind == 0 && exists ? target : null;
            if (kind == 1)
            {
                await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<ArgumentException>();
            }
            else
            {
                string[] expected = expectedFirst is null ? [root.FullName] : [expectedFirst, root.FullName];
                await Assert.That((await TakeAsync(probe)).SequenceEqual(expected)).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A startup directory failure affects only a visited nonempty relative file shortcut.</summary>
    /// <param name="relative">Whether a relative path needs the failed capture.</param>
    /// <param name="argumentFailure">Whether capture failed with an argument error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task FileModeDefersCapturedDirectoryFailure(bool relative, bool argumentFailure)
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-error-");
        const string message = "The process directory is unavailable.";
        Exception expected = argumentFailure ? new ArgumentException(message) : new IOException(message);
        try
        {
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(string.Empty), new FileDialogCustomPlace(relative ? $"relative:{ChildName}" : root.FullName)],
                useCapturedDirectory: true,
                fileDialog: new(ExceptionDispatchInfo.Capture(expected)));
            if (relative)
            {
                await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
                await Assert.That(probe.TryTake(out _)).IsFalse();
            }
            else
            {
                await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName])).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Desktop lookup failures are not treated as malformed filesystem paths.</summary>
    /// <param name="fileDialog">Whether to use file-dialog mode.</param>
    /// <param name="nested">Whether to use a nested desktop-relative path.</param>
    /// <param name="errorKind">The injected lookup failure type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, 0)]
    [Arguments(false, true, 1)]
    [Arguments(true, false, 1)]
    [Arguments(true, true, 2)]
    public async Task DesktopLookupFailureIsNotSwallowed(bool fileDialog, bool nested, int errorKind)
    {
        const string message = "Desktop lookup failed";
        Exception expected = errorKind switch
        {
            0 => new ArgumentException(message),
            1 => new NotSupportedException(message),
            _ => new PathTooLongException(message),
        };
        var reads = 0;
        var path = nested ? $"{ParentName}\\{ChildName}\\" : ChildName;
        Func<Guid, string?, string?> resolve = (knownFolder, value) =>
        {
            if (knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder)
            {
                throw expected;
            }

            _ = Interlocked.Increment(ref reads);
            return value;
        };
        IList<FileDialogCustomPlace> places = [new(path), new(Path.GetTempPath())];
        using var probe = new GtkFolderCustomPlacesProbe(places, resolve, fileDialog: fileDialog ? new() : null);
        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
        await Assert.That(reads).IsEqualTo(1);
    }

    /// <summary>Closing during file-path resolution abandons later filesystem and descriptor work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeDisposalStopsBlockedResolution()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var resolutions = 0;
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("first"), new FileDialogCustomPlace("later")],
            (knownFolder, path) =>
            {
                _ = Interlocked.Increment(ref resolutions);
                started.Set();
                try
                {
                    _ = release.Wait(Timeout);
                    return path;
                }
                finally
                {
                    finished.Set();
                }
            },
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return true;
            },
            fileDialog: new());
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Task.Run(probe.Dispose).WaitAsync(Timeout);
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
            await Assert.That(resolutions).IsEqualTo(1);
            await Assert.That(reads).IsEqualTo(0);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Consumes a completed worker result.</summary>
    /// <param name="probe">The pending probe.</param>
    /// <returns>The resolved paths.</returns>
    private static async Task<string[]> TakeAsync(GtkFolderCustomPlacesProbe probe)
    {
        string[] result = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        return result;
    }

    /// <summary>Consumes a deferred worker failure.</summary>
    /// <param name="probe">The pending probe.</param>
    /// <returns>The original failure.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFolderCustomPlacesProbe probe)
    {
        Exception? failure = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _);
                }
                catch (Exception exception)
                {
                    failure = exception;
                    return true;
                }
            },
            Timeout)).IsTrue();
        return failure;
    }
}
