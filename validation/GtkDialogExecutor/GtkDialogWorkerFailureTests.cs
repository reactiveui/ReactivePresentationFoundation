// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks worker failure provenance across native callback rollback without loading GTK.</summary>
[NotInParallel]
public sealed class GtkDialogWorkerFailureTests
{
    /// <summary>The original managed selection.</summary>
    private const string PreviousName = "previous.txt";

    /// <summary>The uncommitted native result.</summary>
    private const string CandidateName = "candidate.txt";

    /// <summary>The native callback transaction method.</summary>
    private const string NativeAcceptMethod = "TryAcceptFromNative";

    /// <summary>The original filter retained after callback failure.</summary>
    private const int PreviousFilter = 3;

    /// <summary>The tentative filter exposed during preprocessing.</summary>
    private const int CandidateFilter = 1;

    /// <summary>Finds internal framework methods without expanding their public API.</summary>
    private const BindingFlags InternalInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Ordinary positive and negative worker results pass through without a deferred failure.</summary>
    /// <param name="answer">The native confirmation result.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SuccessfulExchangeDoesNotCreateFailure(bool answer)
    {
        var worker = new GtkDialogWorkerFailure();
        var result = worker.Invoke(() => answer);
        var failure = Capture(worker.ThrowIfFailed);
        await Assert.That(result).IsEqualTo(answer);
        await Assert.That(failure).IsNull();
    }

    /// <summary>Confirmation and message exchanges retain arbitrary failures and unrelated cancellation tokens.</summary>
    /// <param name="confirmation">Whether the failure occurs in save confirmation rather than an open validation message.</param>
    /// <param name="cancellation">Whether the worker reports cancellation rather than an ordinary error.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task WorkerFailureSurvivesCallbackRollback(bool confirmation, bool cancellation)
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        Exception expected = cancellation ? new OperationCanceledException(source.Token) : new IOException("worker exchange failed");
        var worker = new GtkDialogWorkerFailure();
        var dialog = CreateDialog(confirmation);
        var accept = Bind(dialog, NativeAcceptMethod);
        var candidate = Path.Combine(Path.GetTempPath(), $"rpf-worker-failure-{Guid.NewGuid():N}", CandidateName);
        bool Fail() => worker.Invoke<bool>(() => throw expected);
        var close = accept([candidate], CandidateFilter, _ => Fail(), message => _ = Fail());
        var restoredBeforeRethrow = dialog.FileName == PreviousName && dialog.FilterIndex == PreviousFilter;
        var observed = Capture(worker.ThrowIfFailed);
        await Assert.That(close).IsTrue();
        await Assert.That(restoredBeforeRethrow).IsTrue();
        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        if (!cancellation)
        {
            return;
        }

        await Assert.That(((OperationCanceledException)observed!).CancellationToken).IsEqualTo(source.Token);
    }

    /// <summary>An actual owner close retains the linked cancellation identity for the session's cancellation filter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OwnerClosePreservesCancellationForSessionClassification()
    {
        var owner = new Window();
        var sessionType = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkDialogSession", throwOnError: true)!;
        bool close;
        bool classified;
        bool unrelated;
        bool restored;
        bool sameFailure;
        try
        {
            using var session = (IDisposable)Activator.CreateInstance(sessionType, InternalInstance, null, [owner], null)!;
            var cancellation = sessionType.GetField("_ownerCancellation", InternalInstance)!.GetValue(session)!;
            var ownerToken = (CancellationToken)cancellation.GetType().GetProperty("Token", InternalInstance)!.GetValue(cancellation)!;
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ownerToken);
            var expected = new OperationCanceledException(linked.Token);
            var worker = new GtkDialogWorkerFailure();
            var dialog = CreateDialog(false);
            var candidate = Path.Combine(Path.GetTempPath(), $"rpf-owner-failure-{Guid.NewGuid():N}", CandidateName);
            close = Bind(dialog, NativeAcceptMethod)([candidate], CandidateFilter, static _ => true, message =>
            {
                _ = worker.Invoke<bool>(() =>
                {
                    owner.Close();
                    throw expected;
                });
            });
            restored = dialog.FileName == PreviousName && dialog.FilterIndex == PreviousFilter;
            sameFailure = ReferenceEquals(Capture(worker.ThrowIfFailed), expected);
            var isCancellation = sessionType.GetMethod("IsCancellation", InternalInstance)!
                .CreateDelegate<Func<OperationCanceledException, CancellationToken, bool>>(session);
            classified = isCancellation(expected, linked.Token);
            unrelated = isCancellation(new(), linked.Token);
        }
        finally
        {
            owner.Close();
        }

        await Assert.That(close && restored && sameFailure && classified).IsTrue();
        await Assert.That(unrelated).IsFalse();
    }

    /// <summary>Application-thrown cancellation is a callback failure, independently of its exception type.</summary>
    /// <param name="preprocessing">Whether application code throws from preprocessing or FileOk.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationCancellationKeepsNativeAndDirectSemanticsDistinct(bool preprocessing)
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        var expected = new OperationCanceledException(source.Token);
        var dialog = CreateDialog(false);
        dialog.ValidateNames = preprocessing;
        if (!preprocessing)
        {
            dialog.FileOk += (_, _) => throw expected;
        }

        var candidate = Path.Combine(Path.GetTempPath(), $"rpf-callback-failure-{Guid.NewGuid():N}", CandidateName);
        Action<string> message = _ => throw expected;
        var close = Bind(dialog, NativeAcceptMethod)([candidate], CandidateFilter, static _ => true, message);
        var direct = Capture(() => _ = Bind(dialog, "TryAccept")([candidate], CandidateFilter, static _ => true, message));
        await Assert.That(close).IsTrue();
        await Assert.That(ReferenceEquals(direct, expected)).IsTrue();
        await Assert.That(dialog.FileName).IsEqualTo(PreviousName);
        await Assert.That(dialog.FilterIndex).IsEqualTo(PreviousFilter);
    }

    /// <summary>Creates a file model that deterministically reaches a confirmation or validation message.</summary>
    /// <param name="confirmation">Whether to request a save creation confirmation.</param>
    /// <returns>The tentative-selection model.</returns>
    private static FileDialog CreateDialog(bool confirmation)
    {
        FileDialog dialog = confirmation
            ? new SaveFileDialog { CreatePrompt = true, CreateTestFile = false, OverwritePrompt = false }
            : new OpenFileDialog();
        dialog.FileName = PreviousName;
        dialog.FilterIndex = PreviousFilter;
        dialog.CheckPathExists = false;
        dialog.CheckFileExists = !confirmation;
        dialog.AddExtension = false;
        return dialog;
    }

    /// <summary>Binds an actual framework transaction without reflection wrapping its exception.</summary>
    /// <param name="dialog">The selected model.</param>
    /// <param name="name">The native or direct acceptance method.</param>
    /// <returns>The strongly typed transaction delegate.</returns>
    private static Func<string[], int, Func<string, bool>, Action<string>, bool> Bind(FileDialog dialog, string name) =>
        typeof(FileDialog).GetMethod(name, InternalInstance)!.CreateDelegate<Func<string[], int, Func<string, bool>, Action<string>, bool>>(dialog);

    /// <summary>Retains the exception instance for precise identity and cancellation assertions.</summary>
    /// <param name="callback">The operation expected to fail.</param>
    /// <returns>The exact failure, or null if it unexpectedly succeeded.</returns>
    private static Exception? Capture(Action callback)
    {
        try
        {
            callback();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
