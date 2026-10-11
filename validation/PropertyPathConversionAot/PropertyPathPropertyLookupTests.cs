// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks the preserved CLR metadata used by property-path owner lookup.</summary>
public sealed class PropertyPathPropertyLookupTests
{
    /// <summary>A registered owner resolves its public property and reports absent names.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredOwnerResolvesProperty()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Owner));

        var property = RuntimeTypeRegistry.GetPropertyPathProperty(typeof(Owner), nameof(Owner.Value));
        await Assert.That(property?.DeclaringType).IsEqualTo(typeof(Owner));
        await Assert.That(property?.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(RuntimeTypeRegistry.GetPropertyPathProperty(typeof(Owner), "value")).IsNull();
    }

    /// <summary>A public static property inherited from a base owner is visible.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredOwnerResolvesInheritedStaticProperty()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedOwner));

        var property = RuntimeTypeRegistry.GetPropertyPathProperty(typeof(DerivedOwner), nameof(BaseOwner.Inherited));
        await Assert.That(property?.DeclaringType).IsEqualTo(typeof(BaseOwner));
        await Assert.That(property!.GetMethod!.IsStatic).IsTrue();
    }

    /// <summary>Ambiguous instance properties select the declaration closest to the requested owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HiddenInstancePropertySelectsNearestDeclaration()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedOwner));

        var property = RuntimeTypeRegistry.GetPropertyPathProperty(typeof(DerivedOwner), nameof(DerivedOwner.Instance));
        await Assert.That(property?.DeclaringType).IsEqualTo(typeof(DerivedOwner));
        await Assert.That(property?.PropertyType).IsEqualTo(typeof(int));
    }

    /// <summary>Ambiguous static properties do not resolve through the instance-property fallback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HiddenStaticPropertiesAreNotSelectedByAmbiguityFallback()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedOwner));

        await Assert.That(RuntimeTypeRegistry.GetPropertyPathProperty(typeof(DerivedOwner), nameof(DerivedOwner.HiddenStatic))).IsNull();
    }

    /// <summary>Registered-only lookup reports a missing owner registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnregisteredOwnerRequiresRegistrationWithoutReflectionFallback()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(RuntimeTypeRegistry.GetPropertyPathProperty(typeof(UnregisteredOwner), nameof(UnregisteredOwner.Value))).IsNotNull();
        }
        else
        {
            var error = await Assert.That(static () => RuntimeTypeRegistry.GetPropertyPathProperty(typeof(UnregisteredOwner), nameof(UnregisteredOwner.Value)))
                .Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))");
        }
    }

    /// <summary>Provides a directly registered property owner.</summary>
    public sealed class Owner
    {
        /// <summary>Gets a property found on the owner itself.</summary>
        public string Value => string.Empty;
    }

    /// <summary>Provides inherited and hidden properties.</summary>
    public class BaseOwner
    {
        /// <summary>Gets an inherited static property.</summary>
        public static string Inherited => string.Empty;

        /// <summary>Gets a static property hidden with a different return type.</summary>
        public static string HiddenStatic => string.Empty;

        /// <summary>Gets an instance property hidden with a different return type.</summary>
        public string Instance => string.Empty;
    }

    /// <summary>Provides nearer declarations for ambiguous property lookups.</summary>
    public sealed class DerivedOwner : BaseOwner
    {
        /// <summary>Gets a hidden static property.</summary>
        public static new int HiddenStatic => 0;

        /// <summary>Gets a hidden instance property.</summary>
        public new int Instance => 0;
    }

    /// <summary>Provides a type intentionally omitted from the registry.</summary>
    public sealed class UnregisteredOwner
    {
        /// <summary>Gets an unregistered property.</summary>
        public string Value => string.Empty;
    }
}
