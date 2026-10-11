// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Checks folder startup resolution with Native AOT.</summary>
public sealed class FolderInitialDirectoryTests
{
    /// <summary>Delay between worker completion checks.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>Maximum time to await the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Resolves the default when the initial directory is absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesFallbackWithoutDynamicCode()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-initial-aot-");
        using var probe = new GtkFolderInitialDirectoryProbe("missing", root.FullName, null, root.FullName);
        try
        {
            var start = Stopwatch.GetTimestamp();
            var result = string.Empty;
            var complete = false;
            while (Stopwatch.GetElapsedTime(start) < Timeout)
            {
                if (probe.TryTake(out result))
                {
                    complete = true;
                    break;
                }

                await Task.Delay(PollMilliseconds);
            }

            await Assert.That(complete).IsTrue();
            await Assert.That(result).IsEqualTo(root.FullName);
        }
        finally
        {
            probe.Dispose();
            root.Delete(recursive: true);
        }
    }
}
