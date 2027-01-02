// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks detached preflight cancellation without dynamic code.</summary>
public sealed class FolderPreflightCancellationTests
{
    /// <summary>A cancelled known-folder lookup cannot start subsequent filesystem work.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KnownFolderCancellationSkipsFilesystemLookup()
    {
        var cancelled = false;
        var calls = 0;
        var place = new FolderDialogPlaceSnapshot(FileDialogCustomPlaces.Documents.KnownFolder, string.Empty, null);
        var result = FolderDialogPlaces.ResolveCancellable(
            place,
            "base",
            null,
            () => cancelled,
            folder =>
            {
                _ = folder;
                cancelled = true;
                return "known-folder";
            },
            (path, _, _, _) =>
            {
                calls++;
                return path;
            });
        await Assert.That(result).IsNull();
        await Assert.That(calls).IsEqualTo(0);
    }
}
