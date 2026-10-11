// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how <see cref="CommandConverter"/> uses the type resolver of its context and the registry of command owners.</summary>
[NotInParallel]
public sealed class CommandConverterResolverTests
{
    /// <summary>The switch that selects reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The text that names the command of the unregistered owner.</summary>
    private const string OpenText = "owner.Open";

    /// <summary>The text that names the command property of the registered owner.</summary>
    private const string PropertyText = "owner.Property";

    /// <summary>The number of conversions that ask the context for its resolver.</summary>
    private const int ResolverRequests = 2;

    /// <summary>A context without a type resolver ignores the owner text and finds standard commands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContextWithoutResolverFindsStandardCommandsByName()
    {
        var converter = new CommandConverter();
        var context = new ServiceFreeContext();

        await Assert.That(converter.ConvertFrom(context, null, "Anything.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(() => converter.ConvertFrom(context, null, "Anything.Missing")).Throws<NotSupportedException>();
        await Assert.That(context.ServiceRequests).IsEqualTo(ResolverRequests);
    }

    /// <summary>A resolver that finds no type leaves only the standard commands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverReturningNullFindsStandardCommandsByName()
    {
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null);

        await Assert.That(converter.ConvertFrom(context, null, "ns:Unknown.Paste")).IsSameReferenceAs(ApplicationCommands.Paste);
        await Assert.That(context.ResolvedName).IsEqualTo("ns:Unknown");
        await Assert.That(() => converter.ConvertFrom(context, null, "ns:Unknown.Missing")).Throws<NotSupportedException>();
    }

    /// <summary>A failure of the resolver reaches the caller unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverFailurePropagates()
    {
        var converter = new CommandConverter();
        var context = new ThrowingResolverContext();

        var error = await Assert.That(() => converter.ConvertFrom(context, null, "ns:Owner.Copy")).Throws<InvalidOperationException>();

        await Assert.That(error!.Message).IsEqualTo(ThrowingResolverContext.Failure);
    }

    /// <summary>A leading dot passes an empty type name to the resolver.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeadingDotPassesAnEmptyOwnerName()
    {
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null, typeof(EditingCommands));

        await Assert.That(converter.ConvertFrom(context, null, ".Delete")).IsSameReferenceAs(EditingCommands.Delete);
        await Assert.That(context.ResolvedName).IsEqualTo(string.Empty);
    }

    /// <summary>An owner that nothing registered resolves while reflection discovery is on and is refused while it is off.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredOwnerNeedsReflectionDiscovery()
    {
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null, typeof(CommandConverterUnregisteredOwner));
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
            await Assert.That(converter.ConvertFrom(context, null, OpenText)).IsSameReferenceAs(CommandConverterUnregisteredOwner.Open);

            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            var refused = await Assert.That(() => converter.ConvertFrom(context, null, OpenText)).Throws<InvalidOperationException>();
            await Assert.That(refused!.Message).Contains("XamlStaticMemberRegistry.Register");

            RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterUnregisteredOwner));
            await Assert.That(converter.ConvertFrom(context, null, OpenText)).IsSameReferenceAs(CommandConverterUnregisteredOwner.Open);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Registering an owner twice keeps the lookup unchanged, and a member that the owner lacks is refused.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationIsIdempotentAndMissingMembersAreRefused()
    {
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterOwner));
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterOwner));
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null, typeof(CommandConverterOwner));
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(converter.ConvertFrom(context, null, PropertyText)).IsSameReferenceAs(CommandConverterOwner.Property);
            await Assert.That(() => converter.ConvertFrom(context, null, "owner.Missing")).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertFrom(context, null, "owner.Copy")).Throws<NotSupportedException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A context that offers no services and counts how often it is asked.</summary>
    private sealed class ServiceFreeContext : ITypeDescriptorContext
    {
        /// <summary>Gets the number of service requests.</summary>
        public int ServiceRequests { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            ServiceRequests++;
            return null;
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // The context publishes no changes.
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }

    /// <summary>A context whose type resolver fails.</summary>
    private sealed class ThrowingResolverContext : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <summary>The message of the failure.</summary>
        public const string Failure = "The resolver failed.";

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => throw new InvalidOperationException(Failure);

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // The context publishes no changes.
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
