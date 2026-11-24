// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises GTK recent-item activation with a private bookmark database.</summary>
public sealed partial class GtkRecentLaunchTests
{
    /// <summary>Preserves percent-containing fixed arguments even when the item URI has no escapes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainItemPreservesPercentArgumentsAcrossConsumers()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException(DisplayFailure);
        }

        const string Uri = "file:///tmp/rpf-plain-folder";
        const int ExpectedCount = 3;
        var sentinel = Path.Combine(Path.GetTempPath(), $"rpf-plain-injection-{Guid.NewGuid():N}");
        var argument = $"literal %u ' \" \\ $(touch {sentinel}) 日";
        using var harness = new RecentLaunchHarness();
        var command = GtkRecentLaunchCommand.ForBookmarkItem(Fallback, [harness.ScriptPath, argument, string.Empty], Uri);
        var direct = harness.Launch(command, Uri, direct: true);
        var gio = harness.Launch(command, Uri);
        var withFile = harness.Launch(command, Uri, passFile: true);
        var alternate = harness.Launch(command, Uri, passFile: true, suppliedUri: "file:///tmp/other%20folder");
        foreach (var result in new[] { direct.Arguments, gio.Arguments, withFile.Arguments, alternate.Arguments })
        {
            await Assert.That(result.Length).IsEqualTo(ExpectedCount);
            await Assert.That(result[0]).IsEqualTo(argument);
            await Assert.That(result[1]).IsEqualTo(string.Empty);
        }

        await Assert.That(direct.Arguments[2]).IsEqualTo(Uri);
        await Assert.That(gio.Arguments[2]).IsEqualTo(Uri);
        await Assert.That(withFile.Arguments[2]).IsEqualTo("/tmp/rpf-plain-folder");
        await Assert.That(alternate.Arguments[2]).IsEqualTo("/tmp/other folder");
        await Assert.That(File.Exists(sentinel)).IsFalse();

        using var fallbackHarness = new RecentLaunchHarness(specialPath: true);
        var fallback = GtkRecentLaunchCommand.ForBookmarkItem(fallbackHarness.ScriptPath, ["/invalid", "bad\nargument"], Uri);
        var fallbackResult = fallbackHarness.Launch(fallback, Uri, direct: true);
        await Assert.That(fallbackResult.Arguments.Length).IsEqualTo(1);
        await Assert.That(fallbackResult.Arguments[0]).IsEqualTo(Uri);
    }
}
