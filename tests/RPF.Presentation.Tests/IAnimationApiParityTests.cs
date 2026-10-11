// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF animation interface contract.</summary>
public sealed class IAnimationApiParityTests
{
    /// <summary>The number of parameters on the WPF interface method.</summary>
    private const int ParameterCount = 3;

    /// <summary>The interface exposes exactly the WPF method and oblivious nullable metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InterfaceMatchesReferenceMetadata()
    {
        var type = typeof(IAnimation);
        var methods = type.GetMethods();
        await Assert.That(type.IsPublic && type.IsInterface && type.IsAbstract).IsTrue();
        await Assert.That(type.Assembly).IsEqualTo(typeof(AnimationClock).Assembly);
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(methods.Length).IsEqualTo(1);
        var method = methods[0];
        await Assert.That(method.Name).IsEqualTo("GetCurrentValue");
        await Assert.That(method.IsPublic && method.IsAbstract && method.IsVirtual).IsTrue();
        await Assert.That(method.IsStatic).IsFalse();
        await Assert.That(method.GetGenericArguments().Length).IsEqualTo(0);
        await Assert.That(method.ReturnType).IsEqualTo(typeof(object));
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = method.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(ParameterCount);
        await Assert.That(parameters[0].Name).IsEqualTo("defaultOriginValue");
        await Assert.That(parameters[1].Name).IsEqualTo("defaultDestinationValue");
        await Assert.That(parameters[2].Name).IsEqualTo("animationClock");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(object));
        await Assert.That(parameters[2].ParameterType).IsEqualTo(typeof(AnimationClock));
        var nullable = new NullabilityInfoContext();
        await Assert.That(nullable.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in parameters)
        {
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(nullable.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        await Assert.That(type.IsAssignableFrom(typeof(AnimationTimeline))).IsFalse();
    }

    /// <summary>A custom implementation can be used through the WPF interface.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InterfaceDispatchPreservesArgumentsAndReturn()
    {
        var origin = new object();
        var destination = new object();
        var implementation = new AnimationProbe();
        IAnimation animation = implementation;
        var result = animation.GetCurrentValue(origin, destination, null!);
        await Assert.That(result).IsSameReferenceAs(destination);
        await Assert.That(implementation.Origin).IsSameReferenceAs(origin);
        await Assert.That(implementation.Destination).IsSameReferenceAs(destination);
        await Assert.That(implementation.Clock).IsNull();
    }

    /// <summary>A consumer-defined implementation.</summary>
    private sealed class AnimationProbe : IAnimation
    {
        /// <summary>Gets the observed origin.</summary>
        public object? Origin { get; private set; }

        /// <summary>Gets the observed destination.</summary>
        public object? Destination { get; private set; }

        /// <summary>Gets the observed clock.</summary>
        public AnimationClock? Clock { get; private set; }

        /// <inheritdoc/>
        public object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            Origin = defaultOriginValue;
            Destination = defaultDestinationValue;
            Clock = animationClock;
            return defaultDestinationValue;
        }
    }
}
