// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using RPF;

namespace RPF.XamlSchemaMemberIntegration.Tests;

/// <summary>Exercises registered member discovery through the real XAML schema.</summary>
public sealed class SchemaMemberIntegrationTests
{
    /// <summary>Properties, events, attached members and constructor parameters remain visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaDiscoversRegisteredMembers()
    {
        XamlSchemaMemberRegistry.Register(typeof(Owner));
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
        var type = new XamlSchemaContext().GetXamlType(typeof(Unregistered));
        await Assert.That(() => type.GetAllMembers()).Throws<InvalidOperationException>();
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

    /// <summary>A deliberately unregistered schema type.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets or sets a value.</summary>
        public int Value { get; set; }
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
