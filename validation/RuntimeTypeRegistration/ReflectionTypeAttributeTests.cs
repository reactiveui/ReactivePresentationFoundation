// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Checks attribute discovery on the current provider's reflection type.</summary>
[NotInParallel]
public sealed class ReflectionTypeAttributeTests
{
    /// <summary>The switch controlling reflection fallback.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Projected and inherited attributes remain available and a changed provider is queried again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProjectedTypeAttributesFollowCurrentProvider()
    {
        const int expectedFirstCount = 2;
        const int expectedCalls = 2;
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var provider = new AttributeProjectionProvider();
        try
        {
            RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(AttributeInput));
            TypeDescriptor.AddProvider(provider, typeof(AttributeInput));

            List<string> first = [];
            foreach (var attribute in RuntimeTypeRegistry.GetProviderReflectionType(typeof(AttributeInput)).GetCustomAttributes<Attribute>(true))
            {
                if (attribute is ProjectionAttribute projection)
                {
                    first.Add(projection.Value);
                }
            }

            await Assert.That(first).Contains("derived");
            await Assert.That(first).Contains("base");
            await Assert.That(first.Count).IsEqualTo(expectedFirstCount);

            provider.UseSecond = true;
            List<string> second = [];
            foreach (var attribute in RuntimeTypeRegistry.GetProviderReflectionType(typeof(AttributeInput)).GetCustomAttributes<Attribute>(true))
            {
                if (attribute is ProjectionAttribute projection)
                {
                    second.Add(projection.Value);
                }
            }

            await Assert.That(second.Count).IsEqualTo(1);
            await Assert.That(second[0]).IsEqualTo("second");
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(AttributeInput));
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Identifies the original provider input.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct AttributeInput(int Value);

    /// <summary>Provides inherited metadata for the first projection.</summary>
    [Projection("base")]
    public class BaseProjection
    {
        /// <summary>Gets an unused distinguishing value.</summary>
        public int Value { get; }
    }

    /// <summary>Provides metadata on the first projection.</summary>
    [Projection("derived")]
    public sealed class FirstProjection : BaseProjection;

    /// <summary>Provides metadata on the second projection.</summary>
    [Projection("second")]
    public sealed class SecondProjection
    {
        /// <summary>Gets an unused distinguishing value.</summary>
        public int Value { get; }
    }

    /// <summary>Identifies retained projected metadata.</summary>
    /// <param name="value">The identifying value.</param>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    private sealed class ProjectionAttribute(string value) : Attribute
    {
        /// <summary>Gets the identifying value.</summary>
        internal string Value { get; } = value;
    }

    /// <summary>A provider whose projection can change between requests.</summary>
    private sealed class AttributeProjectionProvider : TypeDescriptionProvider
    {
        /// <summary>Gets or sets whether the second projection is returned.</summary>
        internal bool UseSecond { get; set; }

        /// <summary>Gets the number of requests.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance)
        {
            Calls++;
            return UseSecond ? typeof(SecondProjection) : typeof(FirstProjection);
        }
    }
}
