// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Xps;

namespace RPF.Printing.Tests;

/// <summary>Tests the XPS exception types.</summary>
public sealed class XpsExceptionTests
{
    /// <summary>A failure description.</summary>
    private const string Message = "The fixed page part is missing.";

    /// <summary>Verifies the exceptions form the WPF hierarchy.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExceptionsFormTheWpfHierarchy()
    {
        await Assert.That(typeof(XpsException).BaseType).IsEqualTo(typeof(Exception));
        await Assert.That(typeof(XpsPackagingException).BaseType).IsEqualTo(typeof(XpsException));
        await Assert.That(typeof(XpsSerializationException).BaseType).IsEqualTo(typeof(XpsException));
    }

    /// <summary>Verifies the constructors keep the message and the inner exception.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConstructorsKeepMessageAndInnerException()
    {
        var inner = new InvalidOperationException(Message);
        XpsException[] plain = [new(), new XpsPackagingException(), new XpsSerializationException()];
        XpsException[] described = [new(Message), new XpsPackagingException(Message), new XpsSerializationException(Message)];
        XpsException[] wrapped = [new(Message, inner), new XpsPackagingException(Message, inner), new XpsSerializationException(Message, inner)];

        foreach (var exception in plain)
        {
            await Assert.That(exception.Message).IsNotEmpty();
            await Assert.That(exception.InnerException).IsNull();
        }

        foreach (var exception in described)
        {
            await Assert.That(exception.Message).IsEqualTo(Message);
            await Assert.That(exception.InnerException).IsNull();
        }

        foreach (var exception in wrapped)
        {
            await Assert.That(exception.Message).IsEqualTo(Message);
            await Assert.That(exception.InnerException).IsSameReferenceAs(inner);
        }
    }
}
