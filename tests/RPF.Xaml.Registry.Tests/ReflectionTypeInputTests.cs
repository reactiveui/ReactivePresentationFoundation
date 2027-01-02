// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF.Validation;

/// <summary>Checks provider lookup with reflection fallback disabled.</summary>
public sealed class ReflectionTypeInputTests
{
    /// <summary>Registration preserves the input, while each lookup uses the current provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredInputTracksProviderChanges()
    {
        const int expectedCalls = 2;
        var input = typeof(ReflectionTypeInputTests);
        RuntimeTypeRegistry.RegisterReflectionTypeInput(input);
        var provider = new ProjectionProvider();
        TypeDescriptor.AddProvider(provider, input);
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(input)).IsEqualTo(typeof(string));
            provider.Changed = true;
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(input)).IsEqualTo(typeof(int));
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
            await Assert.That(provider.Input).IsSameReferenceAs(input);
            await Assert.That(provider.Instance).IsNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, input);
        }

        await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(input)).IsSameReferenceAs(input);
    }

    /// <summary>A missing input can be registered and retried without registering wrappers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetryRequiresExactInputIdentity()
    {
        var input = typeof(ProjectionProvider);
        var error = await Assert.That(() => RuntimeTypeRegistry.GetProviderReflectionType(input)).Throws<RuntimeTypeRegistrationException>();
        await Assert.That(error!.Message).Contains("RegisterReflectionTypeInput(type)");
        RuntimeTypeRegistry.RegisterReflectionTypeInput(input);
        await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(input)).IsSameReferenceAs(input);
        var wrapper = new TypeDelegator(input);
        await Assert.That(() => RuntimeTypeRegistry.GetProviderReflectionType(wrapper)).Throws<RuntimeTypeRegistrationException>();
    }

    /// <summary>Null registration identifies the invalid parameter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullInputIsRejected()
    {
        var error = await Assert.That(static () => RuntimeTypeRegistry.RegisterReflectionTypeInput(null!)).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("type");
    }

    /// <summary>Changes the reflection type between requests.</summary>
    private sealed class ProjectionProvider : TypeDescriptionProvider
    {
        /// <summary>Gets or sets a value indicating whether the projection changed.</summary>
        internal bool Changed { get; set; }

        /// <summary>Gets the number of provider requests.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the requested type.</summary>
        internal Type? Input { get; private set; }

        /// <summary>Gets the requested instance.</summary>
        internal object? Instance { get; private set; }

        /// <inheritdoc/>
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance)
        {
            Calls++;
            Input = objectType;
            Instance = instance;
            return Changed ? typeof(int) : typeof(string);
        }
    }
}
