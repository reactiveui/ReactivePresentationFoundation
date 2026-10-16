// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks canonical priority validation independently of posting policy.</summary>
public sealed class DispatcherPriorityValidationTests
{
    /// <summary>The documented highest supported numeric priority.</summary>
    private const int HighestSupportedPriority = 10;

    /// <summary>The bounded physical-thread test timeout.</summary>
    private const int ForeignThreadTimeoutSeconds = 5;

    /// <summary>Accepts every supported level without affecting queued work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportedPrioritiesLeaveQueueAndOwnerUnchanged()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        var operation = dispatcher.BeginInvoke(() =>
        {
            Dispatcher.ValidatePriority(priority: DispatcherPriority.Send, parameterName: null);
            ++calls;
        });
        for (var priority = 0; priority <= HighestSupportedPriority; ++priority)
        {
            Dispatcher.ValidatePriority(priority: (DispatcherPriority)priority, parameterName: "requestedPriority");
            Dispatcher.ValidatePriority(priority: (DispatcherPriority)priority, parameterName: string.Empty);
        }

        var pending = operation.Status;
        var before = calls;
        dispatcher.Pump();
        var completed = operation.Status;
        var owner = dispatcher.CheckAccess();
        dispatcher.InvokeShutdown();
        await Assert.That(pending).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(before).IsEqualTo(0);
        await Assert.That(completed).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(owner).IsTrue();
    }

    /// <summary>Reports the canonical exception with the caller's parameter name.</summary>
    /// <param name="value">An enum value outside the supported range.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(int.MinValue)]
    [Arguments(-2)]
    [Arguments(-1)]
    [Arguments(11)]
    [Arguments(int.MaxValue)]
    public async Task InvalidPrioritiesForwardDiagnosticNames(int value)
    {
        foreach (var name in new string?[] { "requestedPriority", string.Empty, null })
        {
            Exception? failure = null;
            try
            {
                Dispatcher.ValidatePriority(priority: (DispatcherPriority)value, parameterName: name);
            }
            catch (InvalidEnumArgumentException error)
            {
                failure = error;
            }

            await Assert.That(failure is InvalidEnumArgumentException).IsTrue();
            await Assert.That(((ArgumentException?)failure)?.ParamName).IsEqualTo(name);
        }
    }

    /// <summary>Validation works on a physical foreign thread without creating its dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignValidationDoesNotCreateThreadAssociation()
    {
        var field = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(typeof(Dispatcher).FullName, "_current");
        Exception? failure = null;
        var unassociatedBefore = false;
        var unassociatedAfter = false;
        var worker = new Thread(() =>
        {
            try
            {
                unassociatedBefore = field.GetValue(null) is null;
                Dispatcher.ValidatePriority(priority: DispatcherPriority.Normal, parameterName: null);
                try
                {
                    Dispatcher.ValidatePriority(priority: DispatcherPriority.Invalid, parameterName: "foreignPriority");
                    throw new InvalidOperationException("Invalid foreign-thread input was accepted.");
                }
                catch (InvalidEnumArgumentException error) when (error.ParamName == "foreignPriority")
                {
                    unassociatedAfter = field.GetValue(null) is null;
                }
            }
            catch (Exception error)
            {
                Volatile.Write(ref failure, error);
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ForeignThreadTimeoutSeconds));
        await Assert.That(joined).IsTrue();
        await Assert.That(Volatile.Read(ref failure)).IsNull();
        await Assert.That(unassociatedBefore).IsTrue();
        await Assert.That(unassociatedAfter).IsTrue();
    }
}
