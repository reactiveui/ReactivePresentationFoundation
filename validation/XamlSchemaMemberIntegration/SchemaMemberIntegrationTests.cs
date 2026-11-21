// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.XamlSchemaMemberIntegration.Tests;

/// <summary>Exercises registered member discovery through the real XAML schema.</summary>
public sealed class SchemaMemberIntegrationTests
{
    /// <summary>Generated registration exposes properties, events, attached members and constructor parameters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaDiscoversRegisteredMembers()
    {
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(Owner));
        var members = type.GetAllMembers();
        var attached = type.GetAllAttachableMembers();
        var parameters = type.GetPositionalParameters(1);
        await Assert.That(Contains(members, nameof(Owner.Value))).IsTrue();
        await Assert.That(Contains(members, nameof(Owner.Changed))).IsTrue();
        await Assert.That(Contains(attached, "Attached")).IsTrue();
        await Assert.That(parameters[0].UnderlyingType).IsEqualTo(typeof(int));
    }

    /// <summary>A schema type without a registration fails when members are requested.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaRequiresExactRegistration()
    {
        var value = new Unregistered();
        var type = new XamlSchemaContext().GetXamlType(value.GetType());
        await Assert.That(() => type.GetAllMembers()).Throws<InvalidOperationException>();
    }

    /// <summary>The real schema invoker binds registered public constructors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvokerConstructsRegisteredTypes()
    {
        var type = new XamlSchemaContext().GetXamlType(typeof(Owner));
        const int value = 42;
        var result = (Owner)type.Invoker.CreateInstance([value]);
        await Assert.That(result.Value).IsEqualTo(value);
    }

    /// <summary>The object writer creates a registered root with its normal invoker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterConstructsRegisteredRoot()
    {
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(WriterOwner));
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(WriterOwner.Text)));
        writer.WriteValue("created");
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(((WriterOwner)writer.Result).Text).IsEqualTo("created");
    }

    /// <summary>The object writer resolves parameterless and overloaded registered factory methods.</summary>
    /// <param name="argument">Whether to supply the factory argument.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WriterInvokesRegisteredFactory(bool argument)
    {
        RPF.XamlSchemaMemberRegistry.Register(typeof(FactoryOwner));
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(FactoryOwner));
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(FactoryOwner.Create));
        writer.WriteEndMember();
        if (argument)
        {
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue("factory-value");
            writer.WriteEndMember();
        }

        writer.WriteEndObject();
        await Assert.That(((FactoryOwner)writer.Result).Text).IsEqualTo(argument ? "factory-value" : "empty");
    }

    /// <summary>The XML writer maps positional arguments through registered constructor metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XmlWriterMapsRegisteredPositionalArguments()
    {
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(PositionalExtension));
        await using var output = new StringWriter();
        using (var writer = new XamlXmlWriter(output, schema))
        {
            writer.WriteStartObject(type);
            writer.WriteStartMember(XamlLanguage.PositionalParameters);
            writer.WriteValue("positional");
            writer.WriteEndMember();
            writer.WriteEndObject();
        }

        await Assert.That(output.ToString().Contains("Value=\"positional\"", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A directly constructed reader root receives member metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderDiscoversGeneratedRootMembers()
    {
        using var reader = new XamlObjectReader(new ReaderOwner { Text = "value" });
        var found = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member?.Name == nameof(ReaderOwner.Text))
            {
                found = true;
            }
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Constructor argument properties are available for a registered reader root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderDiscoversConstructorArguments()
    {
        using var reader = new XamlObjectReader(new ConstructorOwner("argument"));
        var foundArguments = false;
        var foundValue = false;
        while (reader.Read())
        {
            foundArguments |= reader.NodeType == XamlNodeType.StartMember && reader.Member == XamlLanguage.Arguments;
            foundValue |= reader.NodeType == XamlNodeType.Value && Equals(reader.Value, "argument");
        }

        await Assert.That(foundArguments).IsTrue();
        await Assert.That(foundValue).IsTrue();
    }

    /// <summary>Protected root properties remain visible when explicitly enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderDiscoversProtectedRootMembers()
    {
        using var reader = new XamlObjectReader(new ProtectedOwner(), new XamlObjectReaderSettings { AllowProtectedMembersOnRoot = true });
        var found = false;
        while (reader.Read())
        {
            found |= reader.NodeType == XamlNodeType.StartMember && reader.Member?.Name == "Hidden";
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>A directly constructed writer root receives member metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterDiscoversGeneratedRootMembers()
    {
        var settings = new XamlObjectWriterSettings { RootObjectInstance = new WriterOwner() };
        var root = (WriterOwner)settings.RootObjectInstance;
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(root.GetType());
        using var writer = new XamlObjectWriter(schema, settings);
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(WriterOwner.Text)));
        writer.WriteValue("written");
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(root.Text).IsEqualTo("written");
    }

    /// <summary>Checks a schema member name.</summary>
    /// <param name="members">The available members.</param>
    /// <param name="name">The name to find.</param>
    /// <returns>Whether the member exists.</returns>
    private static bool Contains(IEnumerable<XamlMember> members, string name)
    {
        foreach (var member in members)
        {
            if (member.Name == name)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A root created by overloaded factory methods.</summary>
    public sealed class FactoryOwner
    {
        /// <summary>Gets or sets the factory result.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Creates a root without arguments.</summary>
        /// <returns>The new root.</returns>
        public static FactoryOwner Create() => new() { Text = "empty" };

        /// <summary>Creates a root from an argument.</summary>
        /// <param name="text">The text to retain.</param>
        /// <returns>A root containing the argument.</returns>
        public static FactoryOwner Create(string text) => new() { Text = text };
    }

    /// <summary>A deliberately unregistered schema type.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }
    }

    /// <summary>A reader root discovered without a direct schema lookup.</summary>
    public sealed class ReaderOwner
    {
        /// <summary>Gets or sets a value.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>A reader root with a constructor argument property.</summary>
    public sealed class ConstructorOwner
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructorOwner"/> class.</summary>
        /// <param name="value">The constructor argument.</param>
        public ConstructorOwner(string value) => Value = value;

        /// <summary>Gets the constructor argument.</summary>
        [ConstructorArgument("value")]
        public string Value { get; }
    }

    /// <summary>A reader root with a protected property.</summary>
    public class ProtectedOwner
    {
        /// <summary>Gets or sets a protected value.</summary>
        private protected string Hidden { get; set; } = "protected";
    }

    /// <summary>A writer root discovered without a direct schema lookup.</summary>
    public sealed class WriterOwner
    {
        /// <summary>Gets or sets a value.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>A schema type with ordinary and attached members.</summary>
    public sealed class Owner
    {
        /// <summary>Initializes a new instance of the <see cref="Owner"/> class.</summary>
        public Owner() { }

        /// <summary>Initializes a new instance of the <see cref="Owner"/> class.</summary>
        /// <param name="value">The initial value.</param>
        public Owner(int value) => Value = value;

        /// <summary>Occurs when the owner changes.</summary>
        public event EventHandler? Changed;

        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }

        /// <summary>Sets an attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetAttached(Owner owner, int value) => owner.Value = value;

        /// <summary>Raises the event.</summary>
        public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
