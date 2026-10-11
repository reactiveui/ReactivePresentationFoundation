// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <content>Characterizes successful Shell arrays containing no items.</content>
public sealed partial class WindowsFolderDialogCallbackTransactionTests
{
    /// <summary>The synthetic empty-result flag.</summary>
    private const int EmptyResultsIndex = FailureCallsIndex + 1;

    /// <summary>An empty Shell array still raises FolderOk and uses the ordinary transaction boundary.</summary>
    /// <param name="cancel">Whether acceptance is vetoed.</param>
    /// <param name="throwOnEvent">Whether the handler throws.</param>
    /// <param name="mutate">Whether the handler replaces the empty selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, true)]
    [Arguments(false, true, true)]
    public async Task EmptyFolderResultsUseAcceptanceTransaction(bool cancel, bool throwOnEvent, bool mutate)
    {
        const string HandlerName = "C:\\handler";
        OpenFolderDialog model = null!;
        string? observedName = null;
        var observedCount = -1;
        var result = InvokeFileOk(false, cancel, true, throwOnEvent, emptyConfiguration: dialog =>
        {
            model = dialog;
            model.FolderOk += (_, _) =>
            {
                observedName = model.FolderName;
                observedCount = model.FolderNames.Length;
                if (!mutate)
                {
                    return;
                }

                model.FolderName = HandlerName;
            };
        });
        var rollback = cancel || throwOnEvent;
        await Assert.That(observedName).IsEqualTo(string.Empty);
        await Assert.That(observedCount).IsEqualTo(0);
        await Assert.That(result.HResult).IsEqualTo(cancel && !throwOnEvent ? 1 : 0);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
        var acceptedName = mutate ? HandlerName : string.Empty;
        await Assert.That(model.FolderName).IsEqualTo(rollback ? WindowName : acceptedName);
        await Assert.That(model.FolderNames.Length).IsEqualTo(rollback || mutate ? 1 : 0);
    }

    /// <summary>A failed PreserveSig window query does not prevent result retrieval.</summary>
    /// <param name="cancel">Whether acceptance is vetoed.</param>
    /// <param name="throwOnEvent">Whether the handler throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task FailedWindowQueryContinuesAcceptance(bool cancel, bool throwOnEvent)
    {
        var result = InvokeFileOk(false, cancel, true, throwOnEvent, failureStage: -1);
        await Assert.That(result.HResult).IsEqualTo(cancel && !throwOnEvent ? 1 : 0);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.FolderName).IsEqualTo(cancel || throwOnEvent ? WindowName : SelectedName);
    }
}
