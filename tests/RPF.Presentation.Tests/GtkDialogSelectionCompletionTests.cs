// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises result finalization when GTK history persistence pumps a nested selection.</summary>
public sealed class GtkDialogSelectionCompletionTests
{
    /// <summary>The tentative acceptance method.</summary>
    private const string TryAcceptMethodName = "TryAccept";

    /// <summary>The post-persistence completion method.</summary>
    private const string CompleteMethodName = "CompleteAcceptedSelection";

    /// <summary>The first nested folder name.</summary>
    private const string NestedFolderName = "nested";

    /// <summary>The first nested file name.</summary>
    private const string NestedFileName = "nested.txt";

    /// <summary>The count of nested selections.</summary>
    private const int MultipleSelectionCount = 2;

    /// <summary>The outer filter index.</summary>
    private const int SecondFilterIndex = 2;

    /// <summary>The nested filter index.</summary>
    private const int ThirdFilterIndex = 3;

    /// <summary>Checks that only successful outer completion restores the accepted folder result.</summary>
    /// <param name="commitSucceeds">Whether the outer history operation completes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FolderCompletionRetainsTheCorrectSelectionAfterReentry(bool commitSucceeds)
    {
        var dialog = new OpenFolderDialog();
        var accept = Bind<OpenFolderDialog, Func<string[], bool>>(dialog, TryAcceptMethodName);
        var complete = Bind<OpenFolderDialog, Func<Func<bool>, bool>>(dialog, CompleteMethodName);
        CancelEventHandler selectDifferentFolder = (_, _) => dialog.FolderName = "selected-by-handler";
        dialog.FolderOk += selectDifferentFolder;
        await Assert.That(accept(["outer"])).IsTrue();
        dialog.FolderOk -= selectDifferentFolder;

        var nestedAccepted = false;
        var result = complete(() =>
        {
            nestedAccepted = accept([NestedFolderName, "another-nested-folder"]) && complete(static () => true);
            return commitSucceeds;
        });

        await Assert.That(nestedAccepted).IsTrue();
        await Assert.That(result).IsEqualTo(commitSucceeds);
        await Assert.That(dialog.FolderName).IsEqualTo(commitSucceeds ? "selected-by-handler" : NestedFolderName);
        await Assert.That(dialog.FolderNames.Length).IsEqualTo(commitSucceeds ? 1 : MultipleSelectionCount);
    }

    /// <summary>Checks that only successful outer completion restores accepted file names and filter.</summary>
    /// <param name="commitSucceeds">Whether the outer history operation completes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FileCompletionRetainsTheCorrectSelectionAndFilterAfterReentry(bool commitSucceeds)
    {
        var dialog = new OpenFileDialog { ValidateNames = false };
        var complete = Bind<FileDialog, Func<Func<bool>, bool>>(dialog, CompleteMethodName);
        CancelEventHandler adjustSelection = (_, _) =>
        {
            dialog.FileName = "selected-by-handler.txt";
            dialog.FilterIndex = SecondFilterIndex;
        };
        dialog.FileOk += adjustSelection;
        await Assert.That(AcceptFiles(dialog, ["outer.txt"], 1)).IsTrue();
        dialog.FileOk -= adjustSelection;

        var nestedAccepted = false;
        var result = complete(() =>
        {
            nestedAccepted = AcceptFiles(dialog, [NestedFileName, "another-nested-file.txt"], ThirdFilterIndex) && complete(static () => true);
            return commitSucceeds;
        });

        await Assert.That(nestedAccepted).IsTrue();
        await Assert.That(result).IsEqualTo(commitSucceeds);
        await Assert.That(dialog.FileName).IsEqualTo(commitSucceeds ? "selected-by-handler.txt" : NestedFileName);
        await Assert.That(dialog.FileNames.Length).IsEqualTo(commitSucceeds ? 1 : MultipleSelectionCount);
        await Assert.That(dialog.FilterIndex).IsEqualTo(commitSucceeds ? SecondFilterIndex : ThirdFilterIndex);
    }

    /// <summary>Checks that a folder commit exception propagates and leaves the nested result intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderCompletionPreservesNestedSelectionWhenCommitThrows()
    {
        var dialog = new OpenFolderDialog();
        var accept = Bind<OpenFolderDialog, Func<string[], bool>>(dialog, TryAcceptMethodName);
        var complete = Bind<OpenFolderDialog, Func<Func<bool>, bool>>(dialog, CompleteMethodName);
        await Assert.That(accept(["outer"])).IsTrue();
        var nestedAccepted = false;
        var error = new IOException("History commit failed.");

        var thrown = await Assert.That(() => complete(() =>
        {
            nestedAccepted = accept([NestedFolderName]) && complete(static () => true);
            throw error;
        })).Throws<IOException>();

        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(nestedAccepted).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo(NestedFolderName);
    }

    /// <summary>Checks that a file commit exception propagates and leaves the nested result intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileCompletionPreservesNestedSelectionAndFilterWhenCommitThrows()
    {
        var dialog = new OpenFileDialog { ValidateNames = false };
        var complete = Bind<FileDialog, Func<Func<bool>, bool>>(dialog, CompleteMethodName);
        await Assert.That(AcceptFiles(dialog, ["outer.txt"], 1)).IsTrue();
        var nestedAccepted = false;
        var error = new IOException("History commit failed.");

        var thrown = await Assert.That(() => complete(() =>
        {
            nestedAccepted = AcceptFiles(dialog, [NestedFileName], SecondFilterIndex) && complete(static () => true);
            throw error;
        })).Throws<IOException>();

        await Assert.That(thrown).IsSameReferenceAs(error);
        await Assert.That(nestedAccepted).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo(NestedFileName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(SecondFilterIndex);
    }

    /// <summary>Submits a tentative file selection without opening a native dialog.</summary>
    /// <param name="dialog">The dialog under test.</param>
    /// <param name="names">The file names to accept.</param>
    /// <param name="filterIndex">The selected filter.</param>
    /// <returns>Whether the selection was accepted.</returns>
    private static bool AcceptFiles(FileDialog dialog, string[] names, int filterIndex) =>
        Bind<FileDialog, Func<string[], int, Func<string, bool>, Action<string>, bool>>(dialog, TryAcceptMethodName)(
            names,
            filterIndex,
            static _ => true,
            static _ => { });

    /// <summary>Binds an internal dialog method and preserves its original exception behavior.</summary>
    /// <typeparam name="TDialog">The dialog type declaring the method.</typeparam>
    /// <typeparam name="TMethod">The method's delegate type.</typeparam>
    /// <param name="dialog">The dialog instance.</param>
    /// <param name="methodName">The internal method name.</param>
    /// <returns>A delegate bound to the dialog.</returns>
    private static TMethod Bind<TDialog, TMethod>(TDialog dialog, string methodName)
        where TDialog : CommonItemDialog
        where TMethod : Delegate =>
        typeof(TDialog).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<TMethod>(dialog);
}
