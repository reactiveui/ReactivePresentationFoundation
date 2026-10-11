// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the standalone collection view filter delegate contract.</summary>
public sealed class FilterEventHandlerTests
{
    /// <summary>The delegate invocation parameter count.</summary>
    private const int ExpectedParameterCount = 2;

    /// <summary>The first successful callback position.</summary>
    private const int FirstInvocation = 1;

    /// <summary>The final successful callback position.</summary>
    private const int LastInvocation = 2;

    /// <summary>The callback position that throws.</summary>
    private const int FailingInvocation = 3;

    /// <summary>The expected successful multicast order.</summary>
    private static readonly int[] ExpectedSuccessfulOrder = [FirstInvocation, LastInvocation];

    /// <summary>The expected multicast order before an exception.</summary>
    private static readonly int[] ExpectedFailingOrder = [FirstInvocation, FailingInvocation];

    /// <summary>Typed invocation preserves argument identity, nulls, mutation, multicast order and exceptions.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InvocationAndReflectionPreserveCanonicalContract()
    {
        await VerifyTypedInvocation();
        await VerifyMulticastInvocation();
        await VerifyReflectionContract();
    }

    /// <summary>Verifies typed callback arguments, nulls, and mutable event data.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyTypedInvocation()
    {
        var sender = new object();
        var item = new object();
        var eventArgs = (FilterEventArgs)Activator.CreateInstance(
            typeof(FilterEventArgs),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            [item],
            null)!;
        var argumentsMatched = false;
        FilterEventHandler handler = (actualSender, e) =>
        {
            argumentsMatched = ReferenceEquals(actualSender, sender)
                && ReferenceEquals(e, eventArgs)
                && ReferenceEquals(e.Item, item)
                && e.Accepted;
            e.Accepted = false;
        };
        handler(sender: sender, e: eventArgs);
        await Assert.That(argumentsMatched).IsTrue();
        await Assert.That(eventArgs.Accepted).IsFalse();

        var nullArgumentsMatched = false;
        handler = (actualSender, e) => nullArgumentsMatched = actualSender is null && e is null;
        handler(sender: null!, e: null!);
        await Assert.That(nullArgumentsMatched).IsTrue();
    }

    /// <summary>Verifies multicast ordering, mutation, and exception propagation.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMulticastInvocation()
    {
        var sender = new object();
        var eventArgs = (FilterEventArgs)Activator.CreateInstance(
            typeof(FilterEventArgs),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            [new object()],
            null)!;
        var order = new List<int>();
        var lastObservedAccepted = false;
        FilterEventHandler first = (_, e) =>
        {
            order.Add(FirstInvocation);
            e.Accepted = true;
        };
        FilterEventHandler last = (_, e) =>
        {
            lastObservedAccepted = e.Accepted;
            order.Add(LastInvocation);
            e.Accepted = false;
        };
        var combined = first + last;
        combined(sender, eventArgs);
        await Assert.That(lastObservedAccepted).IsTrue();
        await Assert.That(eventArgs.Accepted).IsFalse();
        await Assert.That(order.SequenceEqual(ExpectedSuccessfulOrder)).IsTrue();

        order.Clear();
        var failure = new ArgumentException("filter");
        FilterEventHandler failing = (_, _) =>
        {
            order.Add(FailingInvocation);
            throw failure;
        };
        combined = first + failing + last;
        Exception? caught = null;
        try
        {
            combined(sender, eventArgs);
        }
        catch (ArgumentException error)
        {
            caught = error;
        }

        await Assert.That(ReferenceEquals(caught, failure)).IsTrue();
        await Assert.That(order.SequenceEqual(ExpectedFailingOrder)).IsTrue();
    }

    /// <summary>Verifies the delegate's canonical public reflection shape.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyReflectionContract()
    {
        var type = typeof(FilterEventHandler);
        var invoke = type.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        await Assert.That(type.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.Assembly).IsEqualTo(typeof(FilterEventArgs).Assembly);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(ExpectedParameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(parameters[0].Name).IsEqualTo("sender");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(FilterEventArgs));
        await Assert.That(parameters[1].Name).IsEqualTo("e");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Data.FilterEventHandler");
    }
}
