// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace CustomPlaceConfigurationOracle;

/// <summary>Checks rooted drive component-length handling through genuine WPF.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks a missing component at the root or beneath a parent.</summary>
    /// <param name="parent">The parent-directory fixture.</param>
    /// <param name="length">The length of the missing component.</param>
    /// <param name="rejected">Whether WPF rejects the place.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("root", 255, false)]
    [Arguments("root", 256, true)]
    [Arguments("root", 512, true)]
    [Arguments("nested", 255, false)]
    [Arguments("nested", 256, true)]
    [Arguments("missing", 256, false)]
    [Arguments("windows", 256, true)]
    public async Task RootedDriveLengthObservation(string parent, int length, bool rejected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveLengthObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        var parentPath = parent switch
        {
            "root" or "nested" => root,
            "windows" => Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            _ => Path.Combine(root, $"rpf-missing-{Guid.NewGuid():N}"),
        };
        string component = new('a', length);
        var path = parent == "nested" ? Path.Combine(parentPath, component, "leaf") : Path.Combine(parentPath, component);
        var observed = await ObserveBoundary(path);
        if (rejected)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
        }
    }

    /// <summary>Checks Unicode component lengths as seen by the Shell.</summary>
    /// <param name="unit">The Unicode text repeated in the component.</param>
    /// <param name="count">The repetition count.</param>
    /// <param name="rejected">Whether WPF rejects the place.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("é", 255, false)]
    [Arguments("é", 256, true)]
    [Arguments("😀", 127, false)]
    [Arguments("😀", 128, true)]
    public async Task RootedDriveUnicodeLengthObservation(string unit, int count, bool rejected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveUnicodeLengthObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        var component = string.Concat(Enumerable.Repeat(unit, count));
        var observed = await ObserveBoundary(Path.Combine(root, component));
        if (rejected)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
        }
    }

    /// <summary>Checks the length boundary before the native string terminator.</summary>
    /// <param name="length">The component length before NUL.</param>
    /// <param name="rejected">Whether WPF rejects the visible component.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(255, false)]
    [Arguments(256, true)]
    public async Task RootedDriveNulLengthObservation(int length, bool rejected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveNulLengthObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        string component = new('a', length);
        var observed = await ObserveBoundary($"{Path.Combine(root, component)}\0ignored");
        if (rejected)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
        }
    }

    /// <summary>Checks a long total path with individually valid components.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RootedDriveLongTotalLengthObservation()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveLongTotalLengthObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        const int componentLength = 130;
        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        string first = new('a', componentLength);
        string second = new('b', componentLength);
        var observed = await ObserveBoundary(Path.Combine(root, first, second));
        await Assert.That(observed.Error).IsNull();
        await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
    }

    /// <summary>Checks long suffixes with a bad first component or valid individual components.</summary>
    /// <param name="kind">The spelling under observation.</param>
    /// <param name="rejected">Whether the Shell rejects it before the later place.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("invalid", true)]
    [Arguments("valid", false)]
    [Arguments("trailing", false)]
    public async Task RootedDriveLongSuffixObservation(string kind, bool rejected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveLongSuffixObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        const int componentLength = 130;
        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        var first = kind == "invalid" ? "bad:first" : $"rpf-missing-{Guid.NewGuid():N}";
        string second = new('a', componentLength);
        string third = new('b', componentLength);
        var path = Path.Combine(root, first, second, third);
        if (kind == "trailing")
        {
            path += "\\";
        }

        var observed = await ObserveBoundary(path);
        if (rejected)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
        }
    }
}
