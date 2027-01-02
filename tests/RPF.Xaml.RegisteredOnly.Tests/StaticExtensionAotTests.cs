// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.StaticExtensionAot.Tests;

/// <summary>Exercises the actual System.Xaml static extension with reflection fallback disabled.</summary>
public sealed class StaticExtensionAotTests
{
    /// <summary>The inherited private getter value.</summary>
    private const int GetterValue = 42;

    /// <summary>The inherited field value.</summary>
    private const int FieldValue = 17;

    /// <summary>Defines named flags for enum parsing.</summary>
    [Flags]
    public enum Options
    {
        /// <summary>No flags.</summary>
        None = 0,

        /// <summary>The first flag.</summary>
        First = 1,

        /// <summary>The second flag.</summary>
        Second = 2,
    }

    /// <summary>Registered-only lookup preserves WPF hierarchy and getter behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredOwnerUsesWpfFieldAndPropertyOrder()
    {
        RPF.XamlStaticMemberRegistry.Register(typeof(DerivedOwner));
        await Assert.That(new StaticExtension(nameof(BaseOwner.HiddenGetter)) { MemberType = typeof(DerivedOwner) }.ProvideValue(null!)).IsEqualTo(GetterValue);
        await Assert.That(new StaticExtension(nameof(DerivedOwner.Conflict)) { MemberType = typeof(DerivedOwner) }.ProvideValue(null!)).IsEqualTo(FieldValue);
        await Assert.That(static () => new StaticExtension(nameof(DerivedOwner.WriteOnlyHiding)) { MemberType = typeof(DerivedOwner) }.ProvideValue(null!)).Throws<ArgumentException>();
        await Assert.That(static () => new StaticExtension(nameof(BaseOwner.Throwing)) { MemberType = typeof(DerivedOwner) }.ProvideValue(null!)).Throws<TargetInvocationException>();
        var services = new ResolverServices();
        await Assert.That(new StaticExtension("fixture:Owner.HiddenGetter").ProvideValue(services)).IsEqualTo(GetterValue);
        await Assert.That(services.LastName).IsEqualTo("fixture:Owner");
    }

    /// <summary>A missing owner registration fails explicitly in a published registered-only application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnregisteredOwnerHasActionableFailure()
    {
        await Assert.That(static () => new StaticExtension(nameof(UnregisteredOwner.Value)) { MemberType = GetUnregisteredOwner() }.ProvideValue(null!)).Throws<InvalidOperationException>();
    }

    /// <summary>Enum parsing stays available without static-member registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumValuesUseTheRuntimeParser()
    {
        await Assert.That(new StaticExtension("First, Second") { MemberType = typeof(Options) }.ProvideValue(null!)).IsEqualTo(Options.First | Options.Second);
    }

    /// <summary>Gets the owner indirectly so generated registration does not cover it.</summary>
    /// <returns>The unregistered type.</returns>
    private static Type GetUnregisteredOwner() => typeof(UnregisteredOwner);

    /// <summary>Provides public static members on a base owner.</summary>
    public class BaseOwner
    {
        /// <summary>A base field beats a derived property.</summary>
        public static readonly int Conflict = FieldValue;

        /// <summary>The readable base property value.</summary>
        private const int BasePropertyValue = 9;

        /// <summary>Gets or sets a value using a private getter.</summary>
        public static int HiddenGetter { private get => GetterValue; set { } }

        /// <summary>Gets the value hidden by a write-only property.</summary>
        public static int WriteOnlyHiding => BasePropertyValue;

        /// <summary>Gets a value by throwing through the reflection invocation wrapper.</summary>
        public static int Throwing => throw new InvalidOperationException("getter");

        /// <summary>Gets or sets an instance member on the non-static base fixture.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Hides members of a base owner.</summary>
    public sealed class DerivedOwner : BaseOwner
    {
        /// <summary>The hidden derived property value.</summary>
        private const int DerivedPropertyValue = 99;

        /// <summary>Gets a property hidden by a base field.</summary>
        public static new int Conflict => DerivedPropertyValue;

        /// <summary>Sets a write-only property hiding a readable base property.</summary>
        [SuppressMessage("Design", "SST1421", Justification = "WPF lookup must be tested against a write-only property hiding a readable base property.")]
        public static new int WriteOnlyHiding { set { } }
    }

    /// <summary>Has a member but is deliberately not registered.</summary>
    public sealed class UnregisteredOwner
    {
        /// <summary>Gets a value.</summary>
        public static string Value => "unused";

        /// <summary>Gets or sets an instance member on the owner.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Resolves the qualified fixture type through the public XAML service.</summary>
    private sealed class ResolverServices : IServiceProvider, IXamlTypeResolver
    {
        /// <summary>Gets the last requested type name.</summary>
        public string? LastName { get; private set; }

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName)
        {
            LastName = qualifiedTypeName;
            return typeof(DerivedOwner);
        }
    }
}
