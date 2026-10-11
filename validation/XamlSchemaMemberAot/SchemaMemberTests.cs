// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using RPF;

namespace RPF.XamlSchemaMemberAot.Tests;

/// <summary>Checks registered-only schema metadata enumeration.</summary>
public sealed class SchemaMemberTests
{
    /// <summary>Preserves public and nonpublic properties, events, methods and constructors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredTypePreservesMemberKindsAndFlags()
    {
        XamlSchemaMemberRegistry.Register(typeof(Owner));
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags methods = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetProperties(typeof(Owner), instance), static item => item.Name == nameof(Owner.Value))).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetProperties(typeof(Owner), instance), static item => item.Name == "Hidden")).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetEvents(typeof(Owner), instance), static item => item.Name == nameof(Owner.Changed))).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetMethods(typeof(Owner), methods), static item => item.Name == nameof(Owner.SetAttached))).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetConstructors(typeof(Owner), instance), static item => item.GetParameters().Length == 1)).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetPublicConstructors(typeof(Owner)), static item => item.GetParameters().Length == 0)).IsTrue();
        await Assert.That(Array.Exists(XamlSchemaMemberRegistry.GetPublicConstructors(typeof(Owner)), static item => item.GetParameters().Length == 1)).IsFalse();
        await Assert.That(XamlSchemaMemberRegistry.GetParameterlessConstructor(typeof(Owner), instance) is not null).IsTrue();
        await Assert.That(XamlSchemaMemberRegistry.CreateInstance(typeof(Owner), []) is Owner).IsTrue();
    }

    /// <summary>Unregistered types fail explicitly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationFails() =>
        await Assert.That(static () => XamlSchemaMemberRegistry.GetProperties(typeof(Unregistered), BindingFlags.Instance | BindingFlags.Public)).Throws<InvalidOperationException>();

    /// <summary>Activation preserves the CLR nullable-value default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableActivationReturnsNull()
    {
        XamlSchemaMemberRegistry.Register(typeof(int?));
        await Assert.That(XamlSchemaMemberRegistry.CreateInstance(typeof(int?), null)).IsNull();
    }

    /// <summary>Factory lookup preserves overloads, visibility and missing-registration errors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredFactoryMethodsPreserveReflectionBehavior()
    {
        XamlSchemaMemberRegistry.Register(typeof(FactoryOwner));
        const BindingFlags publicFlags = BindingFlags.Public | BindingFlags.Static;
        const BindingFlags allFlags = publicFlags | BindingFlags.NonPublic;
        const int publicCount = 2;
        const int allCount = 3;
        var parameterless = XamlSchemaMemberRegistry.GetParameterlessMethod(typeof(FactoryOwner), nameof(FactoryOwner.Create), publicFlags);
        await Assert.That(parameterless!.Invoke(null, null)).IsEqualTo(Environment.NewLine);
        await Assert.That(XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), nameof(FactoryOwner.Create), publicFlags).Length).IsEqualTo(publicCount);
        await Assert.That(XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), nameof(FactoryOwner.Create), allFlags).Length).IsEqualTo(allCount);
        var expected = typeof(FactoryOwner).GetMember(nameof(FactoryOwner.Create), MemberTypes.Method, allFlags);
        var actual = XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), nameof(FactoryOwner.Create), allFlags);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
        const BindingFlags ignoringCase = allFlags | BindingFlags.IgnoreCase;
        var expectedCase = typeof(FactoryOwner).GetMember("create", MemberTypes.Method, ignoringCase);
        var actualCase = XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), "create", ignoringCase);
        await Assert.That(actualCase.SequenceEqual(expectedCase)).IsTrue();
        await Assert.That(static () => XamlSchemaMemberRegistry.GetNamedMethods(typeof(FactoryOwner), null!, BindingFlags.Public | BindingFlags.Static)).Throws<ArgumentNullException>();
        await Assert.That(XamlSchemaMemberRegistry.GetParameterlessMethod(typeof(FactoryOwner), "AbsentFactory", publicFlags)).IsNull();
        await Assert.That(static () => XamlSchemaMemberRegistry.GetNamedMethods(typeof(Unregistered), "AbsentFactory", BindingFlags.Public | BindingFlags.Static)).Throws<InvalidOperationException>();
    }

    /// <summary>Inherited and hidden static overloads retain the reflection candidate order.</summary>
    /// <param name="flatten">Whether inherited public static members are included.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisteredFactoriesMatchInheritedReflection(bool flatten)
    {
        XamlSchemaMemberRegistry.Register(typeof(DerivedFactory));
        var flags = BindingFlags.Public | BindingFlags.Static | (flatten ? BindingFlags.FlattenHierarchy : BindingFlags.Default);
        var expected = typeof(DerivedFactory).GetMember(nameof(DerivedFactory.Create), MemberTypes.Method, flags);
        var actual = XamlSchemaMemberRegistry.GetNamedMethods(typeof(DerivedFactory), nameof(DerivedFactory.Create), flags);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Direct schema, reader and writer roots receive generated registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedRootsPreserveMetadata()
    {
        _ = new XamlSchemaContext().GetXamlType(typeof(SchemaOwner));
        _ = new XamlObjectReader(new ReaderOwner());
        var settings = new XamlObjectWriterSettings { RootObjectInstance = new WriterOwner() };
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
        await Assert.That(XamlSchemaMemberRegistry.GetProperties(typeof(SchemaOwner), flags).Length).IsEqualTo(1);
        await Assert.That(XamlSchemaMemberRegistry.GetProperties(typeof(ReaderOwner), flags).Length).IsEqualTo(1);
        await Assert.That(XamlSchemaMemberRegistry.GetProperties(settings.RootObjectInstance!.GetType(), flags).Length).IsEqualTo(1);
    }

    /// <summary>Provides factory overloads for registered lookup.</summary>
    public static class FactoryOwner
    {
        /// <summary>Creates a value without arguments.</summary>
        /// <returns>The marker.</returns>
        public static string Create() => Environment.NewLine;

        /// <summary>Creates a value with one argument.</summary>
        /// <param name="value">The marker.</param>
        /// <returns>The supplied value.</returns>
        public static string Create(string value) => value;

        /// <summary>Creates a value through an internal overload.</summary>
        /// <param name="value">The marker.</param>
        /// <returns>The formatted value.</returns>
        internal static string Create(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A base type with a static factory.</summary>
    public class BaseFactory
    {
        /// <summary>Gets or sets an instance value.</summary>
        public int Value { get; set; }

        /// <summary>Returns the supplied text.</summary>
        /// <param name="value">The supplied text.</param>
        /// <returns>The text.</returns>
        public static string Create(string value) => value;
    }

    /// <summary>A derived type with another static factory.</summary>
    public sealed class DerivedFactory : BaseFactory
    {
        /// <summary>Formats the supplied number.</summary>
        /// <param name="value">The supplied number.</param>
        /// <returns>The formatted number.</returns>
        public static string Create(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A directly requested schema type.</summary>
    public sealed class SchemaOwner
    {
        /// <summary>Gets an instance value.</summary>
        public bool Value => true;
    }

    /// <summary>A directly constructed reader root.</summary>
    public sealed class ReaderOwner
    {
        /// <summary>Gets an instance value.</summary>
        public bool Value => true;
    }

    /// <summary>A directly constructed writer root.</summary>
    public sealed class WriterOwner
    {
        /// <summary>Gets an instance value.</summary>
        public bool Value => true;
    }

    /// <summary>A schema owner with several kinds of members.</summary>
    public sealed class Owner
    {
        /// <summary>Initializes a new instance of the <see cref="Owner"/> class.</summary>
        public Owner() { }

        /// <summary>Initializes a new instance of the <see cref="Owner"/> class.</summary>
        /// <param name="value">The initial value.</param>
        internal Owner(int value) => Value = value;

        /// <summary>Occurs when the owner changes.</summary>
        public event EventHandler? Changed;

        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }

        /// <summary>Gets an assembly-visible value.</summary>
        internal int Hidden => Value;

        /// <summary>Sets an attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetAttached(Owner owner, int value) => owner.Value = value;

        /// <summary>Raises the event.</summary>
        public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A type intentionally omitted from registration.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets an instance value.</summary>
        public bool Value => true;
    }
}
