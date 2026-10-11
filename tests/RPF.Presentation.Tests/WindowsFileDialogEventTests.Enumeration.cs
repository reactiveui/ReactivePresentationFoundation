// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <content>Checks file callbacks at the Shell enumeration failure boundaries.</content>
public sealed partial class WindowsFileDialogEventTests
{
    /// <summary>The count failure scenario.</summary>
    private const string CountFailureScenario = "enumeration-count";

    /// <summary>The item failure scenario.</summary>
    private const string ItemFailureScenario = "enumeration-item";

    /// <summary>The display-name failure scenario.</summary>
    private const string DisplayNameFailureScenario = "enumeration-name";

    /// <summary>The filter failure scenario with a selection mutation.</summary>
    private const string FilterFailureScenario = "enumeration-filter";

    /// <summary>The selection installed by the failing Shell call.</summary>
    private const string EnumerationName = "C:\\enumeration";

    /// <summary>The filter installed by the failing Shell call.</summary>
    private const int EnumerationIndex = 9;

    /// <summary>Name enumeration retains mutations; filter failure restores the pre-read selection and filter.</summary>
    /// <param name="save">Whether to exercise the single-item save path.</param>
    /// <param name="scenario">The Shell method to fail.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, CountFailureScenario)]
    [Arguments(false, ItemFailureScenario)]
    [Arguments(false, DisplayNameFailureScenario)]
    [Arguments(false, FilterFailureScenario)]
    [Arguments(true, DisplayNameFailureScenario)]
    [Arguments(true, FilterFailureScenario)]
    public async Task EnumerationFailurePreservesTransactionBoundary(bool save, string scenario)
    {
        var result = InvokeCallback(save, scenario);
        var filterFailure = scenario == FilterFailureScenario;
        await Assert.That(result.HResult).IsEqualTo(0);
        await Assert.That(result.Model.FileName).IsEqualTo(filterFailure ? WindowName : EnumerationName);
        await Assert.That(result.Model.FilterIndex).IsEqualTo(filterFailure ? ReentrantIndex : EnumerationIndex);
        await Assert.That(result.Notifications).IsEqualTo(0);
        await Assert.That(result.WindowReads).IsEqualTo(1);
        await Assert.That(result.ResultReads).IsEqualTo(1);
        await Assert.That(result.FilterReads).IsEqualTo(filterFailure ? 1 : 0);
    }

    /// <summary>Mutates the model immediately before the configured failure.</summary>
    /// <param name="instance">The synthetic Shell interface.</param>
    /// <param name="scenario">The current method's failure scenario.</param>
    /// <returns>Whether this method should fail.</returns>
    private static bool FailEnumerationStage(nint instance, string scenario)
    {
        var context = Context(instance);
        if (context.Scenario != scenario)
        {
            return false;
        }

        context.Model.FileName = EnumerationName;
        context.Model.FilterIndex = EnumerationIndex;
        return true;
    }
}
