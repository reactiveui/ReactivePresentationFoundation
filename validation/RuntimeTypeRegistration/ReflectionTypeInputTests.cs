// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Checks provider reflection-type inputs in registered-only Native AOT execution.</summary>
[NotInParallel]
public sealed class ReflectionTypeInputTests
{
    /// <summary>The switch controlling reflection fallback.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>A registered input asks the current provider on every lookup, including after provider removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredInputUsesCurrentProvider()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        const int expectedCalls = 2;
        var provider = new ProjectionProvider();
        var installed = false;
        try
        {
            RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(ProviderInput));
            TypeDescriptor.AddProvider(provider, typeof(ProviderInput));
            installed = true;
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(typeof(ProviderInput))).IsEqualTo(typeof(FirstProjection));
            provider.UseSecond = true;
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(typeof(ProviderInput))).IsEqualTo(typeof(SecondProjection));
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
            await Assert.That(provider.LastInput).IsEqualTo(typeof(ProviderInput));
            await Assert.That(provider.LastInstance).IsNull();
            TypeDescriptor.RemoveProvider(provider, typeof(ProviderInput));
            installed = false;
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(typeof(ProviderInput))).IsEqualTo(typeof(ProviderInput));
        }
        finally
        {
            if (installed)
            {
                TypeDescriptor.RemoveProvider(provider, typeof(ProviderInput));
            }

            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>A missing input reports the registration needed and succeeds after registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingInputCanBeRegisteredAndRetried()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var error = await Assert.That(static () => RuntimeTypeRegistry.GetProviderReflectionType(typeof(RetryInput))).Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RegisterReflectionTypeInput(type)");
            RuntimeTypeRegistry.RegisterReflectionTypeInput(typeof(RetryInput));
            await Assert.That(RuntimeTypeRegistry.GetProviderReflectionType(typeof(RetryInput))).IsEqualTo(typeof(RetryInput));
            var wrapper = new TypeDelegator(typeof(RetryInput));
            await Assert.That(() => RuntimeTypeRegistry.GetProviderReflectionType(wrapper)).Throws<RuntimeTypeRegistrationException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Converter registration makes the input available before provider callbacks, including after a failed attempt.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConverterRegistrationPublishesInputBeforeProviderCallback()
    {
        const int expectedCalls = 2;
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var provider = new ReentrantInputProvider();
        try
        {
            await Assert.That(static () => RuntimeTypeRegistry.GetProviderReflectionType(typeof(ReentrantInput))).Throws<RuntimeTypeRegistrationException>();
            TypeDescriptor.AddProvider(provider, typeof(ReentrantInput));
            var error = await Assert.That(static () => RuntimeTypeRegistration<ReentrantInput>.RegisterConverter()).Throws<InvalidOperationException>();
            await Assert.That(error!.Message).IsEqualTo("First registration failed.");
            await Assert.That(provider.Observed).IsEqualTo(typeof(ReentrantInput));
            RuntimeTypeRegistration<ReentrantInput>.RegisterConverter();
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
            await Assert.That(provider.Observed).IsEqualTo(typeof(ReentrantInput));
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ReentrantInput));
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Null cannot be registered as a provider input.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullInputIsRejected()
    {
        var error = await Assert.That(static () => RuntimeTypeRegistry.RegisterReflectionTypeInput(null!)).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("type");
    }

    /// <summary>Identifies the input whose provider changes.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct ProviderInput(int Value);

    /// <summary>Identifies an initially unregistered input.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct RetryInput(int Value);

    /// <summary>Isolates provider reentry from other registrations.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct ReentrantInput(int Value);

    /// <summary>The initial projected type.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct FirstProjection(int Value);

    /// <summary>The later projected type.</summary>
    /// <param name="Value">An unused distinguishing value.</param>
    private readonly record struct SecondProjection(int Value);

    /// <summary>Looks up the reflection input during converter registration and fails once.</summary>
    private sealed class ReentrantInputProvider : TypeDescriptionProvider
    {
        /// <summary>Gets the number of registration attempts.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the reflection type observed inside registration.</summary>
        internal Type? Observed { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => Calls > 1;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Calls++;
            Observed = RuntimeTypeRegistry.GetProviderReflectionType(typeof(T));
            if (Calls != 1)
            {
                return;
            }

            throw new InvalidOperationException("First registration failed.");
        }

        /// <inheritdoc/>
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance) => objectType;
    }

    /// <summary>A provider whose projection can change between lookups.</summary>
    private sealed class ProjectionProvider : TypeDescriptionProvider
    {
        /// <summary>Gets or sets whether to return the second projection.</summary>
        internal bool UseSecond { get; set; }

        /// <summary>Gets the number of provider requests.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the most recent input type.</summary>
        internal Type? LastInput { get; private set; }

        /// <summary>Gets the most recent input instance.</summary>
        internal object? LastInstance { get; private set; }

        /// <inheritdoc/>
        [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
        public override Type GetReflectionType(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type objectType,
            object? instance)
        {
            Calls++;
            LastInput = objectType;
            LastInstance = instance;
            return UseSecond ? typeof(SecondProjection) : typeof(FirstProjection);
        }
    }
}
