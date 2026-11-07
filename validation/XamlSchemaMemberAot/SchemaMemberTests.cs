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
