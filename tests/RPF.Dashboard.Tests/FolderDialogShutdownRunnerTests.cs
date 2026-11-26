// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Dashboard.Tests;

/// <summary>Checks isolation arguments, finite waits and ownership without opening a native chooser.</summary>
public sealed class FolderDialogShutdownRunnerTests
{
    /// <summary>The normal unit-test wait budget.</summary>
    private const string Showcase = "showcase";

    /// <summary>The finite wait budget.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    /// <summary>The deliberately short process deadline used by the fake child.</summary>
    private static readonly TimeSpan ShortDeadline = TimeSpan.FromMilliseconds(40);

    /// <summary>Dotnet-hosted launches retain the managed entry assembly as one argument.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DotnetHostedCommandRetainsAssemblyAndLiteralReceipt()
    {
        const string Entry = "C:/showcase path/OperationsDashboard.App.dll";
        const string Receipt = "C:/receipt path/trace.txt";
        var start = FolderDialogShutdownProtocol.CreateStartInfo("C:/dotnet/dotnet.exe", Entry, false, Receipt);
        await Assert.That(start.FileName).IsEqualTo("C:/dotnet/dotnet.exe");
        await Assert.That(string.Join("|", start.ArgumentList)).IsEqualTo($"{Entry}|{FolderDialogShutdownProtocol.Switch}|ownerless|{Receipt}");
        await Assert.That(start.UseShellExecute).IsFalse();
        await Assert.That(start.CreateNoWindow).IsTrue();
    }

    /// <summary>Apphost launches do not accidentally pass their entry assembly twice.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApphostCommandUsesOnlyPrivateScenarioArguments()
    {
        var start = FolderDialogShutdownProtocol.CreateStartInfo("/showcase/OperationsDashboard.App", "unused.dll", true, "/trace/receipt.txt");
        await Assert.That(string.Join("|", start.ArgumentList)).IsEqualTo($"{FolderDialogShutdownProtocol.Switch}|owned|/trace/receipt.txt");
    }

    /// <summary>Both ownership modes round-trip without selecting a separate application.</summary>
    /// <param name="owned">The ownership mode.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IsolatedArgumentsRoundTrip(bool owned)
    {
        var start = FolderDialogShutdownProtocol.CreateStartInfo(Showcase, "unused", owned, "receipt.txt");
        var arguments = new List<string> { Showcase };
        arguments.AddRange(start.ArgumentList);
        await Assert.That(FolderDialogShutdownProtocol.TryRead(arguments, out var actual, out var receipt)).IsTrue();
        await Assert.That(actual).IsEqualTo(owned);
        await Assert.That(receipt).IsEqualTo("receipt.txt");
        await Assert.That(FolderDialogShutdownProtocol.TryRead([Showcase, "--ordinary-option"], out _, out _)).IsFalse();
    }

    /// <summary>Malformed isolated invocations fail before any chooser is opened.</summary>
    /// <param name="mode">The invalid ownership or missing path.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("other")]
    [Arguments("")]
    public async Task MalformedPrivateArgumentsAreRejected(string mode)
    {
        await Assert.That(() => FolderDialogShutdownProtocol.TryRead([FolderDialogShutdownProtocol.Switch, mode], out _, out _)).Throws<ArgumentException>();
    }

    /// <summary>Normal completion returns the real receipt and never invokes termination.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuccessfulOwnedChildIsJoinedAndDisposedWithoutTermination()
    {
        var child = new FakeChild(completed: true);
        var runner = CreateRunner(child, writeReceipt: true);
        var result = await runner.RunAsync(true, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Completed);
        await Assert.That(result.Transcript).IsEqualTo("observed dispatcher flags");
        await Assert.That(child.Terminations).IsEqualTo(0);
        await Assert.That(child.Disposed).IsTrue();
        await Assert.That(File.Exists(result.ReceiptPath)).IsTrue();
    }

    /// <summary>A child without an observation is not reported as a successful experiment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingReceiptIsReportedAsFailure()
    {
        var child = new FakeChild(completed: true);
        var result = await CreateRunner(child, writeReceipt: false).RunAsync(false, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Failed);
        await Assert.That(child.Terminations).IsEqualTo(0);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>The finite deadline terminates exactly the child returned by the factory.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeadlineTerminatesAndJoinsOnlyOwnedChild()
    {
        var child = new FakeChild(completed: false);
        var result = await CreateRunner(child, writeReceipt: true, lifetime: ShortDeadline).RunAsync(false, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.TimeLimit);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>Workspace cancellation stops its child independently of the timeout outcome.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkspaceCancellationStopsAndJoinsItsOwnChild()
    {
        using var stop = new CancellationTokenSource();
        var child = new FakeChild(completed: false);
        var runner = new FolderDialogShutdownRunner(
            start =>
        {
            WriteReceipt(start);
            stop.Cancel();
            return child;
        },
            Deadline);
        var result = await runner.RunAsync(false, stop.Token).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Stopped);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>Already canceled work cannot create an unrelated or abandoned process.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CanceledBeforeStartNeverCallsProcessFactory()
    {
        var started = false;
        var runner = new FolderDialogShutdownRunner(
            _ =>
        {
            started = true;
            return new FakeChild(completed: true);
        },
            Deadline);
        Exception? failure = null;
        try
        {
            _ = await runner.RunAsync(false, new(canceled: true));
        }
        catch (OperationCanceledException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsTypeOf<OperationCanceledException>();
        await Assert.That(started).IsFalse();
    }

    /// <summary>Creates an exclusively owned fake process and optional receipt.</summary>
    /// <param name="child">The fake process owned by this scenario.</param>
    /// <param name="writeReceipt">Whether the child writes an observation.</param>
    /// <param name="lifetime">The optional finite deadline.</param>
    /// <returns>The isolated process runner.</returns>
    private static FolderDialogShutdownRunner CreateRunner(FakeChild child, bool writeReceipt, TimeSpan? lifetime = null) =>
        new(
            start =>
        {
            if (writeReceipt)
            {
                WriteReceipt(start);
            }

            return child;
        },
            lifetime ?? Deadline);

    /// <summary>Writes only the newly assigned test receipt.</summary>
    /// <param name="start">The exact private child invocation.</param>
    private static void WriteReceipt(ProcessStartInfo start) => File.WriteAllText(start.ArgumentList[^1], "observed dispatcher flags");

    /// <summary>A finite process model that cannot enumerate or select any external process.</summary>
    private sealed class FakeChild : IFolderShutdownChild
    {
        /// <summary>The forced process exit status.</summary>
        private const int ForcedExitCode = 124;

        /// <summary>The owned process's exit signal.</summary>
        private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Initializes a new instance of the <see cref="FakeChild"/> class.</summary>
        /// <param name="completed">Whether the child has already exited.</param>
        internal FakeChild(bool completed)
        {
            if (!completed)
            {
                return;
            }

            _ = _exit.TrySetResult();
        }

        /// <inheritdoc />
        public int ExitCode => Terminations == 0 ? 0 : ForcedExitCode;

        /// <summary>Gets the number of owned-process termination requests.</summary>
        internal int Terminations { get; private set; }

        /// <summary>Gets whether the process owner released its handle.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Disposed = true;

        /// <inheritdoc />
        public Task WaitAsync(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

        /// <inheritdoc />
        public void Terminate()
        {
            Terminations++;
            _ = _exit.TrySetResult();
        }
    }
}
