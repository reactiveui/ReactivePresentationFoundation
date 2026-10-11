// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the standalone exception filter delegate contract.</summary>
public sealed class UpdateSourceExceptionFilterCallbackTests
{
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

    /// <summary>Typed callbacks preserve arguments, return identity, and null values.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task TypedInvocationPreservesIdentityAndNulls()
    {
        var expression = new object();
        var exception = new InvalidOperationException();
        var result = new object();
        var observed = false;
        UpdateSourceExceptionFilterCallback callback = (actualExpression, actualException) =>
        {
            observed = ReferenceEquals(expression, actualExpression)
                && ReferenceEquals(exception, actualException);
            return result;
        };
        var returned = callback(bindExpression: expression, exception: exception);
        await Assert.That(observed && ReferenceEquals(result, returned)).IsTrue();

        var nullArgumentsObserved = false;
        callback = (actualExpression, actualException) =>
        {
            nullArgumentsObserved = actualExpression is null && actualException is null;
            return ReturnNull();
        };
        returned = callback(bindExpression: null!, exception: null!);
        await Assert.That(nullArgumentsObserved).IsTrue();
        await Assert.That(returned).IsNull();
    }

    /// <summary>Multicast callbacks return the last result and stop on the original exception.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MulticastPreservesReturnAndExceptionProtocol()
    {
        var exception = new InvalidOperationException();
        var result = new object();
        var order = new List<int>();
        UpdateSourceExceptionFilterCallback first = (_, e) =>
        {
            order.Add(FirstInvocation);
            return e;
        };
        UpdateSourceExceptionFilterCallback last = (_, _) =>
        {
            order.Add(LastInvocation);
            return result;
        };
        var callback = first + last;
        var sender = new object();
        var returned = callback(sender, exception);
        await Assert.That(ReferenceEquals(returned, result)).IsTrue();
        await Assert.That(order.SequenceEqual(ExpectedSuccessfulOrder)).IsTrue();

        order.Clear();
        UpdateSourceExceptionFilterCallback failing = (_, _) =>
        {
            order.Add(FailingInvocation);
            throw exception;
        };
        callback = first + failing + last;
        Exception? caught = null;
        try
        {
            _ = callback(null!, exception);
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        await Assert.That(ReferenceEquals(caught, exception)).IsTrue();
        await Assert.That(order.SequenceEqual(ExpectedFailingOrder)).IsTrue();
    }

    /// <summary>Returns the deliberately null callback result.</summary>
    /// <returns>A null value through the delegate's non-nullable contract.</returns>
    private static object ReturnNull() => null!;
}
