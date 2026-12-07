// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks that the folder-entry resolver does not accept a regular file as a folder.</summary>
public sealed class FolderDialogExistingFileStateTests
{
    /// <summary>An existing file is rejected while an existing directory remains a valid folder.</summary>
    /// <param name="initial">Whether the name is an initial hint instead of an edit.</param>
    /// <param name="quoted">Whether the submitted name is quoted.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ExistingFileIsNotReturnedAsFolder(bool initial, bool quoted)
    {
        var file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await stream.FlushAsync();
        }

        try
        {
            var directory = Path.GetDirectoryName(file)!;
            var name = quoted ? $"\"{file}\"" : file;
            var state = new FolderDialogNameState(initial ? name : string.Empty, directory);
            state.FolderChanged(directory);
            if (!initial)
            {
                state.EntryChanged(name);
            }

            await Assert.That(state.TryResolve(directory, [], out var names)).IsFalse();
            await Assert.That(names).IsEmpty();

            var control = new FolderDialogNameState(directory, directory);
            control.FolderChanged(directory);
            await Assert.That(control.TryResolve(directory, [], out names)).IsTrue();
            await Assert.That(names).IsEquivalentTo(new[] { directory });
        }
        finally
        {
            File.Delete(file);
        }
    }
}
