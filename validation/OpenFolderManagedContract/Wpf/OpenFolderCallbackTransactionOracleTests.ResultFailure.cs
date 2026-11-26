// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.OpenFolderManagedContract;

/// <content>Checks file-dialog failures while retrieving Shell selections.</content>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>The initial file filter.</summary>
    private const int InitialFilter = 2;

    /// <summary>The filter assigned during Shell result retrieval.</summary>
    private const int ReentrantFilter = 3;

    /// <summary>File filter rollback captures mutations made by result retrieval before querying the Shell filter.</summary>
    /// <param name="save">Whether to use a save dialog.</param>
    /// <param name="fail">Whether result retrieval fails.</param>
    /// <param name="throwOnEvent">Whether FileOk throws instead of vetoing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    public async Task FileResultReadMutationSetsFilterRollbackBaseline(bool save, bool fail, bool throwOnEvent)
    {
        var model = (Microsoft.Win32.FileDialog)CreateModel(!save, false, save);
        model.FilterIndex = InitialFilter;
        var result = InvokeConfiguredFileOk(model, fail ? 1 : 0, true, true, throwOnEvent);
        await Assert.That(result.HResult).IsEqualTo(!fail && !throwOnEvent ? 1 : 0);
        await Assert.That(model.FilterIndex).IsEqualTo(ReentrantFilter);
    }

    /// <summary>Successful file result reads retain the pre-read rollback selection on veto and handler failure.</summary>
    /// <param name="save">Whether to use a save dialog.</param>
    /// <param name="throwOnEvent">Whether FileOk throws instead of vetoing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FileSuccessfulResultReadRestoresPreReadSelection(bool save, bool throwOnEvent)
    {
        var result = InvokeFileOk(false, true, true, throwOnEvent, modelKind: save ? SaveModelKind : 1);
        await CheckResult(result, false, true, true, throwOnEvent);
    }

    /// <summary>File callbacks retain result-reader mutations when retrieval throws.</summary>
    /// <param name="save">Whether to use the save-dialog single-result fallback.</param>
    /// <param name="mutateWindow">Whether the window query changes the selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FileResultFailureRetainsReadMutation(bool save, bool mutateWindow)
    {
        var result = InvokeFileOk(true, false, mutateWindow, modelKind: save ? SaveModelKind : 1);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.FolderName).IsEqualTo(ReentrantName);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
    }
}
