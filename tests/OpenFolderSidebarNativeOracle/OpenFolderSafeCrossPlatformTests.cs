// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Checks lexical safe names using the current host's filesystem conventions.</summary>
public sealed class OpenFolderSafeCrossPlatformTests
{
    /// <summary>Projects assigned names without changing their original spelling.</summary>
    /// <param name="path">The assigned folder name.</param>
    /// <param name="windows">The Windows safe name.</param>
    /// <param name="unix">The Unix safe name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(@"C:\root\leaf", "leaf", @"C:\root\leaf")]
    [Arguments(@"root\leaf", "leaf", @"root\leaf")]
    [Arguments("C:leaf", "leaf", "C:leaf")]
    [Arguments("C:", "", "C:")]
    [Arguments("1:leaf", "1:leaf", "1:leaf")]
    [Arguments(@"\\server\share", "", @"\\server\share")]
    [Arguments(@"root/part\leaf", "leaf", @"part\leaf")]
    [Arguments(@"/tmp/literal\backslash", "backslash", @"literal\backslash")]
    [Arguments(@"/tmp/trailing\", "", @"trailing\")]
    public async Task SafeNamesRespectHostPathRules(string path, string windows, string unix)
    {
        var expected = OperatingSystem.IsWindows() ? windows : unix;
        var dialog = new OpenFolderDialog { FolderName = path };
        await Assert.That(dialog.FolderName).IsEqualTo(path);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(expected);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(1);
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo(expected);
    }
}
