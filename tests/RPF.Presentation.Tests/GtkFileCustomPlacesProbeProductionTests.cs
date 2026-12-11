// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit file-dialog shortcut semantics in the production assembly.</summary>
public sealed class GtkFileCustomPlacesProbeProductionTests
{
    /// <summary>The relative child-directory fixture name.</summary>
    private const string ChildName = "child";

    /// <summary>The nested parent-directory fixture name.</summary>
    private const string ParentName = "parent";

    /// <summary>The desktop fixture directory name.</summary>
    private const string DesktopName = "desktop";

    /// <summary>The current-directory fixture name.</summary>
    private const string CurrentName = "current";

    /// <summary>The production probe type name.</summary>
    private const string ProbeTypeName = "Microsoft.Win32.GtkFolderCustomPlacesProbe";

    /// <summary>The production result method name.</summary>
    private const string TakeMethodName = "TryTake";

    /// <summary>The production file-dialog options type name.</summary>
    private const string OptionsTypeName = "FileDialogOptions";

    /// <summary>The platform requirement for literal Unix path fixtures.</summary>
    private const string UnixLiteralFixture = "The fixture uses Unix literal backslash and colon characters.";

    /// <summary>The bounded worker wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Drive-relative places fail before resolving a later place.</summary>
    /// <param name="path">The drive-relative custom-place spelling.</param>
    /// <returns>The assertion task.</returns>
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
    public async Task ProductionDriveRelativePlaceFailsBeforeLaterPlace(string path)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-place-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, true, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Forward-slash paths with a later colon fail before the next custom place.</summary>
    /// <param name="path">A spelling observed to fail in WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing-rpf/a:first")]
    [Arguments("missing-rpf/:first")]
    [Arguments("missing-rpf/a_:")]
    [Arguments("missing-rpf/a_:/child")]
    [Arguments("missing-rpf/a_:\\child")]
    public async Task ProductionSlashBeforeColonFailsBeforeLaterPlace(string path)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-slash-colon-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, true, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Invalid rooted drive spellings fail before the next GTK custom place.</summary>
    /// <param name="path">A rooted drive spelling rejected by WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("C:/a:first")]
    [Arguments("C:\\a:first")]
    [Arguments("C:/")]
    [Arguments("C:/Windows")]
    [Arguments("C:\\Windows/System32")]
    [Arguments("C:\\nonexistent-rpf/child")]
    public async Task ProductionRootedDriveInvalidSyntaxFailsBeforeLaterPlace(string path)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-rooted-drive-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, true, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Checks WPF's first rooted-drive component length boundary.</summary>
    /// <param name="length">The length of the first component.</param>
    /// <param name="nested">Whether another component follows.</param>
    /// <param name="rejected">Whether WPF rejects the place.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(255, false, false)]
    [Arguments(256, false, true)]
    [Arguments(255, true, false)]
    [Arguments(256, true, true)]
    public async Task ProductionRootedDriveFirstComponentLengthFollowsWpf(int length, bool nested, bool rejected)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-length-");
        try
        {
            var path = $"C:\\{new string('a', length)}{(nested ? "\\leaf" : string.Empty)}";
            await CheckProductionPathAsync(path, root.FullName, rejected, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Checks the first component length in UTF-16 units.</summary>
    /// <param name="unit">The repeated Unicode text.</param>
    /// <param name="count">The number of repetitions.</param>
    /// <param name="rejected">Whether WPF rejects the place.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("é", 255, false)]
    [Arguments("é", 256, true)]
    [Arguments("😀", 127, false)]
    [Arguments("😀", 128, true)]
    public async Task ProductionRootedDriveUnicodeComponentLengthFollowsWpf(string unit, int count, bool rejected)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-unicode-length-");
        try
        {
            var path = $"C:\\{string.Concat(Enumerable.Repeat(unit, count))}";
            await CheckProductionPathAsync(path, root.FullName, rejected, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Checks the component length before a native string terminator.</summary>
    /// <param name="length">The component length before NUL.</param>
    /// <param name="rejected">Whether the visible component is rejected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(255, false)]
    [Arguments(256, true)]
    public async Task ProductionRootedDriveNulComponentLengthFollowsWpf(int length, bool rejected)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-nul-length-");
        try
        {
            var path = $"C:\\{new string('a', length)}\0ignored";
            await CheckProductionPathAsync(path, root.FullName, rejected, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>A missing first drive component is skipped before checking a later component.</summary>
    /// <param name="child">The later invalid component spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("child:first")]
    [Arguments("child/leaf")]
    public async Task ProductionRootedDriveMissingParentIsSkippedBeforeLaterInvalidChild(string child)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-parent-");
        try
        {
            var path = $"C:\\rpf-missing-{Guid.NewGuid():N}\\{child}";
            await CheckProductionPathAsync(path, root.FullName, false, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Checks later syntax against a corresponding existing Unix literal parent.</summary>
    /// <param name="child">The later invalid component spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("child:first")]
    [Arguments("child/leaf")]
    public async Task ProductionRootedDriveExistingLiteralParentRejectsLaterInvalidChild(string child)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLiteralFixture);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-existing-");
        try
        {
            var parent = $"C:\\rpf-parent-{Guid.NewGuid():N}";
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, parent));
            await CheckProductionPathAsync($"{parent}\\{child}", root.FullName, true, current: root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks each corresponding Unix literal parent in order.</summary>
    /// <param name="existingParents">The number of leading parents to create.</param>
    /// <param name="child">The invalid later component.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, "child:first")]
    [Arguments(1, "child:first")]
    [Arguments(2, "child:first")]
    [Arguments(0, "child/leaf")]
    [Arguments(1, "child/leaf")]
    [Arguments(2, "child/leaf")]
    [Arguments(0, "long")]
    [Arguments(1, "long")]
    [Arguments(2, "long")]
    public async Task ProductionRootedDriveNestedLiteralParentsAreCheckedInOrder(int existingParents, string child)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLiteralFixture);
            return;
        }

        const int bothParents = 2;
        var root = Directory.CreateTempSubdirectory("rpf-gtk-drive-nested-");
        try
        {
            var first = $"C:\\rpf-parent-{Guid.NewGuid():N}";
            var second = $"{first}\\second";
            if (existingParents >= 1)
            {
                _ = Directory.CreateDirectory(Path.Combine(root.FullName, first));
            }

            if (existingParents is 0 or bothParents)
            {
                _ = Directory.CreateDirectory(Path.Combine(root.FullName, second));
            }

            const int overlongComponentLength = 256;
            var component = child == "long" ? new string('a', overlongComponentLength) : child;
            await CheckProductionPathAsync($"{second}\\{component}", root.FullName, existingParents == bothParents, current: root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks rooted parents against relative and separator-terminated captured directories.</summary>
    /// <param name="relative">Whether the captured directory is process-relative.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProductionRootedDriveParentUsesCapturedDirectorySpelling(bool relative)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLiteralFixture);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-rooted-base-");
        try
        {
            const string parent = "C:\\rpf-parent";
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, parent));
            var current = relative ? Path.GetRelativePath(Environment.CurrentDirectory, root.FullName) : root.FullName + Path.DirectorySeparatorChar;
            await CheckProductionPathAsync($"{parent}\\child:first", root.FullName, true, current: current);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks WPF long-suffix observations in both production chooser modes.</summary>
    /// <param name="kind">The observed spelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("invalid")]
    [Arguments("valid")]
    [Arguments("trailing")]
    public async Task ProductionRootedDriveLongSuffixFollowsWpf(string kind)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLiteralFixture);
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

        var root = Directory.CreateTempSubdirectory("rpf-gtk-long-suffix-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, kind == "invalid", current: root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks long colon prefixes in both production chooser modes.</summary>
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
    public async Task ProductionLongColonPrefixFollowsShellDisposition(int length, bool invalid)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-long-colon-");
        try
        {
            var path = $"{new string('a', length)}{(invalid ? "_" : string.Empty)}:first";
            await CheckProductionPathAsync(path, root.FullName, invalid, current: root.FullName);
        }
        finally
        {
            root.Delete();
        }
    }

    /// <summary>Absolute Unix colon names and multi-character prefixes remain usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProductionUnixColonControlsRemainUsable()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("A colon is not a Windows directory-name character.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-colon-controls-");
        try
        {
            var absolute = Directory.CreateDirectory(Path.Combine(root.FullName, "C:first")).FullName;
            var scheme = Directory.CreateDirectory(Path.Combine(root.FullName, "rpf:folder")).FullName;
            var multi = Directory.CreateDirectory(Path.Combine(root.FullName, "11:first")).FullName;
            var plus = Directory.CreateDirectory(Path.Combine(root.FullName, "+a:first")).FullName;
            var bareDrive = Directory.CreateDirectory(Path.Combine(root.FullName, "C:")).FullName;
            var backslashDrive = Directory.CreateDirectory(Path.Combine(root.FullName, "C:\\")).FullName;
            const string shellName = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
            var literal = Directory.CreateDirectory(Path.Combine(root.FullName, shellName)).FullName;
            var next = Directory.CreateDirectory(Path.Combine(root.FullName, "next")).FullName;
            await CheckProductionPathAsync(absolute, next, false, current: root.FullName, expectedFirst: absolute);
            await CheckProductionPathAsync("rpf:folder", next, false, current: root.FullName, expectedFirst: scheme);
            await CheckProductionPathAsync("11:first", next, false, current: root.FullName, expectedFirst: multi);
            await CheckProductionPathAsync("+a:first", next, false, current: root.FullName, expectedFirst: plus);
            await CheckProductionPathAsync("C:", next, false, current: root.FullName, expectedFirst: bareDrive);
            await CheckProductionPathAsync("C:\\", next, false, current: root.FullName, expectedFirst: backslashDrive);
            await CheckProductionPathAsync(shellName, next, false, current: root.FullName, expectedFirst: literal);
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
    public async Task ProductionEmbeddedParentFollowsShellBehavior(bool slash)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-parent-place-");
        try
        {
            var path = slash ? $"{ParentName}/{ChildName}/../leaf" : $"{ParentName}\\{ChildName}\\..\\leaf";
            await CheckProductionPathAsync(path, root.FullName, slash);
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
    public async Task ProductionMixedRelativePathFollowsShellBehavior(string path, bool throws)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-mixed-place-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, throws);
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
    public async Task ProductionLeadingParentPlaceFailsBeforeResolution(string path)
    {
        var root = Directory.CreateTempSubdirectory("rpf-gtk-parent-prefix-");
        try
        {
            await CheckProductionPathAsync(path, root.FullName, true);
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
    public async Task ProductionTrailingPlaceFollowsShellBehavior(string path, int kind, bool exists)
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
            var expectedFirst = kind == 0 && exists ? target : null;
            await CheckProductionPathAsync(path, root.FullName, kind == 1, desktop, current, expectedFirst);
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
    public async Task ProductionDesktopLookupFailureIsNotSwallowed(bool fileDialog, bool nested, int errorKind)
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
        var type = typeof(OpenFolderDialog).Assembly.GetType(ProbeTypeName, throwOnError: true)!;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var optionsType = type.GetNestedType(OptionsTypeName, BindingFlags.NonPublic)!;
        var options = fileDialog ? optionsType.GetConstructor(instance, null, [typeof(ExceptionDispatchInfo)], null)!.Invoke([null]) : null;
        using var production = (IDisposable)Activator.CreateInstance(type, instance, null, [places, resolve, null, false, null, null, options], null)!;
        var take = type.GetMethod(TakeMethodName, instance)!;
        Exception? actual = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return (bool)take.Invoke(production, [null])!;
                }
                catch (TargetInvocationException exception)
                {
                    actual = exception.InnerException;
                    return true;
                }
            },
            Timeout)).IsTrue();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(reads).IsEqualTo(1);
    }

    /// <summary>A file-dialog rooted-parent lookup preserves a captured-directory failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProductionRootedDriveParentPropagatesCapturedDirectoryFailure()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(UnixLiteralFixture);
            return;
        }

        var expected = new IOException("Captured directory failed.");
        var type = typeof(OpenFolderDialog).Assembly.GetType(ProbeTypeName, throwOnError: true)!;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var optionsType = type.GetNestedType(OptionsTypeName, BindingFlags.NonPublic)!;
        var options = optionsType.GetConstructor(instance, null, [typeof(ExceptionDispatchInfo)], null)!.Invoke([ExceptionDispatchInfo.Capture(expected)]);
        IList<FileDialogCustomPlace> places = [new("C:\\first\\child:first"), new(Path.GetTempPath())];
        using var production = (IDisposable)Activator.CreateInstance(type, instance, null, [places, null, null, true, Path.GetTempPath(), null, options], null)!;
        var take = type.GetMethod(TakeMethodName, instance)!;
        Exception? actual = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return (bool)take.Invoke(production, [null])!;
                }
                catch (TargetInvocationException exception)
                {
                    actual = exception.InnerException;
                    return true;
                }
            },
            Timeout)).IsTrue();
        await Assert.That(actual).IsSameReferenceAs(expected);
    }

    /// <summary>Checks the probe in the actual framework assembly, rather than its linked test copy.</summary>
    /// <param name="fileDialog">Whether file-dialog mode is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProductionProbeUsesNativePrefixAndSkipsMalformedPlace(bool fileDialog)
    {
        var framework = typeof(OpenFolderDialog).Assembly;
        var type = framework.GetType(ProbeTypeName, throwOnError: true)!;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var optionsType = type.GetNestedType(OptionsTypeName, BindingFlags.NonPublic)!;
        var options = fileDialog ? optionsType.GetConstructor(instance, null, [typeof(ExceptionDispatchInfo)], null)!.Invoke([null]) : null;
        IList<FileDialogCustomPlace> places = [new("\ud800"), new("place\0\ud800"), new(ChildName)];
        Func<string, bool> exists = static _ => true;
        using var probe = (IDisposable)Activator.CreateInstance(type, instance, null, [places, null, exists, false, null, null, options], null)!;
        var take = type.GetMethod(TakeMethodName, instance)!;
        object?[] arguments = [null];
        await Assert.That(SpinWait.SpinUntil(() => (bool)take.Invoke(probe, arguments)!, Timeout)).IsTrue();
        await Assert.That(((string[])arguments[0]!).SequenceEqual(["place", ChildName])).IsTrue();
    }

    /// <summary>The production probe resolves desktop names despite a current-directory collision.</summary>
    /// <param name="nested">Whether to use the verified nested backslash form.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProductionProbeUsesDesktopForName(bool nested)
    {
        var root = Directory.CreateTempSubdirectory("rpf-production-desktop-");
        try
        {
            var desktop = Directory.CreateDirectory(Path.Combine(root.FullName, DesktopName)).FullName;
            var current = Directory.CreateDirectory(Path.Combine(root.FullName, CurrentName)).FullName;
            var relative = nested ? Path.Combine(ParentName, ChildName) : ChildName;
            var expected = Directory.CreateDirectory(Path.Combine(desktop, relative)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(current, relative));
            var type = typeof(OpenFolderDialog).Assembly.GetType(ProbeTypeName, throwOnError: true)!;
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var place = nested ? $"{ParentName}\\{ChildName}" : ChildName;
            IList<FileDialogCustomPlace> places = [new(place), new(place)];
            Func<Guid, string?, string?> resolve = (knownFolder, path) =>
                knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? desktop : path;
            using var probe = (IDisposable)Activator.CreateInstance(type, instance, null, [places, resolve, null, true, current, null, null], null)!;
            var take = type.GetMethod(TakeMethodName, instance)!;
            object?[] arguments = [null];
            await Assert.That(SpinWait.SpinUntil(() => (bool)take.Invoke(probe, arguments)!, Timeout)).IsTrue();
            await Assert.That(((string[])arguments[0]!).SequenceEqual([expected, expected])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the actual framework probe in both file and folder modes.</summary>
    /// <param name="path">The custom-place spelling.</param>
    /// <param name="nextPath">A valid following place.</param>
    /// <param name="throws">Whether the first place fails.</param>
    /// <param name="desktop">The optional Desktop directory override.</param>
    /// <param name="current">The optional captured directory override.</param>
    /// <param name="expectedFirst">The expected first place, when resolved.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckProductionPathAsync(string path, string nextPath, bool throws, string? desktop = null, string? current = null, string? expectedFirst = null)
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType(ProbeTypeName, throwOnError: true)!;
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var optionsType = type.GetNestedType(OptionsTypeName, BindingFlags.NonPublic)!;
        foreach (var fileDialog in new[] { false, true })
        {
            var options = fileDialog ? optionsType.GetConstructor(instance, null, [typeof(ExceptionDispatchInfo)], null)!.Invoke([null]) : null;
            IList<FileDialogCustomPlace> places = [new(path), new(nextPath)];
            Func<Guid, string?, string?>? resolve = desktop is null ? null : (knownFolder, value) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? desktop : value;
            using var production = (IDisposable)Activator.CreateInstance(type, instance, null, [places, resolve, null, current is not null, current, null, options], null)!;
            var take = type.GetMethod(TakeMethodName, instance)!;
            object?[] arguments = [null];
            Exception? failure = null;
            await Assert.That(SpinWait.SpinUntil(
                () =>
                {
                    try
                    {
                        return (bool)take.Invoke(production, arguments)!;
                    }
                    catch (TargetInvocationException exception)
                    {
                        failure = exception.InnerException;
                        return true;
                    }
                },
                Timeout)).IsTrue();
            if (throws)
            {
                await Assert.That(failure).IsTypeOf<ArgumentException>();
            }
            else
            {
                await Assert.That(failure).IsNull();
                string[] expected = expectedFirst is null ? [nextPath] : [expectedFirst, nextPath];
                await Assert.That(((string[])arguments[0]!).SequenceEqual(expected)).IsTrue();
            }
        }
    }
}
