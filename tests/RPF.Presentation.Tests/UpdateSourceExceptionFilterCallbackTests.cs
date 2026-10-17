// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises the standalone exception filter delegate contract.</summary>
public sealed class UpdateSourceExceptionFilterCallbackTests
{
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
            observed = ReferenceEquals(expression, actualExpression) && ReferenceEquals(exception, actualException);
            return result;
        };
        var returned = callback(bindExpression: expression, exception: exception);
        await Assert.That(observed && ReferenceEquals(result, returned)).IsTrue();
        callback = (actualExpression, actualException) =>
        {
            observed = actualExpression is null && actualException is null;
            return null!;
        };
        returned = callback(bindExpression: null!, exception: null!);
        await Assert.That(observed && returned is null).IsTrue();
    }

    /// <summary>Multicast callbacks return the last result and stop on the original exception.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MulticastPreservesReturnAndExceptionProtocol()
    {
        var exception = new InvalidOperationException();
        var result = new object();
        var order = new List<int>();
        UpdateSourceExceptionFilterCallback first = (_, e) => { order.Add(1); return e; };
        UpdateSourceExceptionFilterCallback last = (_, _) => { order.Add(2); return result; };
        var callback = first + last;
        var returned = callback(new object(), exception);
        await Assert.That(ReferenceEquals(returned, result) && order.SequenceEqual(new[] { 1, 2 })).IsTrue();
        order.Clear();
        UpdateSourceExceptionFilterCallback failing = (_, _) => { order.Add(3); throw exception; };
        callback = first + failing + last;
        Exception? caught = null;
        try { callback(null!, exception); }
        catch (InvalidOperationException error) { caught = error; }
        await Assert.That(ReferenceEquals(caught, exception) && order.SequenceEqual(new[] { 1, 3 })).IsTrue();
    }
}
