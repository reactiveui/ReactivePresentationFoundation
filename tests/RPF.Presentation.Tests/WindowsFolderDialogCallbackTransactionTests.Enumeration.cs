// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Checks folder selection rollback at each Shell enumeration failure.</content>
public sealed partial class WindowsFolderDialogCallbackTransactionTests
{
    /// <summary>The configured failure invocation count field.</summary>
    private const int FailureCallsIndex = 7;

    /// <summary>The count read failure stage.</summary>
    private const int CountFailureStage = 2;

    /// <summary>The item read failure stage.</summary>
    private const int ItemFailureStage = 3;

    /// <summary>The parsing name read failure stage.</summary>
    private const int NameFailureStage = 4;

    /// <summary>A failing enumeration restores the selection captured after GetWindow.</summary>
    /// <param name="stage">Two for count, three for item, four for parsing name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task EnumerationFailureRestoresWindowSelection(int stage)
    {
        var result = InvokeFileOk(false, false, true, failureStage: stage);
        await Assert.That(result.FailureCalls).IsEqualTo(1);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(WindowName);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
    }

    /// <summary>Mutates the selection immediately before the configured failure.</summary>
    /// <param name="self">The synthetic Shell interface.</param>
    /// <param name="stage">The enumeration method's stage.</param>
    /// <returns>Whether this method should fail.</returns>
    private static unsafe bool FailEnumerationStage(nint self, int stage)
    {
        if (((nint*)self)[FailureIndex] != stage)
        {
            return false;
        }

        ((nint*)self)[FailureCallsIndex]++;
        ((Microsoft.Win32.OpenFolderDialog)System.Runtime.InteropServices.GCHandle.FromIntPtr(((nint*)self)[HandleIndex]).Target!).FolderName = "C:\\enumeration";
        return true;
    }
}
