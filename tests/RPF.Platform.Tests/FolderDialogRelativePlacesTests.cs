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

    /// <summary>The Windows rooted-drive delegation skip reason.</summary>
    private const string WindowsRootedDrive = "Windows delegates rooted drive paths to the native Shell.";

    /// <summary>Drive-relative syntax fails before filesystem or desktop resolution.</summary>
    /// <param name="path">The drive-relative custom-place spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("C:first")]
    [Arguments("c:.")]
    [Arguments("Z:missing")]
    [Arguments("C:first\\child")]
    [Arguments("C:first/child")]
    [Arguments("1:first")]
    [Arguments("é:first")]
    [Arguments("+:first")]
    [Arguments("@:first")]
    [Arguments("_:first")]
    [Arguments(":first")]
    [Arguments(":")]
    [Arguments(":/first")]
    [Arguments(":\\first")]
    [Arguments("1:")]
    [Arguments("1:/first")]
    [Arguments("1:\\first")]
    [Arguments("é:")]
    [Arguments("é:/first")]
    [Arguments("éé:first")]
    [Arguments("😀:first")]
    [Arguments("aé:first")]
    [Arguments("éa:first")]
    [Arguments("a_:first")]
    [Arguments("a$:first")]
    [Arguments("_a:first")]
    [Arguments("a%:first")]
    [Arguments("a@:first")]
    [Arguments("a :first")]
    [Arguments("a~:first")]
    [Arguments("a!:first")]
    [Arguments("long_:first")]
    [Arguments("long$:first")]
    [Arguments("a_:")]
    [Arguments("a_:/first")]
    [Arguments("a_:\\first")]
    public async Task DriveRelativePlaceFailsBeforeResolution(string path)
    {
        var resolved = false;
        var error = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            static _ => throw new InvalidOperationException("No desktop lookup is needed"),
            (_, _, _, _) =>
            {
                resolved = true;
                return null;
            })).Throws<ArgumentException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(error.ParamName).IsNull();
        await Assert.That(resolved).IsFalse();
    }

    /// <summary>Forward-slash paths with a later colon fail before resolving a custom place.</summary>
    /// <param name="path">A spelling observed to fail in WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing-rpf/a:first")]
    [Arguments("missing-rpf/:first")]
    [Arguments("missing-rpf/a_:")]
    [Arguments("missing-rpf/a_:/child")]
    [Arguments("missing-rpf/a_:\\child")]
    public async Task SlashBeforeColonFailsBeforeResolution(string path)
    {
        var resolved = false;
        var error = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: (_, _, _, _) =>
            {
                resolved = true;
                return null;
            })).Throws<ArgumentException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(resolved).IsFalse();
    }

    /// <summary>Windows-rooted places with tested invalid Shell syntax fail on Unix.</summary>
    /// <param name="path">A rooted drive spelling rejected by WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("C:/a:first")]
    [Arguments("C:\\a:first")]
    [Arguments("C:/")]
    [Arguments("C:/Windows")]
    [Arguments("C:\\Windows/System32")]
    [Arguments("C:\\nonexistent-rpf/child")]
    public async Task RootedDriveInvalidSyntaxFailsBeforeResolution(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var resolved = false;
        var error = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: (_, _, _, _) =>
            {
                resolved = true;
                return null;
            })).Throws<ArgumentException>();
        await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(resolved).IsFalse();
    }

    /// <summary>Backslash-only drive paths and multi-character schemes remain available.</summary>
    /// <param name="path">The control spelling.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("C:\\")]
    [Arguments("C:\\nonexistent-rpf\\child")]
    [Arguments("ab:/a:first")]
    public async Task RootedDriveAndSchemeControlsArePassedThrough(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

    /// <summary>Checks classifier syntax for long rooted-drive suffixes and a final delimiter.</summary>
    /// <param name="length">The length of the ordinary suffix.</param>
    /// <param name="invalid">Whether the suffix ends with a colon.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(32, false)]
    [Arguments(32, true)]
    [Arguments(128, false)]
    [Arguments(128, true)]
    [Arguments(512, true)]
    public async Task RootedDriveLongSuffixSyntaxChecksFinalDelimiter(int length, bool invalid)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var path = $"C:\\{new string('a', length)}{(invalid ? ":" : string.Empty)}";
        if (invalid)
        {
            await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false)).Throws<ArgumentException>();
        }
        else
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false,
                resolvePath: static (value, _, _, _) => value);
            await Assert.That(result).IsEqualTo(path);
        }
    }

    /// <summary>Checks the Shell's first rooted component length boundary.</summary>
    /// <param name="length">The first component length in UTF-16 units.</param>
    /// <param name="rejected">Whether WPF rejects the component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(255, false)]
    [Arguments(256, true)]
    public async Task RootedDriveFirstComponentLengthFollowsWpf(int length, bool rejected)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var path = $"C:\\{new string('a', length)}";
        if (rejected)
        {
            await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false)).Throws<ArgumentException>();
        }
        else
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false,
                resolvePath: static (value, _, _, _) => value);
            await Assert.That(result).IsEqualTo(path);
        }
    }

    /// <summary>A long total path remains available when its first component is within the limit.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RootedDriveLongTotalLengthDoesNotRejectShortFirstComponent()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        const int componentLength = 130;
        var path = $"C:\\{new string('a', componentLength)}\\{new string('b', componentLength)}";
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

    /// <summary>Checks parents in order before rejecting a later invalid component.</summary>
    /// <param name="existingParents">The number of existing prefixes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task RootedDriveParentLookupPrecedesLaterInvalidComponent(int existingParents)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        const string first = "C:\\first";
        const string second = "C:\\first\\second";
        const string path = "C:\\first\\second\\child:first";
        const int firstParent = 1;
        const int bothParents = 2;
        var visited = new List<string?>();
        Func<string?, string?, ExceptionDispatchInfo?, Func<bool>, string?> resolve = (value, _, _, _) =>
        {
            visited.Add(value);
            return (value == first && existingParents >= firstParent) || (value == second && existingParents >= bothParents) ? value : null;
        };

        if (existingParents == bothParents)
        {
            var error = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false,
                resolvePath: resolve)).Throws<ArgumentException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        }
        else
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false,
                resolvePath: resolve);
            await Assert.That(result).IsNull();
        }

        var expected = existingParents == 0 ? new[] { first } : new[] { first, second };
        await Assert.That(visited.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Stops before checking another parent or publishing a syntax error when cancelled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootedDriveParentLookupObservesCancellation()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var cancelled = false;
        var calls = 0;
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, "C:\\first\\second\\child:first", null),
            Path.GetTempPath(),
            null,
            () => cancelled,
            resolvePath: (value, _, _, _) =>
            {
                calls++;
                cancelled = true;
                return value;
            });

        await Assert.That(result).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>The synchronous place list skips a missing rooted parent before the next place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootedDriveMissingParentDoesNotStopSynchronousPlaceList()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var missing = $"C:\\rpf-missing-{Guid.NewGuid():N}\\child:first";
        var next = Path.GetTempPath();
        var paths = FolderDialogPlaces.Resolve([new(missing), new(next)]);
        await Assert.That(paths.Length).IsEqualTo(1);
        await Assert.That(paths[0]).IsEqualTo(next);
    }

    /// <summary>A captured-directory failure skips a rooted place before its later syntax error.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RootedDriveParentLookupSkipsWhenCapturedDirectoryFailed()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var error = ExceptionDispatchInfo.Capture(new IOException(CurrentUnavailable));
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, "C:\\first\\child:first", null),
            Path.GetTempPath(),
            error,
            static () => false);
        await Assert.That(result).IsNull();
    }

    /// <summary>Checks rooted parents against relative and separator-terminated captured directories.</summary>
    /// <param name="relative">Whether the captured directory is process-relative.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RootedDriveParentUsesCapturedDirectorySpelling(bool relative)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-rooted-base-");
        try
        {
            const string parent = "C:\\rpf-parent";
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, parent));
            var current = relative ? Path.GetRelativePath(Environment.CurrentDirectory, root.FullName) : root.FullName + Path.DirectorySeparatorChar;
            var place = new FolderDialogPlaceSnapshot(Guid.Empty, $"{parent}\\child:first", null);
            await Assert.That(() => FolderDialogPlaces.ResolveCancellable(place, current, null, static () => false)).Throws<ArgumentException>();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks later syntax against a real Unix literal parent directory.</summary>
    /// <param name="parentExists">Whether the corresponding literal parent exists.</param>
    /// <param name="child">The later invalid spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, "child:first")]
    [Arguments(true, "child:first")]
    [Arguments(false, "child/leaf")]
    [Arguments(true, "child/leaf")]
    [Arguments(false, "long")]
    [Arguments(true, "long")]
    public async Task RootedDriveLiteralParentControlsLaterInvalidComponent(bool parentExists, string child)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-rooted-parent-");
        try
        {
            var parent = $"C:\\rpf-parent-{Guid.NewGuid():N}";
            if (parentExists)
            {
                _ = Directory.CreateDirectory(Path.Combine(root.FullName, parent));
            }

            const int overlongComponentLength = 256;
            var component = child == "long" ? new string('a', overlongComponentLength) : child;
            var place = new FolderDialogPlaceSnapshot(Guid.Empty, $"{parent}\\{component}", null);
            if (parentExists)
            {
                await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                    place,
                    root.FullName,
                    null,
                    static () => false)).Throws<ArgumentException>();
            }
            else
            {
                var result = FolderDialogPlaces.ResolveCancellable(place, root.FullName, null, static () => false);
                await Assert.That(result).IsNull();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks long suffixes whose individual components are within the Shell limit.</summary>
    /// <param name="kind">The observed WPF spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("invalid")]
    [Arguments("valid")]
    [Arguments("trailing")]
    public async Task RootedDriveLongSuffixFollowsWpf(string kind)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsRootedDrive);
            return;
        }

        const int componentLength = 130;
        string second = new('a', componentLength);
        string third = new('b', componentLength);
        var first = kind == "invalid" ? "bad:first" : $"rpf-missing-{Guid.NewGuid():N}";
        var path = $"C:\\{first}\\{second}\\{third}";
        if (kind == "trailing")
        {
            path += "\\";
        }

        var place = new FolderDialogPlaceSnapshot(Guid.Empty, path, null);
        if (kind == "invalid")
        {
            var error = await Assert.That(() => FolderDialogPlaces.ResolveCancellable(place, Path.GetTempPath(), null, static () => false)).Throws<ArgumentException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        }
        else
        {
            var result = FolderDialogPlaces.ResolveCancellable(place, Path.GetTempPath(), null, static () => false);
            await Assert.That(result).IsNull();
        }
    }

    /// <summary>Cancellation takes precedence over the drive-relative error.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task CancelledDriveRelativePlaceIsNotResolved()
    {
        var result = FolderDialogPlaces.ResolveCancellable(new(Guid.Empty, "C:first", null), Path.GetTempPath(), null, static () => true);
        await Assert.That(result).IsNull();
    }

    /// <summary>A multi-character prefix observed to reach the Windows Shell remains available.</summary>
    /// <param name="path">The observed or separator-qualified spelling.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("11:first")]
    [Arguments("ab:first")]
    [Arguments("1a:first")]
    [Arguments("+a:first")]
    [Arguments("a-:first")]
    [Arguments(".a:first")]
    [Arguments("a.:first")]
    [Arguments("a+:first")]
    [Arguments("00:first")]
    [Arguments("-a:first")]
    [Arguments("parent\\a_:first")]
    public async Task MultiCharacterColonPrefixIsPassedThrough(string path)
    {
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

    /// <summary>Checks longer observed valid and invalid prefixes.</summary>
    /// <param name="length">The number of ASCII letters.</param>
    /// <param name="invalid">Whether the prefix has an invalid suffix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(32, false)]
    [Arguments(32, true)]
    [Arguments(128, false)]
    [Arguments(128, true)]
    [Arguments(512, false)]
    [Arguments(512, true)]
    public async Task LongColonPrefixFollowsObservedShellDisposition(int length, bool invalid)
    {
        var path = $"{new string('a', length)}{(invalid ? "_" : string.Empty)}:first";
        if (invalid)
        {
            await Assert.That(() => FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false)).Throws<ArgumentException>();
        }
        else
        {
            var result = FolderDialogPlaces.ResolveCancellable(
                new(Guid.Empty, path, null),
                Path.GetTempPath(),
                null,
                static () => false,
                resolvePath: static (value, _, _, _) => value);
            await Assert.That(result).IsEqualTo(path);
        }
    }

    /// <summary>A valid Windows Shell namespace spelling is not rejected as an empty prefix.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ShellNamespaceIsNotRejectedAsEmptyPrefix()
    {
        const string path = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

    /// <summary>Absolute Unix names containing a colon remain representable.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task AbsoluteUnixColonNameRemainsUsable()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("A colon is not a Windows directory-name character.");
            return;
        }

        var path = Path.Combine(Path.GetTempPath(), "C:first");
        var result = FolderDialogPlaces.ResolveCancellable(
            new(Guid.Empty, path, null),
            Path.GetTempPath(),
            null,
            static () => false,
            resolvePath: static (value, _, _, _) => value);
        await Assert.That(result).IsEqualTo(path);
    }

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
