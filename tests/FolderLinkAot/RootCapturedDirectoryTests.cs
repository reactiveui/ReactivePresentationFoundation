// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks deferred root resolution against the startup directory.</summary>
public sealed class RootCapturedDirectoryTests
{
    /// <summary>The maximum time allowed for the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Relative roots use the supplied earlier directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredRootUsesCapturedDirectory()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-deferred-root-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(parent.FullName, "child")).FullName;
            using var probe = new GtkFolderRootProbe("child", useCapturedDirectory: true, capturedDirectory: parent.FullName);
            string? actual = null;
            var ready = SpinWait.SpinUntil(() => probe.TryTake(out actual), Timeout);
            await Assert.That(ready).IsTrue();
            await Assert.That(actual).IsEqualTo(child);
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }
}
