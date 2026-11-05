// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks recent-item command construction through the native launcher.</summary>
public sealed partial class GtkRecentLaunchTests
{
    /// <summary>The legacy program-name fallback.</summary>
    private const string Fallback = "fallback";

    /// <summary>Preserves the selected expansion stage and quotes literal arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentCommandEncodesLiteralsAndSelectsExpansionStage()
    {
        string[] prefix = ["app space", "quote\"'\\$`%u", string.Empty];
        const string EncodedPrefix = "\"app space\" \"quote\\\"'\\\\\\$\\`%%%%u\" \"\" ";

        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.Literal)).IsEqualTo($"{EncodedPrefix}\"%%%%u\"");
        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.BookmarkPlaceholder)).IsEqualTo($"{EncodedPrefix}%u");
        await Assert.That(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.DeferredPlaceholder)).IsEqualTo($"{EncodedPrefix}%%u");
        await Assert.That(GtkRecentLaunchCommand.ForBookmark(Fallback, null)).IsEqualTo($"{Fallback} %u");
        await Assert.That(GtkRecentLaunchCommand.ForBookmark(Fallback, prefix)).IsEqualTo($"{EncodedPrefix}%u");
    }

    /// <summary>Runs command-builder round trips while the GTK owner thread is active.</summary>
    /// <param name="harness">The isolated GTK launch harness.</param>
    /// <returns>The captured literal, deferred and canonical launch arguments.</returns>
    [SupportedOSPlatform("linux")]
    private static (string[] Literal, string[] Deferred, string[] Canonical) ProbeRecentCommand(RecentLaunchHarness harness)
    {
        const string Uri = "file:///tmp/rpf%20space%25u";
        const string SpecialArgument = "space ' \" \\ $ ` %u";
        string[] prefix = [harness.ScriptPath, SpecialArgument, string.Empty];
        var literal = harness.Launch(GtkRecentLaunchCommand.Create(prefix, Uri, GtkRecentLaunchSuffixMode.Literal), Uri);
        var deferred = harness.Launch(GtkRecentLaunchCommand.Create(prefix, "%u", GtkRecentLaunchSuffixMode.DeferredPlaceholder), Uri, passFile: true);
        var canonical = harness.Launch(GtkRecentLaunchCommand.ForBookmark(Fallback, prefix), "file:///tmp/rpf-launch-item");
        return (literal.Arguments, deferred.Arguments, canonical.Arguments);
    }
}
