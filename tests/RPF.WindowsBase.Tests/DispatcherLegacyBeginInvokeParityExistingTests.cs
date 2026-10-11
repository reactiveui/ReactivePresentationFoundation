// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the existing WPF legacy dispatcher overloads.</summary>
public sealed class DispatcherLegacyBeginInvokeParityExistingTests
{
    /// <summary>The first addition operand.</summary>
    private const int FirstOperand = 3;

    /// <summary>The second addition operand.</summary>
    private const int SecondOperand = 4;

    /// <summary>The expected addition result.</summary>
    private const int AdditionResult = 7;

    /// <summary>The number of queued exception probes.</summary>
    private const int FailureCount = 5;

    /// <summary>Bounds each fresh dispatcher owner thread.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The existing signatures and effective nullability match the WPF reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingOverloadsHaveWpfMetadata()
    {
        var type = typeof(Dispatcher);
        var normal = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(Delegate), typeof(object[])])!;
        var prioritized = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(DispatcherPriority), typeof(Delegate)])!;
        var normalParameters = normal.GetParameters();
        var normalReturn = new NullabilityInfoContext().Create(normal.ReturnParameter).ReadState;
        var delegateNullability = new NullabilityInfoContext().Create(normalParameters[0]).ReadState;
        var argumentNullability = new NullabilityInfoContext().Create(normalParameters[1]);
        var prioritizedReturn = new NullabilityInfoContext().Create(prioritized.ReturnParameter).ReadState;
        var prioritizedDelegate = new NullabilityInfoContext().Create(prioritized.GetParameters()[1]).ReadState;

        await Assert.That(normal.IsPublic && !normal.IsStatic).IsTrue();
        await Assert.That(normal.ReturnType).IsEqualTo(typeof(DispatcherOperation));
        await Assert.That(normal.GetCustomAttribute<BrowsableAttribute>()).IsNull();
        await Assert.That(normal.GetCustomAttribute<EditorBrowsableAttribute>()).IsNull();
        await Assert.That(normalParameters[1].IsDefined(typeof(ParamArrayAttribute), false)).IsTrue();
        await Assert.That(normalReturn).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(delegateNullability).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(argumentNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(argumentNullability.ElementType!.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(prioritized.IsPublic && !prioritized.IsStatic).IsTrue();
        await Assert.That(prioritized.ReturnType).IsEqualTo(typeof(DispatcherOperation));
        await Assert.That(prioritized.GetCustomAttribute<BrowsableAttribute>()!.Browsable).IsFalse();
        await Assert.That(prioritized.GetCustomAttribute<EditorBrowsableAttribute>()!.State).IsEqualTo(EditorBrowsableState.Never);
        await Assert.That(prioritizedReturn).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(prioritizedDelegate).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>The normal overload preserves null, empty, single and multiple arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingOverloadsExecuteOnOwnerWithArgumentsAndPriority()
    {
        var result = RunOnOwner(RunCallbacks);
        await Assert.That(result.Order).IsEquivalentTo(["send", "null", "empty", "single", "multiple"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.SingleArgument).IsSameReferenceAs(result.Token);
        await Assert.That(result.SingleResult).IsSameReferenceAs(result.Token);
        await Assert.That(result.MultipleResult).IsEqualTo(AdditionResult);
        await Assert.That(result.AllCompleted).IsTrue();
        await Assert.That(result.OwnerThread).IsTrue();
    }

    /// <summary>Posting either existing legacy overload after shutdown returns an aborted operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingOverloadsReturnAbortedAfterShutdown()
    {
        var result = RunOnOwner(static dispatcher =>
        {
            dispatcher.InvokeShutdown();
            var calls = 0;
            Action callback = () => calls++;
            var normal = dispatcher.BeginInvoke(method: callback, args: null!);
            var prioritized = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)callback);
            return (Normal: normal.Status, Priority: prioritized.Status, Calls: calls);
        });
        await Assert.That(result.Normal).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.Priority).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.Calls).IsEqualTo(0);
    }

    /// <summary>Common delegates report their original exceptions; arbitrary delegates retain DynamicInvoke wrapping.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommonDelegateFailuresAndFallbackUseWpfExceptionIdentity()
    {
        var result = RunOnOwner(RunFailures);
        await Assert.That(result.Observed.Length).IsEqualTo(FailureCount);
        await Assert.That(result.Observed[0]).IsSameReferenceAs(result.ActionFailure);
        await Assert.That(result.Observed[1]).IsSameReferenceAs(result.CallbackFailure);
        await Assert.That(result.Observed[2]).IsSameReferenceAs(result.PostFailure);
        await Assert.That(result.Observed[3]).IsTypeOf<TargetInvocationException>();
        await Assert.That(result.Observed[3].InnerException).IsSameReferenceAs(result.FallbackFailure);
        await Assert.That(result.Observed[4]).IsSameReferenceAs(result.PriorityFailure);
    }

    /// <summary>Queues callbacks and captures values before returning from the owner thread.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <returns>The recorded execution and operation values.</returns>
    private static (string[] Order, object Token, object? SingleArgument, object? SingleResult, object? MultipleResult,
        bool AllCompleted, bool OwnerThread) RunCallbacks(Dispatcher dispatcher)
    {
        var owner = Environment.CurrentManagedThreadId;
        var onOwner = true;
        var order = new List<string>();
        var token = new object();
        object? singleArgument = null;
        Action nullArguments = () =>
        {
            onOwner &= owner == Environment.CurrentManagedThreadId;
            order.Add("null");
        };
        Action emptyArguments = () => order.Add("empty");
        DispatcherOperationCallback single = argument =>
        {
            order.Add("single");
            singleArgument = argument;
            return argument;
        };
        Func<int, int, int> multiple = (first, second) =>
        {
            order.Add("multiple");
            return first + second;
        };
        Action priority = () => order.Add("send");
        var nullOperation = dispatcher.BeginInvoke(method: nullArguments, args: null!);
        var emptyOperation = dispatcher.BeginInvoke(method: emptyArguments, args: []);
        var singleOperation = dispatcher.BeginInvoke(method: single, args: [token]);
        var multipleOperation = dispatcher.BeginInvoke(method: multiple, args: [FirstOperand, SecondOperand]);
        var priorityOperation = dispatcher.BeginInvoke(DispatcherPriority.Send, (Delegate)priority);
        dispatcher.Pump();
        var allCompleted = nullOperation.Status == DispatcherOperationStatus.Completed && emptyOperation.Status == DispatcherOperationStatus.Completed &&
            singleOperation.Status == DispatcherOperationStatus.Completed && multipleOperation.Status == DispatcherOperationStatus.Completed &&
            priorityOperation.Status == DispatcherOperationStatus.Completed;
        return (order.ToArray(), token, singleArgument, singleOperation.Result, multipleOperation.Result, allCompleted, onOwner);
    }

    /// <summary>Runs one failure for each known delegate path and a fallback delegate.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <returns>The routed failures and their original exceptions.</returns>
    private static (Exception[] Observed, Exception ActionFailure, Exception CallbackFailure, Exception PostFailure,
        Exception FallbackFailure, Exception PriorityFailure) RunFailures(Dispatcher dispatcher)
    {
        var observed = new List<Exception>();
        dispatcher.UnhandledException += (_, arguments) =>
        {
            observed.Add(arguments.Exception);
            arguments.Handled = true;
        };
        var actionFailure = new InvalidOperationException("action");
        var callbackFailure = new InvalidOperationException("callback");
        var postFailure = new InvalidOperationException("post");
        var fallbackFailure = new InvalidOperationException("fallback");
        var priorityFailure = new InvalidOperationException("priority");
        Action action = () => throw actionFailure;
        DispatcherOperationCallback callback = _ => throw callbackFailure;
        SendOrPostCallback post = _ => throw postFailure;
        Func<int, int> fallback = _ => throw fallbackFailure;
        Action priority = () => throw priorityFailure;
        _ = dispatcher.BeginInvoke(method: action, args: null!);
        _ = dispatcher.BeginInvoke(method: callback, args: [null!]);
        _ = dispatcher.BeginInvoke(method: post, args: [null!]);
        _ = dispatcher.BeginInvoke(method: fallback, args: [FirstOperand]);
        _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)priority);
        dispatcher.Pump();
        return (observed.ToArray(), actionFailure, callbackFailure, postFailure, fallbackFailure, priorityFailure);
    }

    /// <summary>Runs a fixture on a fresh owner thread and propagates failures.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The dispatcher fixture.</param>
    /// <returns>The captured observations.</returns>
    private static T RunOnOwner<T>(Func<Dispatcher, T> callback)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                result = callback(dispatcher);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(ThreadTimeout))
        {
            throw new TimeoutException("The dispatcher owner did not finish within its timeout.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }
}
