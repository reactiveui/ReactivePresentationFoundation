// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises accepted-history completion through the managed folder service bridge.</summary>
[NotInParallel]
public sealed class FolderDialogServiceCompletionTests
{
    /// <summary>The native selection submitted by the outer presentation.</summary>
    private const string OuterNativeName = "outer-native";

    /// <summary>The public result set by the outer acceptance handler.</summary>
    private const string OuterPublicName = "outer-handler";

    /// <summary>The complete selection submitted by the nested presentation.</summary>
    private static readonly string[] NestedNames = ["nested-first", "nested-second"];

    /// <summary>Only successful completion restores the outer result after a nested presentation.</summary>
    /// <param name="commitResult">The outer history result, or null to throw.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    [Arguments(null)]
    public async Task SameInstanceReentryKeepsTheCorrectSelection(bool? commitResult)
    {
        var dialog = new OpenFolderDialog { Multiselect = true };
        var show = BindPlatformShow(dialog);
        var failure = new IOException("History wait failed.");
        var previousService = PresentationRuntime.FolderDialogService;
        var isNested = false;
        var nestedAccepted = false;
        string? historyPath = null;
        string? resultBeforeReentry = null;
        string[]? nestedResult = null;
        dialog.FolderOk += ReplaceOuterSelection;

        PresentationRuntime.FolderDialogService = new DelegateService((shown, accept) =>
        {
            if (isNested)
            {
                return accept(NestedNames) && PresentationRuntime.CompleteFolderDialogSelection(shown, static () => true);
            }

            string[] names = [OuterNativeName];
            return accept(names) && PresentationRuntime.CompleteFolderDialogSelection(shown, () =>
            {
                historyPath = names[0];
                resultBeforeReentry = shown.FolderName;
                isNested = true;
                nestedAccepted = show();
                nestedResult = shown.FolderNames;
                return commitResult ?? throw failure;
            });
        });

        try
        {
            if (commitResult is bool succeeded)
            {
                await Assert.That(show()).IsEqualTo(succeeded);
            }
            else
            {
                var thrown = await Assert.That(() => show()).Throws<IOException>();
                await Assert.That(thrown).IsSameReferenceAs(failure);
            }

            await Assert.That(nestedAccepted).IsTrue();
            await Assert.That(nestedResult!.SequenceEqual(NestedNames)).IsTrue();
            await Assert.That(historyPath).IsEqualTo(OuterNativeName);
            await Assert.That(resultBeforeReentry).IsEqualTo(OuterPublicName);
            string[] expected = commitResult == true ? [OuterPublicName] : NestedNames;
            await Assert.That(dialog.FolderNames.SequenceEqual(expected)).IsTrue();
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previousService;
        }
    }

    /// <summary>Restores the complete outer selection in order after a nested presentation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuccessfulCompletionRestoresOuterFolderOrder()
    {
        var dialog = new OpenFolderDialog { Multiselect = true };
        var show = BindPlatformShow(dialog);
        var previousService = PresentationRuntime.FolderDialogService;
        var isNested = false;
        string[] outerNames = ["outer-first", "outer-second"];
        string[] nestedResult = [];
        PresentationRuntime.FolderDialogService = new DelegateService((shown, accept) =>
        {
            return isNested
                ? accept(NestedNames) && PresentationRuntime.CompleteFolderDialogSelection(shown, static () => true)
                : accept(outerNames) && PresentationRuntime.CompleteFolderDialogSelection(shown, () =>
            {
                isNested = true;
                var accepted = show();
                nestedResult = shown.FolderNames;
                return accepted;
            });
        });

        try
        {
            await Assert.That(show()).IsTrue();
            await Assert.That(nestedResult.SequenceEqual(NestedNames)).IsTrue();
            await Assert.That(dialog.FolderNames.SequenceEqual(outerNames)).IsTrue();
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previousService;
        }
    }

    /// <summary>Owner closure during outer completion retains the nested result.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnerCloseDuringCompletionPreservesNestedSelection()
    {
        var owner = new Window();
        var dialog = new OpenFolderDialog { Multiselect = true };
        var show = BindPlatformShow(dialog);
        var previousService = PresentationRuntime.FolderDialogService;
        var isNested = false;
        var nestedAccepted = false;
        var cancellationObserved = false;
        PresentationRuntime.FolderDialogService = new CancellableDelegateService((shown, accept, ownerClosed) =>
        {
            return isNested
                ? accept(NestedNames) && PresentationRuntime.CompleteFolderDialogSelection(shown, static () => true)
                : accept([OuterNativeName]) && PresentationRuntime.CompleteFolderDialogSelection(shown, () =>
            {
                isNested = true;
                nestedAccepted = show();
                owner.Close();
                cancellationObserved = ownerClosed.IsCancellationRequested;
                return !cancellationObserved;
            });
        });

        try
        {
            typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dialog, owner);
            await Assert.That(show()).IsFalse();
            await Assert.That(nestedAccepted).IsTrue();
            await Assert.That(cancellationObserved).IsTrue();
            await Assert.That(dialog.FolderNames.SequenceEqual(NestedNames)).IsTrue();
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previousService;
        }
    }

    /// <summary>Reports which argument was missing before starting history completion.</summary>
    /// <param name="missingDialog">Whether the dialog is the missing argument.</param>
    /// <param name="parameterName">The expected name of the missing argument.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(true, "dialog")]
    [Arguments(false, "commit")]
    public async Task CompletionRejectsNullArguments(bool missingDialog, string parameterName)
    {
        var invoked = false;
        var error = await Assert.That(() => PresentationRuntime.CompleteFolderDialogSelection(
            missingDialog ? null! : new OpenFolderDialog(),
            missingDialog ? () => invoked = true : null!)).Throws<ArgumentNullException>();

        await Assert.That(error?.ParamName).IsEqualTo(parameterName);
        await Assert.That(invoked).IsFalse();
    }

    /// <summary>A custom service can still change the public selection after acceptance.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomServiceKeepsSelectionChangedAfterAcceptance()
    {
        const string ServiceSelection = "service-selection";
        var dialog = new OpenFolderDialog();
        var show = BindPlatformShow(dialog);
        var previousService = PresentationRuntime.FolderDialogService;
        PresentationRuntime.FolderDialogService = new DelegateService(static (shown, accept) =>
        {
            var accepted = accept([OuterNativeName]);
            shown.FolderName = ServiceSelection;
            return accepted;
        });

        try
        {
            await Assert.That(show()).IsTrue();
            await Assert.That(dialog.FolderName).IsEqualTo(ServiceSelection);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previousService;
        }
    }

    /// <summary>Replaces the outer selection while leaving the nested selection intact.</summary>
    /// <param name="sender">The dialog accepting a selection.</param>
    /// <param name="args">The acceptance event arguments.</param>
    private static void ReplaceOuterSelection(object? sender, CancelEventArgs args)
    {
        _ = args;
        if (sender is not OpenFolderDialog { FolderName: OuterNativeName } dialog)
        {
            return;
        }

        dialog.FolderName = OuterPublicName;
    }

    /// <summary>Binds the managed platform bridge without opening native UI.</summary>
    /// <param name="dialog">The dialog to present.</param>
    /// <returns>The platform presentation delegate.</returns>
    private static Func<bool> BindPlatformShow(OpenFolderDialog dialog) =>
        typeof(OpenFolderDialog).GetMethod("ShowPlatformDialog", BindingFlags.Instance | BindingFlags.NonPublic)!
            .CreateDelegate<Func<bool>>(dialog);

    /// <summary>Delegates service presentation to a test callback.</summary>
    /// <param name="show">The presentation callback.</param>
    private sealed class DelegateService(Func<OpenFolderDialog, Func<string[], bool>, bool> show) : IFolderDialogService
    {
        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => show(dialog, acceptSelection);
    }

    /// <summary>Delegates presentation to a callback that observes owner closure.</summary>
    /// <param name="show">The presentation callback.</param>
    private sealed class CancellableDelegateService(Func<OpenFolderDialog, Func<string[], bool>, CancellationToken, bool> show) : ICancellableFolderDialogService
    {
        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) =>
            throw new InvalidOperationException("Expected cancellable overload.");

        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed) =>
            show(dialog, acceptSelection, ownerClosed);
    }
}
