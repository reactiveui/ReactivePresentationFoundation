// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using static RPF.Build.Tasks.Tests.ProjectRuntimeIdentityTestSupport;

namespace RPF.Build.Tasks.Tests;

/// <summary>Verifies that atomic dependency repair survives temporary Windows readers.</summary>
public sealed class ProjectRuntimeIdentitySharingTests
{
    /// <summary>Allows the repair to encounter the held destination before it is released.</summary>
    private const int ReaderHoldMilliseconds = 100;

    /// <summary>Bounds completion after releasing the file.</summary>
    private const int CompletionSeconds = 10;

    /// <summary>Temporary readers permit repair after release; persistent sharing failures remain errors without partial writes.</summary>
    /// <param name="releaseReader">Whether to release the reader before the bounded retry expires.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReaderSharingFailureOnlyPersistsWhileReaderIsHeld(bool releaseReader)
    {
        using ProjectRuntimeIdentityTestSupport files = new();
        var document = Document();
        files.Write(document);
        var expected = document.DeepClone().AsObject();
        SetExpected(Asset(expected), ReferencePath(RuntimeFile));
        var (repair, _) = CreateTask(files.DependencyFile, ReferencePath(RuntimeFile));
        Task<bool> pending;
        bool completedWhileHeld;
        var success = false;
        await using (var reader = new FileStream(files.DependencyFile, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            pending = Task.Run(repair.Execute);
            await Task.Delay(ReaderHoldMilliseconds);
            completedWhileHeld = pending.IsCompleted;
            if (!releaseReader)
            {
                success = await pending.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
            }
        }

        if (releaseReader)
        {
            success = await pending.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
        }

        if (OperatingSystem.IsWindows())
        {
            await Assert.That(completedWhileHeld).IsFalse();
        }

        await Assert.That(success).IsEqualTo(releaseReader || !OperatingSystem.IsWindows());
        await Assert.That(JsonNode.DeepEquals(success ? expected : document, JsonNode.Parse(await File.ReadAllTextAsync(files.DependencyFile)))).IsTrue();
        await Assert.That(Directory.GetFiles(files.DirectoryPath, "*.tmp")).IsEmpty();
    }
}
