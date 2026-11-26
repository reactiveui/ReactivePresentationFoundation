// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <content>Characterizes successful open-file Shell arrays containing no items.</content>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>Empty open-file results still notify FileOk and retain the ordinary rollback boundary.</summary>
    /// <param name="validate">Whether managed name validation is enabled.</param>
    /// <param name="eventMode">Zero accepts, one vetoes and two throws.</param>
    /// <returns>The genuine WPF callback assertions.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(true, 0)]
    [Arguments(false, 1)]
    [Arguments(true, 1)]
    [Arguments(false, 2)]
    [Arguments(true, 2)]
    public async Task EmptyOpenFileResultsUseAcceptanceTransaction(bool validate, int eventMode)
    {
        var model = new OpenFileDialog { FileName = InitialName, FilterIndex = InitialFilter, ValidateNames = validate };
        var observedCount = -1;
        model.FileOk += (_, _) => observedCount = model.FileNames.Length;
        var result = InvokeConfiguredFileOk(model, 0, eventMode == VetoEvent, true, eventMode == ThrowingEvent, names: []);
        var rollback = eventMode != 0;
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"EMPTY-OPEN-FILE validate={validate} event={eventMode} hr={result.HResult} callbacks={result.Notifications} " +
            $"observedCount={observedCount} finalCount={model.FileNames.Length} name={model.FileName} filterIndex={model.FilterIndex}");
        await Assert.That(result.HResult).IsEqualTo(eventMode == VetoEvent ? 1 : 0);
        await Assert.That(result.Notifications).IsEqualTo(1);
        await Assert.That(result.ObservedName).IsEqualTo(string.Empty);
        await Assert.That(observedCount).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.FilterReads).IsEqualTo(1);
        await Assert.That(result.FailureCalls).IsEqualTo(0);
        await Assert.That(model.FileName).IsEqualTo(rollback ? WindowName : string.Empty);
        await Assert.That(model.FileNames.Length).IsEqualTo(rollback ? 1 : 0);
        await Assert.That(model.FilterIndex).IsEqualTo(rollback ? ReentrantFilter : 1);
        await Assert.That(model.CheckFileExists).IsTrue();
    }
}
