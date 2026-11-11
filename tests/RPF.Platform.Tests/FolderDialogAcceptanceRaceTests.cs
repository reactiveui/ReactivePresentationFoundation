// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks filesystem changes during detached folder acceptance.</summary>
[NotInParallel]
public sealed class FolderDialogAcceptanceRaceTests
{
    /// <summary>Bounds completion of detached filesystem work.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A resolved directory that disappears before publication cannot be accepted.</summary>
    /// <param name="multiple">Whether another existing folder precedes the disappearing target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisappearingResolvedDirectoryInvalidatesSelection(bool multiple)
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-race-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target"));
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, multiple ? [root.FullName, target.FullName] : [target.FullName]),
                true,
                (_, _, _) => target.Delete());
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsFalse();
            await Assert.That(names.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An existing resolved target is published with its complete selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingResolvedDirectoryRemainsValid()
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-existing-");
        try
        {
            using var probe = new FolderDialogAcceptanceProbe(_ => (true, [root.FullName]), true);
            var valid = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An unrelated link-resolution failure retains its original exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkResolutionFailurePropagates()
    {
        var expected = new IOException("link metadata failed");
        using var probe = new FolderDialogAcceptanceProbe(static _ => (true, ["selected"]), true, (_, _, _) => throw expected);
        Exception? observed = null;
        var completed = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _, out _);
                }
                catch (IOException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(completed).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }
}
