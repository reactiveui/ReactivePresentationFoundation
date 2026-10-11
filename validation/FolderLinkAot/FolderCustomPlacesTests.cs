// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Checks custom folder shortcut preparation with Native AOT.</summary>
public sealed class FolderCustomPlacesTests
{
    /// <summary>Delay between worker completion checks.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>The name of the first shortcut fixture.</summary>
    private const string FirstName = "first";

    /// <summary>Number of existing entries, including the repeated shortcut.</summary>
    private const int ExpectedPlaceCount = 3;

    /// <summary>Maximum time to await the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Resolves existing shortcuts and skips a missing one without dynamic code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesCustomPlacesWithoutDynamicCode()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-places-aot-");
        var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
        var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
        var first = Directory.CreateDirectory(Path.Combine(physical, FirstName)).FullName;
        _ = Directory.CreateDirectory(Path.Combine(root.FullName, FirstName));
        _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "alias"), deep);
        var firstInput = Path.Combine(root.FullName, "alias", "..", FirstName);
        var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new(firstInput), new(Path.Combine(root.FullName, "missing", "..", FirstName)), new(second), new(firstInput)]);
        try
        {
            var start = Stopwatch.GetTimestamp();
            string[] paths = [];
            var complete = false;
            while (Stopwatch.GetElapsedTime(start) < Timeout)
            {
                if (probe.TryTake(out paths))
                {
                    complete = true;
                    break;
                }

                await Task.Delay(PollMilliseconds);
            }

            await Assert.That(complete).IsTrue();
            await Assert.That(paths.Length).IsEqualTo(ExpectedPlaceCount);
            await Assert.That(paths[0]).IsEqualTo(first);
            await Assert.That(paths[1]).IsEqualTo(second);
            await Assert.That(paths[2]).IsEqualTo(first);
        }
        finally
        {
            probe.Dispose();
            root.Delete(recursive: true);
        }
    }
}
