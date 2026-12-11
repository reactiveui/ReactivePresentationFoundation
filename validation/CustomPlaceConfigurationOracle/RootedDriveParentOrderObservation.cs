// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace CustomPlaceConfigurationOracle;

/// <summary>Checks how parent existence affects later invalid components.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks the order of parent lookup and later invalid syntax.</summary>
    /// <param name="parentExists">Whether the parent directory exists.</param>
    /// <param name="child">The invalid later path.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, "child:first")]
    [Arguments(true, "child:first")]
    [Arguments(false, "child/leaf")]
    [Arguments(true, "child/leaf")]
    public async Task RootedDriveParentOrderObservation(bool parentExists, string child)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveParentOrderObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var root = Path.GetPathRoot(Environment.SystemDirectory)!;
        var parent = parentExists ? Environment.GetFolderPath(Environment.SpecialFolder.Windows) : Path.Combine(root, $"rpf-missing-{Guid.NewGuid():N}");
        var observed = await ObserveBoundary($"{parent}\\{child}");
        if (parentExists)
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

    /// <summary>Checks a missing or existing second parent after an existing first parent.</summary>
    /// <param name="parentExists">Whether the second parent exists.</param>
    /// <param name="child">The invalid later path.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, "child:first")]
    [Arguments(true, "child:first")]
    [Arguments(false, "child/leaf")]
    [Arguments(true, "child/leaf")]
    public async Task RootedDriveNestedParentOrderObservation(bool parentExists, string child)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveNestedParentOrderObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-wpf-rooted-order-");
        var completed = false;
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var parent = Path.Combine(first, "second");
            if (parentExists)
            {
                _ = Directory.CreateDirectory(parent);
            }

            var observed = await ObserveBoundary($"{parent}\\{child}");
            completed = true;
            await AssertRootedParentOrder(observed, parentExists);
        }
        finally
        {
            if (completed)
            {
                root.Delete(recursive: true);
            }
        }
    }

    /// <summary>Checks the observed parent-dependent result.</summary>
    /// <param name="observed">The native call sequence and error.</param>
    /// <param name="rejected">Whether the existing parent exposes invalid syntax.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertRootedParentOrder((string Calls, Exception? Error) observed, bool rejected)
    {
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
