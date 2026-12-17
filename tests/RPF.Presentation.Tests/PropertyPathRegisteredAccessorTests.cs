// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks owner-qualified paths against registered property identities.</summary>
[NotInParallel]
public sealed class PropertyPathRegisteredAccessorTests
{
    /// <summary>The common registered and CLR property name.</summary>
    private const string ValueName = "Value";

    /// <summary>The static CLR property name.</summary>
    private const string StaticValueName = "StaticValue";

    /// <summary>Lookup initializes a previously untouched owner before searching its registrations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColdOwnerIsInitializedDuringLookup()
    {
        var path = Convert(typeof(ColdOwner), ValueName);
        await Assert.That(path.Path).IsEqualTo("(0)");
        await Assert.That(ReferenceEquals(path.PathParameters[0], ColdOwner.Registered)).IsTrue();
    }

    /// <summary>A registered property need not have a public identifier field or CLR wrapper.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FieldlessRegisteredPropertyResolvesByName()
    {
        var expected = FieldlessOwner.Registered;
        var path = Convert(typeof(FieldlessOwner), ValueName);
        await Assert.That(path.Path).IsEqualTo("(0)");
        await Assert.That(path.PathParameters.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(path.PathParameters[0], expected)).IsTrue();
    }

    /// <summary>Attached properties can be registered by an owner that is not a dependency object.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachedPropertyResolvesOnNonDependencyObjectOwner()
    {
        var expected = AttachedOwner.Registered;
        var path = Convert(typeof(AttachedOwner), ValueName);
        await Assert.That(path.Path).IsEqualTo("(0)");
        await Assert.That(ReferenceEquals(path.PathParameters[0], expected)).IsTrue();
    }

    /// <summary>Additional and derived owners use the registered identity.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AdditionalAndDerivedOwnersResolveRegisteredIdentity()
    {
        var expected = AdditionalOwner.Registered;
        var additional = Convert(typeof(AdditionalOwner), ValueName);
        var derived = Convert(typeof(DerivedOwner), ValueName);
        await Assert.That(additional.Path).IsEqualTo("(0)");
        await Assert.That(ReferenceEquals(additional.PathParameters[0], expected)).IsTrue();
        await Assert.That(derived.Path).IsEqualTo("(0)");
        await Assert.That(ReferenceEquals(derived.PathParameters[0], expected)).IsTrue();
    }

    /// <summary>An inherited dependency property takes precedence over a derived CLR property.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedDependencyPropertyPrecedesDerivedClrProperty()
    {
        var path = Convert(typeof(DerivedWithClrProperty), ValueName);
        await Assert.That(ReferenceEquals(path.PathParameters[0], FieldlessOwner.Registered)).IsTrue();
    }

    /// <summary>Unrelated identifier fields cannot stand in for registrations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MisleadingPublicIdentifierDoesNotOverrideRegistrationOrClrProperty()
    {
        var registered = AliasedOwner.Registered;
        var alias = AliasedOwner.ValueProperty;
        var path = Convert(typeof(AliasedOwner), ValueName);
        await Assert.That(ReferenceEquals(path.PathParameters[0], registered)).IsTrue();
        await Assert.That(ReferenceEquals(path.PathParameters[0], alias)).IsFalse();

        var fallback = Convert(typeof(AliasedOwner), StaticValueName);
        await Assert.That(fallback.Path).IsEqualTo("(0)");
        await Assert.That(fallback.PathParameters[0]).IsEqualTo(typeof(AliasedOwner).GetProperty(nameof(AliasedOwner.StaticValue)));
        await Assert.That(static () => Convert(typeof(AliasedOwner), "Absent")).Throws<InvalidOperationException>();
    }

    /// <summary>Normal CLR properties remain available when no dependency property is registered.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HiddenClrPropertyResolvesNearestDeclaration()
    {
        var path = Convert(typeof(DerivedClrOwner), ValueName);
        await Assert.That(path.Path).IsEqualTo("(0)");
        var expected = typeof(DerivedClrOwner).GetProperty(
            nameof(DerivedClrOwner.Value),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(path.PathParameters[0]).IsEqualTo(expected);
    }

    /// <summary>Ambiguous hidden static properties are not resolved by the instance-only fallback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HiddenStaticPropertyIsRejected()
    {
        await Assert.That(static () => Convert(typeof(DerivedClrOwner), StaticValueName)).Throws<InvalidOperationException>();
    }

    /// <summary>Registered-only lookup initializes the owner chain and uses preserved CLR metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredOnlyLookupUsesRegisteredOwnersAndClrMetadata()
    {
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(BaseClrOwner));
        RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(DerivedClrOwner));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedClrOwner));
        ReflectionFallbackCacheIsolation.SetSwitch("RPF.ReflectionFallbackEnabled", false);
        try
        {
            var path = Convert(typeof(DerivedClrOwner), ValueName);
            var expected = typeof(DerivedClrOwner).GetProperty(
                nameof(DerivedClrOwner.Value),
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            await Assert.That(path.PathParameters[0]).IsEqualTo(expected);
            await Assert.That(static () => Convert(typeof(DerivedClrOwner), StaticValueName)).Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch("RPF.ReflectionFallbackEnabled", previous);
        }
    }

    /// <summary>Converts one owner-qualified segment through a deterministic resolver.</summary>
    /// <param name="owner">The resolved owner.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The converted path.</returns>
    private static PropertyPath Convert(Type owner, string name) =>
        (PropertyPath)new PropertyPathConverter().ConvertFrom(new Resolver(owner), CultureInfo.InvariantCulture, $"(Owner.{name})")!;

    /// <summary>Registers an attached property on an ordinary CLR owner.</summary>
    public static class AttachedOwner
    {
        /// <summary>The registered identity.</summary>
        internal static readonly DependencyProperty Registered = DependencyProperty.RegisterAttached(ValueName, typeof(string), typeof(AttachedOwner));
    }

    /// <summary>Provides an owner not initialized before its name lookup.</summary>
    public sealed class ColdOwner : DependencyObject
    {
        /// <summary>The registered identity.</summary>
        internal static readonly DependencyProperty Registered = DependencyProperty.Register(ValueName, typeof(string), typeof(ColdOwner));
    }

    /// <summary>Registers an identity without exposing a conventional field.</summary>
    public class FieldlessOwner : DependencyObject
    {
        /// <summary>The registered identity.</summary>
        internal static readonly DependencyProperty Registered = DependencyProperty.Register(ValueName, typeof(string), typeof(FieldlessOwner));
    }

    /// <summary>Hides a registered base property with a CLR property.</summary>
    public sealed class DerivedWithClrProperty : FieldlessOwner
    {
        /// <summary>Gets the unrelated CLR property.</summary>
        public string Value => string.Empty;
    }

    /// <summary>Adds an unrelated owner without a conventional field.</summary>
    public class AdditionalOwner : DependencyObject
    {
        /// <summary>The added identity.</summary>
        internal static readonly DependencyProperty Registered = FieldlessOwner.Registered.AddOwner(typeof(AdditionalOwner));
    }

    /// <summary>Inherits the additional owner's registration.</summary>
    public sealed class DerivedOwner : AdditionalOwner;

    /// <summary>Provides unrelated fields alongside registered and CLR properties.</summary>
    public sealed class AliasedOwner : DependencyObject
    {
        /// <summary>An unrelated public identifier.</summary>
        public static readonly DependencyProperty ValueProperty = FieldlessOwner.Registered;

        /// <summary>An unrelated public identifier for a CLR property.</summary>
        public static readonly DependencyProperty StaticValueProperty = FieldlessOwner.Registered;

        /// <summary>An unrelated public identifier for an absent property.</summary>
        public static readonly DependencyProperty AbsentProperty = FieldlessOwner.Registered;

        /// <summary>The actual registration for Value.</summary>
        internal static readonly DependencyProperty Registered = DependencyProperty.Register(ValueName, typeof(string), typeof(AliasedOwner));

        /// <summary>Gets a CLR static property.</summary>
        public static string StaticValue => string.Empty;
    }

    /// <summary>Defines a property which a derived class hides.</summary>
    public class BaseClrOwner
    {
        /// <summary>Gets a static property hidden by the derived owner.</summary>
        public static string StaticValue => string.Empty;

        /// <summary>Gets the base property.</summary>
        public string Value => string.Empty;
    }

    /// <summary>Hides the base property with a different type.</summary>
    public sealed class DerivedClrOwner : BaseClrOwner
    {
        /// <summary>Gets the derived static property.</summary>
        public static new int StaticValue => 0;

        /// <summary>Gets the derived property.</summary>
        public new int Value => 0;
    }

    /// <summary>Provides the owner type for qualified paths.</summary>
    /// <param name="owner">The resolved owner type.</param>
    private sealed class Resolver(Type owner) : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == "Owner" ? owner : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
