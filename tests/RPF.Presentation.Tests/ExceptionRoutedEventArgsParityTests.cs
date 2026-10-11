// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF exception event payload and public metadata.</summary>
public sealed class ExceptionRoutedEventArgsParityTests
{
    /// <summary>The exception is exposed by an explicit nullable-oblivious WPF getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMetadataMatchesWpfReference()
    {
        var type = typeof(ExceptionRoutedEventArgs);
        var property = type.GetProperty(nameof(ExceptionRoutedEventArgs.ErrorException))!;
        var attributes = type.GetCustomAttributesData();
        var hasNullableAttributes = false;
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                hasNullableAttributes = true;
                break;
            }
        }

        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetConstructors()).IsEmpty();
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Exception));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetMethod!.IsDefined(typeof(CompilerGeneratedAttribute), false)).IsFalse();
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(hasNullableAttributes).IsFalse();
    }

    /// <summary>Construction retains the original routed event and exception references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalConstructorRetainsPayloadIdentity()
    {
        var constructor = typeof(ExceptionRoutedEventArgs).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(RoutedEvent), typeof(Exception)],
            null)!;
        var routedEvent = UIElement.KeyDownEvent;
        var error = new InvalidOperationException("provider failure");
        var args = (ExceptionRoutedEventArgs)constructor.Invoke([routedEvent, error]);
        var nullError = (ExceptionRoutedEventArgs)constructor.Invoke([routedEvent, null]);

        await Assert.That(args.RoutedEvent).IsSameReferenceAs(routedEvent);
        await Assert.That(args.ErrorException).IsSameReferenceAs(error);
        await Assert.That(nullError.ErrorException).IsNull();
    }
}
