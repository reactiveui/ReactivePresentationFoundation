// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Exercises the production watch preparation lane under Native AOT.</summary>
public sealed class FolderWatchTests
{
    /// <summary>Delay between completion checks.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>Bounds the watch preparation probe.</summary>
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Installs a watch and samples identities without dynamic code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatchPreparationRunsWithNativeAot()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-watch-aot-");
        using var scheduler = new GtkFolderWatchScheduler();
        using var monitor = new GtkFolderRootMonitor(static _ => { });
        try
        {
            scheduler.Request(root.FullName, monitor);
            var start = Stopwatch.GetTimestamp();
            GtkFolderWatchScheduler.Result? result = null;
            while (!scheduler.TryTake(out result) && Stopwatch.GetElapsedTime(start) < WaitTimeout)
            {
                await Task.Delay(PollMilliseconds);
            }

            await Assert.That(result).IsNotNull();
            await Assert.That(result!.Watched).IsTrue();
            await Assert.That(result.Error).IsNull();
            await Assert.That(result.BeforeStatus).IsEqualTo(GtkFolderIdentity.Status.Available);
            await Assert.That(result.AfterStatus).IsEqualTo(GtkFolderIdentity.Status.Available);
            await Assert.That(result.BeforeIdentity).IsEqualTo(result.AfterIdentity);
        }
        finally
        {
            scheduler.Dispose();
            monitor.Dispose();
            root.Delete(recursive: true);
        }
    }
}
