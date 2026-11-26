// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <content>Observes rollback after reentrant Shell enumeration failures.</content>
public sealed partial class OpenFolderCallbackTransactionOracleTests
{
    /// <summary>The shared configured failure invocation counter pointer.</summary>
    private const int FailureCallsPointerIndex = 10;

    /// <summary>The shared filter-read counter pointer.</summary>
    private const int FilterReadsPointerIndex = 11;

    /// <summary>The count read failure stage.</summary>
    private const int CountFailureStage = 2;

    /// <summary>The item read failure stage.</summary>
    private const int ItemFailureStage = 3;

    /// <summary>The parsing name read failure stage.</summary>
    private const int NameFailureStage = 4;

    /// <summary>The filter read failure stage.</summary>
    private const int FilterFailureStage = 5;

    /// <summary>The selection installed by the failing enumeration call.</summary>
    private const string EnumerationName = "C:\\enumeration";

    /// <summary>The filter installed by the failing enumeration call.</summary>
    private const int EnumerationFilter = 9;

    /// <summary>Enumeration failures preserve the WPF callback transaction boundary.</summary>
    /// <param name="kind">Zero for folder, one for open file, two for save file.</param>
    /// <param name="stage">Two for count, three for item, four for name, five for filter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, 2)]
    [Arguments(0, 3)]
    [Arguments(0, 4)]
    [Arguments(1, 2)]
    [Arguments(1, 3)]
    [Arguments(1, 4)]
    [Arguments(1, 5)]
    [Arguments(2, 4)]
    [Arguments(2, 5)]
    public async Task EnumerationFailurePreservesTransactionBoundary(int kind, int stage)
    {
        var model = CreateModel(kind == 1, false, kind == SaveModelKind);
        var result = InvokeConfiguredFileOk(model, stage, false, true);
        await Assert.That(result.FailureCalls).IsEqualTo(1);
        await Assert.That(result.FilterReads).IsEqualTo(stage == FilterFailureStage ? 1 : 0);
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.Results).IsEqualTo(1);
        await Assert.That(result.Windows).IsEqualTo(1);
        await Assert.That(result.FolderName).IsEqualTo(kind == 0 || stage == FilterFailureStage ? WindowName : EnumerationName);
        if (model is not FileDialog file)
        {
            return;
        }

        await Assert.That(file.FilterIndex).IsEqualTo(stage == FilterFailureStage ? ReentrantFilter : EnumerationFilter);
    }

    /// <summary>Mutates the managed selection at the failing Shell call.</summary>
    /// <param name="self">The synthetic Shell interface.</param>
    /// <param name="stage">The method's failure stage.</param>
    /// <returns>Whether this method should fail.</returns>
    private static unsafe bool FailEnumerationStage(nint self, int stage)
    {
        if (((nint*)self)[FailureIndex] != stage)
        {
            return false;
        }

        (*(int*)((nint*)self)[FailureCallsPointerIndex])++;
        var model = (CommonItemDialog)GCHandle.FromIntPtr(((nint*)self)[HandleIndex]).Target!;
        SetName(model, EnumerationName);
        SetEnumerationFilter(model);

        return true;
    }

    /// <summary>Changes the filter for file models.</summary>
    /// <param name="model">The managed dialog.</param>
    private static void SetEnumerationFilter(CommonItemDialog model)
    {
        if (model is not FileDialog file)
        {
            return;
        }

        file.FilterIndex = EnumerationFilter;
    }

    /// <summary>Returns the filter or fails after a reentrant mutation.</summary>
    /// <param name="self">The synthetic Shell dialog.</param>
    /// <param name="index">The selected filter.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetFilterIndex(nint self, uint* index)
    {
        (*(int*)((nint*)self)[FilterReadsPointerIndex])++;
        *index = 1;
        ApplyFilterChange(self, index);
        return FailEnumerationStage(self, FilterFailureStage) ? Failure : 0;
    }
}
