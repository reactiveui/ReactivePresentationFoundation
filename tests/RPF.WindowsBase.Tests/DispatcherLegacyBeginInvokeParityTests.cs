// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the WPF legacy dispatcher BeginInvoke overloads.</summary>
public sealed class DispatcherLegacyBeginInvokeParityTests
{
    /// <summary>The two-argument addition result.</summary>
    private const int AdditionResult = 7;

    /// <summary>The first addition operand.</summary>
    private const int FirstOperand = 3;

    /// <summary>The second addition operand.</summary>
    private const int SecondOperand = 4;

    /// <summary>The number of hidden priority-first overloads.</summary>
    private const int PriorityFirstOverloads = 3;

    /// <summary>The four-argument overload's parameter count.</summary>
    private const int FourParameters = 4;

    /// <summary>Bounds the fresh owner-thread test.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Checks public signatures, legacy attributes and nullable-oblivious parameter shapes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyOverloadsMatchWpfMetadata()
    {
        var type = typeof(Dispatcher);
        var noArguments = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(DispatcherPriority), typeof(Delegate)]);
        var oneArgument = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(DispatcherPriority), typeof(Delegate), typeof(object)]);
        var additionalArguments = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(DispatcherPriority), typeof(Delegate), typeof(object), typeof(object[])]);
        var methodFirst = type.GetMethod(nameof(Dispatcher.BeginInvoke), [typeof(Delegate), typeof(DispatcherPriority), typeof(object[])]);
        var methods = new[] { noArguments, oneArgument, additionalArguments, methodFirst };
        var names = new[] { "priority", "method", "arg", "args" };

        foreach (var method in methods)
        {
            await Assert.That(method).IsNotNull();
            await Assert.That(method!.IsPublic && !method.IsStatic).IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(DispatcherOperation));
            await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            foreach (var parameter in method.GetParameters())
            {
                if (parameter.ParameterType.IsValueType)
                {
                    continue;
                }

                var info = new NullabilityInfoContext().Create(parameter);
                await Assert.That(info.ReadState).IsEqualTo(NullabilityState.Unknown);
                if (parameter.ParameterType.IsArray)
                {
                    await Assert.That(info.ElementType!.ReadState).IsEqualTo(NullabilityState.Unknown);
                }
            }
        }

        for (var index = 0; index < PriorityFirstOverloads; index++)
        {
            var method = methods[index]!;
            var browsable = method.GetCustomAttribute<BrowsableAttribute>();
            await Assert.That(browsable).IsNotNull();
            await Assert.That(browsable!.Browsable).IsFalse();
            await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()?.State).IsEqualTo(EditorBrowsableState.Never);
        }

        var parameters = additionalArguments!.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(FourParameters);
        for (var index = 0; index < parameters.Length; index++)
        {
            await Assert.That(parameters[index].Name).IsEqualTo(names[index]);
        }

        await Assert.That(parameters[3].IsDefined(typeof(ParamArrayAttribute), false)).IsTrue();
        await Assert.That(oneArgument!.GetParameters()[2].IsDefined(typeof(ParamArrayAttribute), false)).IsFalse();
        await Assert.That(methodFirst!.GetParameters()[2].IsDefined(typeof(ParamArrayAttribute), false)).IsTrue();
        await Assert.That(methodFirst.GetCustomAttribute<BrowsableAttribute>()).IsNull();
        await Assert.That(methodFirst.GetCustomAttribute<EditorBrowsableAttribute>()).IsNull();
    }

    /// <summary>Invalid priority is rejected before a null delegate for all priority-bearing overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PriorityValidationPrecedesNullDelegate()
    {
        var failures = RunOnOwner<Exception?[]>(static dispatcher =>
        {
            var invalidNoArguments = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Invalid, (Delegate)null!));
            var invalidFixed = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Invalid, null!, arg: null!));
            var invalidAdditional = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Invalid, null!, null!, args: null!));
            var invalidMethodFirst = Capture(() => dispatcher.BeginInvoke(method: null!, priority: DispatcherPriority.Invalid, args: null!));
            var nullNoArguments = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)null!));
            var nullFixed = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Normal, null!, arg: null!));
            var nullAdditional = Capture(() => dispatcher.BeginInvoke(DispatcherPriority.Normal, null!, null!, args: null!));
            var nullMethodFirst = Capture(() => dispatcher.BeginInvoke(method: null!, priority: DispatcherPriority.Normal, args: null!));
            return [invalidNoArguments, invalidFixed, invalidAdditional, invalidMethodFirst, nullNoArguments, nullFixed, nullAdditional, nullMethodFirst];
        });

        for (var index = 0; index < FourParameters; index++)
        {
            var failure = failures[index];
            await Assert.That(failure).IsTypeOf<InvalidEnumArgumentException>();
            await Assert.That(((InvalidEnumArgumentException)failure!).ParamName).IsEqualTo("priority");
        }

        for (var index = FourParameters; index < failures.Length; index++)
        {
            var failure = failures[index];
            await Assert.That(failure).IsTypeOf<ArgumentNullException>();
            await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo("method");
        }
    }

    /// <summary>Single null, explicit null params, multi-argument and zero-argument callbacks retain their arguments and results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelegateArgumentsAndResultsMatchWpf()
    {
        var result = RunOnOwner(RunArgumentCallbacks);
        await Assert.That(result.FixedArgumentWasNull).IsTrue();
        await Assert.That(result.FixedResult).IsSameReferenceAs(result.Token);
        await Assert.That(result.AdditionalFirst).IsSameReferenceAs(result.Token);
        await Assert.That(result.AdditionalSecond).IsNull();
        await Assert.That(result.AdditionalResult).IsEqualTo("combined");
        await Assert.That(result.SumResult).IsEqualTo(AdditionResult);
        await Assert.That(result.ZeroCalled).IsTrue();
        await Assert.That(result.PostArgument).IsSameReferenceAs(result.Token);
        await Assert.That(result.AllCompleted).IsTrue();
        await Assert.That(result.OwnerThread).IsTrue();
    }

    /// <summary>Legacy priority-bearing overloads participate in dispatcher priority scheduling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyOverloadsHonorPriorityOrdering()
    {
        var calls = RunOnOwner(static dispatcher =>
        {
            var observed = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Background, new Action<object>(_ => observed.Add("background")), arg: null!);
            _ = dispatcher.BeginInvoke(method: new Action(() => observed.Add("send")), priority: DispatcherPriority.Send, args: null!);
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action<object, object>((_, _) => observed.Add("normal")), null!, args: null!);
            dispatcher.Pump();
            return observed.ToArray();
        });
        await Assert.That(calls).IsEquivalentTo(["send", "normal", "background"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>After shutdown each new legacy overload returns an already-aborted operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownReturnsAbortedOperations()
    {
        var result = RunOnOwner(static dispatcher =>
        {
            dispatcher.InvokeShutdown();
            var calls = 0;
            Action<object> one = _ => calls++;
            Action<object, object> two = (_, _) => calls++;
            Action none = () => calls++;
            var fixedArgument = dispatcher.BeginInvoke(DispatcherPriority.Normal, one, arg: null!);
            var additional = dispatcher.BeginInvoke(DispatcherPriority.Normal, two, null!, args: null!);
            var methodFirst = dispatcher.BeginInvoke(method: none, priority: DispatcherPriority.Normal, args: null!);
            return (fixedArgument.Status, Additional: additional.Status, MethodFirst: methodFirst.Status, Calls: calls);
        });
        await Assert.That(result.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.Additional).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.MethodFirst).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.Calls).IsEqualTo(0);
    }

    /// <summary>Runs and captures delegate arguments and operation results on the dispatcher owner.</summary>
    /// <param name="dispatcher">The owner-thread dispatcher.</param>
    /// <returns>The captured callback observations.</returns>
    private static (bool FixedArgumentWasNull, object? FixedResult, object Token, object? AdditionalFirst, object? AdditionalSecond,
        object? AdditionalResult, object? SumResult, bool ZeroCalled, object? PostArgument, bool AllCompleted, bool OwnerThread) RunArgumentCallbacks(Dispatcher dispatcher)
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var executedOnOwner = true;
        var token = new object();
        var fixedArgumentWasNull = false;
        object? additionalFirst = null;
        object? additionalSecond = token;
        object? postArgument = null;
        var zeroCalled = false;
        DispatcherOperationCallback fixedCallback = arg =>
        {
            executedOnOwner &= ownerThread == Environment.CurrentManagedThreadId;
            fixedArgumentWasNull = arg is null;
            return token;
        };
        Func<object, object, string> additionalCallback = (first, second) =>
        {
            additionalFirst = first;
            additionalSecond = second;
            return "combined";
        };
        Func<int, int, int> sum = static (first, second) => first + second;
        Action zero = () => zeroCalled = true;
        SendOrPostCallback post = state => postArgument = state;
        var fixedOperation = dispatcher.BeginInvoke(DispatcherPriority.Normal, fixedCallback, arg: null!);
        var additionalOperation = dispatcher.BeginInvoke(DispatcherPriority.Normal, additionalCallback, token, args: null!);
        var sumOperation = dispatcher.BeginInvoke(method: sum, priority: DispatcherPriority.Normal, args: [FirstOperand, SecondOperand]);
        var zeroOperation = dispatcher.BeginInvoke(method: zero, priority: DispatcherPriority.Normal, args: null!);
        var postOperation = dispatcher.BeginInvoke(DispatcherPriority.Normal, post, arg: token);
        dispatcher.Pump();
        var allCompleted = fixedOperation.Status == DispatcherOperationStatus.Completed && additionalOperation.Status == DispatcherOperationStatus.Completed &&
            sumOperation.Status == DispatcherOperationStatus.Completed && zeroOperation.Status == DispatcherOperationStatus.Completed && postOperation.Status == DispatcherOperationStatus.Completed;
        return (fixedArgumentWasNull, fixedOperation.Result, token, additionalFirst, additionalSecond, additionalOperation.Result,
            sumOperation.Result, zeroCalled, postArgument, allCompleted, executedOnOwner);
    }

    /// <summary>Captures a synchronous validation exception.</summary>
    /// <param name="action">The operation to attempt.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs a dispatcher fixture on a fresh physical owner thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="callback">The owner-thread fixture.</param>
    /// <returns>The immutable observations.</returns>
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
