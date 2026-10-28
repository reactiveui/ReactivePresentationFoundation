// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF navigation request argument contract.</summary>
public sealed class RequestNavigateEventArgsParityTests
{
    /// <summary>The number of navigation constructor parameters.</summary>
    private const int ConstructorParameterCount = 2;

    /// <summary>Verifies null and non-null values are stored without validation or transformation.</summary>
    /// <param name="hasUri">Whether the request has a destination.</param>
    /// <param name="target">The navigation target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, "frame")]
    [Arguments(true, "")]
    [Arguments(true, null)]
    [Arguments(false, "frame")]
    [Arguments(false, null)]
    public async Task ConstructorRetainsValues(bool hasUri, string? target)
    {
        Uri? uri = hasUri ? new("relative/path", UriKind.Relative) : null;
        var args = new RequestNavigateEventArgs(uri!, target!);

        await Assert.That(args.Uri).IsSameReferenceAs(uri);
        await Assert.That(args.Target).IsSameReferenceAs(target);
        await Assert.That(args.Source).IsNull();
        await Assert.That(args.OriginalSource).IsNull();
        await Assert.That(args.Handled).IsFalse();
    }

    /// <summary>Verifies the public constructor and property metadata observed in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndPropertiesHaveObliviousMetadata()
    {
        var type = typeof(RequestNavigateEventArgs);
        var constructor = type.GetConstructor([typeof(Uri), typeof(string)])!;
        var parameters = constructor.GetParameters();
        var uri = type.GetProperty(nameof(RequestNavigateEventArgs.Uri))!;
        var target = type.GetProperty(nameof(RequestNavigateEventArgs.Target))!;
        var nullability = new NullabilityInfoContext();

        await Assert.That(type.IsPublic && !type.IsAbstract && !type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(RoutedEventArgs));
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(parameters.Length).IsEqualTo(ConstructorParameterCount);
        await Assert.That(parameters[0].Name).IsEqualTo("uri");
        await Assert.That(parameters[1].Name).IsEqualTo("target");
        await Assert.That(parameters[0].Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameters[1].Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameters[0].GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(parameters[1].GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(nullability.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(parameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(uri.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(target.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(uri.SetMethod).IsNull();
        await Assert.That(target.SetMethod).IsNull();
        await Assert.That(uri.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(target.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(uri.GetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(target.GetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(nullability.Create(uri).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(target).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
