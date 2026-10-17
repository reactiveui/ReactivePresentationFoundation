// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

#nullable disable annotations

public static class UpdateSourceExceptionFilterReferenceCaller
{
    public static void Verify()
    {
        static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Typed callback contract failed."); }
        var expression = new object();
        var exception = new InvalidOperationException("source update");
        var result = new object();
        UpdateSourceExceptionFilterCallback callback = (actualExpression, actualException) =>
        {
            Require(ReferenceEquals(expression, actualExpression) && ReferenceEquals(exception, actualException));
            return result;
        };
        Require(ReferenceEquals(callback(bindExpression: expression, exception: exception), result));
        callback = (actualExpression, actualException) => { Require(actualExpression is null && actualException is null); return null; };
        Require(callback(bindExpression: null, exception: null) is null);
        callback = (_, e) => e;
        Require(ReferenceEquals(callback(expression, exception), exception));
        var order = new List<int>();
        UpdateSourceExceptionFilterCallback first = (_, _) => { order.Add(1); return exception; };
        UpdateSourceExceptionFilterCallback last = (_, _) => { order.Add(2); return result; };
        callback = first + last;
        Require(ReferenceEquals(callback(expression, exception), result) && order.SequenceEqual(new[] { 1, 2 }));
        order.Clear();
        UpdateSourceExceptionFilterCallback failing = (_, _) => { order.Add(3); throw exception; };
        callback = first + failing + last;
        try { callback(expression, exception); throw new InvalidOperationException("Expected original failure."); }
        catch (InvalidOperationException caught) when (ReferenceEquals(caught, exception)) { }
        Require(order.SequenceEqual(new[] { 1, 3 }));
    }
}
