// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares folder event dispatch against the genuine WPF protected event raiser.</summary>
public sealed class OpenFolderEventContractTests
{
    /// <summary>Reset retains subscribers, which receive one shared argument in registration order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetRetainsSubscribersAndLaterHandlerCanClearCancellation()
    {
        var dialog = new OpenFolderDialog();
        var observed = new List<string>();
        object? senderObserved = null;
        CancelEventArgs? firstArgs = null;
        CancelEventArgs? secondArgs = null;
        dialog.FolderOk += (sender, args) =>
        {
            senderObserved = sender;
            firstArgs = args;
            observed.Add("first");
            args.Cancel = true;
        };
        dialog.FolderOk += (_, args) =>
        {
            secondArgs = args;
            observed.Add(args.Cancel ? "second cancelled" : "second uncancelled");
            args.Cancel = false;
        };
        dialog.Reset();
        var eventArgs = new CancelEventArgs();
        Raise(dialog, eventArgs);
        await Assert.That(string.Join(",", observed)).IsEqualTo("first,second cancelled");
        await Assert.That(senderObserved).IsSameReferenceAs(dialog);
        await Assert.That(firstArgs).IsSameReferenceAs(eventArgs);
        await Assert.That(secondArgs).IsSameReferenceAs(eventArgs);
        await Assert.That(eventArgs.Cancel).IsFalse();
    }

    /// <summary>Removing one duplicate subscription removes its last occurrence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingDuplicateSubscriptionPreservesRemainingRegistrationOrder()
    {
        var dialog = new OpenFolderDialog();
        var observed = new List<string>();
        CancelEventHandler duplicate = (_, _) => observed.Add("duplicate");
        dialog.FolderOk += duplicate;
        dialog.FolderOk += (_, _) => observed.Add("middle");
        dialog.FolderOk += duplicate;
        dialog.FolderOk -= duplicate;
        Raise(dialog, new());
        await Assert.That(string.Join(",", observed)).IsEqualTo("duplicate,middle");
    }

    /// <summary>Null event arguments are forwarded unchanged rather than validated by the raiser.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullArgumentsReachSubscriberUnchanged()
    {
        var dialog = new OpenFolderDialog();
        var called = false;
        CancelEventArgs? observed = new();
        dialog.FolderOk += (_, args) =>
        {
            called = true;
            observed = args;
        };
        Raise(dialog, null);
        await Assert.That(called).IsTrue();
        await Assert.That(observed).IsNull();
    }

    /// <summary>A throwing handler stops dispatch and preserves changes already made by that handler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingHandlerPreservesMutationAndStopsLaterSubscribers()
    {
        var dialog = new OpenFolderDialog { FolderName = "before exception" };
        var failure = new InvalidOperationException("Folder callback failed.");
        var args = new CancelEventArgs();
        var laterCalled = false;
        dialog.FolderOk += (_, eventArgs) =>
        {
            dialog.FolderName = "changed in handler";
            eventArgs.Cancel = true;
            throw failure;
        };
        dialog.FolderOk += (_, _) => laterCalled = true;
        Exception? observed = null;
        try
        {
            Raise(dialog, args);
        }
        catch (TargetInvocationException exception)
        {
            observed = exception.InnerException;
        }

        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(laterCalled).IsFalse();
        await Assert.That(dialog.FolderName).IsEqualTo("changed in handler");
        await Assert.That(args.Cancel).IsTrue();
    }

    /// <summary>Reset during dispatch clears options and names while preserving the shared event state and subscribers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetInsideHandlerPreservesDispatchAndCancellation()
    {
        const int expectedCalls = 2;
        var dialog = new OpenFolderDialog { FolderName = "before", Title = "before", Multiselect = true };
        var calls = new List<string>();
        var args = new CancelEventArgs();
        var sameArgs = false;
        dialog.FolderOk += (_, eventArgs) =>
        {
            calls.Add("reset");
            eventArgs.Cancel = true;
            dialog.Reset();
        };
        dialog.FolderOk += (_, eventArgs) =>
        {
            sameArgs = ReferenceEquals(eventArgs, args);
            calls.Add($"after:{dialog.FolderName}:{dialog.Title}:{dialog.Multiselect}:{eventArgs.Cancel}");
            dialog.FolderName = "after reset";
        };
        Raise(dialog, args);
        await Assert.That(string.Join("|", calls)).IsEqualTo("reset|after:::False:True");
        await Assert.That(sameArgs).IsTrue();
        await Assert.That(dialog.FolderName).IsEqualTo("after reset");
        await Assert.That(args.Cancel).IsTrue();
        calls.Clear();
        Raise(dialog, args);
        await Assert.That(calls.Count).IsEqualTo(expectedCalls);
    }

    /// <summary>Subscription changes inside a handler take effect only on subsequent dispatches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SubscriptionMutationUsesCurrentDispatchSnapshot()
    {
        var dialog = new OpenFolderDialog();
        var calls = new List<string>();
        CancelEventHandler removed = (_, _) => calls.Add("removed");
        CancelEventHandler added = (_, _) => calls.Add("added");
        dialog.FolderOk += (_, _) =>
        {
            calls.Add("mutate");
            dialog.FolderOk -= removed;
            dialog.FolderOk += added;
        };
        dialog.FolderOk += removed;
        Raise(dialog, new());
        await Assert.That(string.Join(",", calls)).IsEqualTo("mutate,removed");
        calls.Clear();
        Raise(dialog, new());
        await Assert.That(string.Join(",", calls)).IsEqualTo("mutate,added");
    }

    /// <summary>Invokes the protected event raiser without opening a native chooser.</summary>
    /// <param name="dialog">The dialog whose subscribers are invoked.</param>
    /// <param name="args">The caller-provided event argument.</param>
    private static void Raise(OpenFolderDialog dialog, CancelEventArgs? args) =>
        typeof(OpenFolderDialog).GetMethod("OnItemOk", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(dialog, [args]);
}
