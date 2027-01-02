// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Observes WPF's lexical safe-name handling for Windows path spellings.</summary>
public sealed class OpenFolderSafePathOracleTests
{
    /// <summary>Checks both safe-name properties without showing a native dialog.</summary>
    /// <param name="path">The unmodified caller-assigned folder name.</param>
    /// <param name="expected">The expected Windows final component.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(@"C:\root\leaf", "leaf")]
    [Arguments(@"root\leaf", "leaf")]
    [Arguments("C:leaf", "leaf")]
    [Arguments("C:", "")]
    [Arguments("1:leaf", "1:leaf")]
    [Arguments(@"\\server\share", "")]
    [Arguments(@"root/part\leaf", "leaf")]
    [Arguments(@"/tmp/literal\backslash", "backslash")]
    public async Task SafeNamesUseWindowsPathSeparators(string path, string expected)
    {
        var dialog = new OpenFolderDialog { FolderName = path };
        await Assert.That(dialog.FolderName).IsEqualTo(path);
        await Assert.That(dialog.SafeFolderName).IsEqualTo(expected);
        await Assert.That(dialog.SafeFolderNames.Length).IsEqualTo(1);
        await Assert.That(dialog.SafeFolderNames[0]).IsEqualTo(expected);
    }
}
