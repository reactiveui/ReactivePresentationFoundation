// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the platform folder-dialog service bridge without native UI.</summary>
[NotInParallel]
public sealed class FolderDialogServiceTests
{
    /// <summary>The selection before the service runs.</summary>
    private const string Previous = "previous";

    /// <summary>The first tentative path.</summary>
    private const string First = "first";

    /// <summary>The second tentative path.</summary>
    private const string Second = "second";

    /// <summary>The expected complete tentative selection.</summary>
    private static readonly string[] Pair = [First, Second];

    /// <summary>The expected restored selection.</summary>
    private static readonly string[] Original = [Previous];

    /// <summary>The service receives the dialog and publishes the complete accepted selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ServiceReceivesDialogAndAcceptsCompleteSelection()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var dialog = new OpenFolderDialog { FolderName = Previous, Multiselect = true };
        OpenFolderDialog? observedDialog = null;
        Window? observedOwner = null;
        bool? accepted = null;
        string[]? observedDuringEvent = null;
        dialog.FolderOk += (_, _) => observedDuringEvent = dialog.FolderNames;
        PresentationRuntime.FolderDialogService = new DelegateService((shown, owner, accept) =>
        {
            observedDialog = shown;
            observedOwner = owner;
            accepted = accept([First, Second]);
            return accepted.Value;
        });

        try
        {
            await Assert.That(ShowPlatformDialog(dialog)).IsTrue();
            await Assert.That(observedDialog).IsSameReferenceAs(dialog);
            await Assert.That(observedOwner).IsNull();
            await Assert.That(accepted == true).IsTrue();
            await Assert.That(observedDuringEvent!).IsEquivalentTo(Pair);
            await Assert.That(dialog.FolderNames).IsEquivalentTo(Pair);
            await Assert.That(dialog.FolderNames[0]).IsEqualTo(First);
            await Assert.That(dialog.FolderNames[1]).IsEqualTo(Second);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>A rejected selection is visible during the event and restores the prior selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectedSelectionRestoresPreviousSelection()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var dialog = new OpenFolderDialog { FolderName = Previous, Multiselect = true };
        string[]? observedDuringEvent = null;
        bool? accepted = null;
        dialog.FolderOk += (_, args) =>
        {
            observedDuringEvent = dialog.FolderNames;
            args.Cancel = true;
        };
        PresentationRuntime.FolderDialogService = new DelegateService((_, _, accept) =>
        {
            accepted = accept([First, Second]);
            return false;
        });

        try
        {
            await Assert.That(ShowPlatformDialog(dialog)).IsFalse();
            await Assert.That(accepted == false).IsTrue();
            await Assert.That(observedDuringEvent!).IsEquivalentTo(Pair);
            await Assert.That(dialog.FolderNames).IsEquivalentTo(Original);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>A throwing acceptance handler propagates its exception and restores the prior selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingAcceptanceRestoresPreviousSelection()
    {
        var previous = PresentationRuntime.FolderDialogService;
        var dialog = new OpenFolderDialog { FolderName = Previous };
        dialog.FolderOk += static (_, _) => throw new IOException("handler failure");
        PresentationRuntime.FolderDialogService = new DelegateService(static (_, _, accept) => accept(["candidate"]));

        try
        {
            await Assert.That(() => ShowPlatformDialog(dialog)).Throws<IOException>();
            await Assert.That(dialog.FolderNames).IsEquivalentTo(Original);
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>A missing service fails explicitly instead of silently cancelling.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingServiceThrows()
    {
        var previous = PresentationRuntime.FolderDialogService;
        PresentationRuntime.FolderDialogService = null;
        try
        {
            await Assert.That(static () => ShowPlatformDialog(new())).Throws<InvalidOperationException>();
        }
        finally
        {
            PresentationRuntime.FolderDialogService = previous;
        }
    }

    /// <summary>Invokes the platform bridge without showing native UI.</summary>
    /// <param name="dialog">The dialog to show.</param>
    /// <returns>The service result.</returns>
    private static bool ShowPlatformDialog(OpenFolderDialog dialog)
    {
        try
        {
            return (bool)typeof(OpenFolderDialog).GetMethod(nameof(ShowPlatformDialog), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, null)!;
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            throw;
        }
    }

    /// <summary>Delegates service presentation to a test callback.</summary>
    /// <param name="show">The presentation callback.</param>
    private sealed class DelegateService(Func<OpenFolderDialog, Window?, Func<string[], bool>, bool> show) : IFolderDialogService
    {
        /// <inheritdoc />
        public bool Show(OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection) => show(dialog, owner, acceptSelection);
    }
}
