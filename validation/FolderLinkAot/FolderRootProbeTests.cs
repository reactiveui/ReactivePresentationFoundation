// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Checks GTK root discovery with Native AOT.</summary>
public sealed class FolderRootProbeTests
{
    /// <summary>The delay between completion checks.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>The deadline for the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Discovers a real directory without dynamic code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DiscoversExistingRoot()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-root-probe-aot-");
        using var probe = new GtkFolderRootProbe(root.FullName);
        try
        {
            var start = Stopwatch.GetTimestamp();
            string? actual = null;
            var complete = false;
            while (Stopwatch.GetElapsedTime(start) < Timeout)
            {
                if (probe.TryTake(out actual))
                {
                    complete = true;
                    break;
                }

                await Task.Delay(PollMilliseconds);
            }

            await Assert.That(complete).IsTrue();
            await Assert.That(actual).IsEqualTo(root.FullName);
        }
        finally
        {
            probe.Dispose();
            root.Delete(recursive: true);
        }
    }

    /// <summary>Resolves symbolic-link parent traversal before returning a root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesLinkParentTraversal()
    {
        const string Decoy = "decoy";
        var root = Directory.CreateTempSubdirectory("rpf-root-probe-link-aot-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target"));
            var inner = Directory.CreateDirectory(Path.Combine(target.FullName, "inner"));
            var actual = Directory.CreateDirectory(Path.Combine(target.FullName, "leaf"));
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, Decoy));
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, inner.FullName);
            using var probe = new GtkFolderRootProbe(Path.Combine(link, "..", "leaf"));
            var start = Stopwatch.GetTimestamp();
            string? result = null;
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

            await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
            await Assert.That(complete).IsTrue();
            await Assert.That(result).IsEqualTo(actual.FullName);
            using var absent = new GtkFolderRootProbe(Path.Combine(link, "..", Decoy));
            using var missing = new GtkFolderRootProbe(Path.Combine(root.FullName, "missing", "..", Decoy));
            string? absentResult = "initial";
            string? missingResult = "initial";
            await Assert.That(SpinWait.SpinUntil(() => absent.TryTake(out absentResult), Timeout)).IsTrue();
            await Assert.That(SpinWait.SpinUntil(() => missing.TryTake(out missingResult), Timeout)).IsTrue();
            await Assert.That(absentResult).IsNull();
            await Assert.That(missingResult).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
