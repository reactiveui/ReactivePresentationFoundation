// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using RPF;

namespace RPF.AttributeProviderRegistryAot.Tests;

/// <summary>Checks registered attribute providers in Native AOT.</summary>
public sealed class AttributeProviderRegistryAotTests
{
    /// <summary>Null and empty member names read inherited attributes from the provider type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeAttributesAreRetainedAsync()
    {
        const string name = "fixture:type";
        RuntimeTypeRegistry.RegisterAttributeProviderType(name, typeof(Provider));
        var nullMember = RuntimeTypeRegistry.GetAttributeProviderAttributes(name, null);
        var emptyMember = RuntimeTypeRegistry.GetAttributeProviderAttributes(name, string.Empty);
        await Assert.That(DescriptionOf(nullMember)).IsEqualTo("base type");
        await Assert.That(DescriptionOf(emptyMember)).IsEqualTo("base type");
    }

    /// <summary>Public member discovery follows the runtime's inherited and declared member rules.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicMemberAttributesAreRetainedAsync()
    {
        const string name = "fixture:members";
        RuntimeTypeRegistry.RegisterAttributeProviderType(name, typeof(Provider));
        await AssertDescriptionAsync(name, nameof(Provider.Property), "property");
        await AssertDescriptionAsync(name, nameof(Provider.Method), "method");
        await AssertDescriptionAsync(name, nameof(Provider.Field), "field");
        await AssertDescriptionAsync(name, nameof(Provider.InheritedProperty), "inherited property");
        await AssertDescriptionAsync(name, nameof(Provider.InheritedMethod), "inherited method");
        await Assert.That(RuntimeTypeRegistry.GetAttributeProviderAttributes(name, nameof(Provider.InheritedField)))
            .IsEmpty();
        await Assert.That(RuntimeTypeRegistry.GetAttributeProviderAttributes(name, "NoSuchMember")).IsEmpty();
    }

    /// <summary>Lookup uses the first member in the runtime's public member ordering.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverloadedMemberUsesFirstRuntimeResultAsync()
    {
        const string name = "fixture:overloads";
        RuntimeTypeRegistry.RegisterAttributeProviderType(name, typeof(Provider));
        var members = typeof(Provider).GetMember(nameof(Provider.Overload));
        const int expectedMemberCount = 2;
        await Assert.That(members.Length).IsEqualTo(expectedMemberCount);
        var expected = members[0].GetCustomAttribute<DescriptionAttribute>(true)!.Description;
        var actual = DescriptionOf(RuntimeTypeRegistry.GetAttributeProviderAttributes(name, nameof(Provider.Overload)));
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Unknown names fail while explicitly missing names produce no attributes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingNamesAndArgumentsAreHandledAsync()
    {
        const string missing = "fixture:missing";
        await Assert.That(static () => RuntimeTypeRegistry.RegisterAttributeProviderType(null!, typeof(Provider)))
            .Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterAttributeProviderType("fixture:null-type", null!))
            .Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.RegisterMissingAttributeProviderType(null!))
            .Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.GetAttributeProviderAttributes(null!, null))
            .Throws<ArgumentNullException>();
        await Assert.That(static () => RuntimeTypeRegistry.GetAttributeProviderAttributes("fixture:unknown", null))
            .Throws<RuntimeTypeRegistrationException>();
        RuntimeTypeRegistry.RegisterMissingAttributeProviderType(missing);
        RuntimeTypeRegistry.RegisterMissingAttributeProviderType(string.Empty);
        await Assert.That(RuntimeTypeRegistry.GetAttributeProviderAttributes(missing, null)).IsEmpty();
        await Assert.That(RuntimeTypeRegistry.GetAttributeProviderAttributes(missing, "Member")).IsEmpty();
        await Assert.That(RuntimeTypeRegistry.GetAttributeProviderAttributes(string.Empty, null)).IsEmpty();
    }

    /// <summary>Checks a member's description.</summary>
    /// <param name="typeName">The registered type name.</param>
    /// <param name="memberName">The public member name.</param>
    /// <param name="expected">The expected description.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDescriptionAsync(string typeName, string memberName, string expected)
    {
        var attributes = RuntimeTypeRegistry.GetAttributeProviderAttributes(typeName, memberName);
        await Assert.That(DescriptionOf(attributes)).IsEqualTo(expected);
    }

    /// <summary>Gets the description from an attribute set.</summary>
    /// <param name="attributes">The attributes returned by the registry.</param>
    /// <returns>The description.</returns>
    private static string DescriptionOf(Attribute[] attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute is DescriptionAttribute description)
            {
                return description.Description;
            }
        }

        throw new InvalidOperationException("Expected a description attribute.");
    }

    /// <summary>Declares inherited attribute and public members.</summary>
    [Description("base type")]
    public class BaseProvider
    {
        /// <summary>A field inherited by the provider.</summary>
        [Description("inherited field")]
        public static readonly string InheritedField = "base";

        /// <summary>Gets an inherited property.</summary>
        [Description("inherited property")]
        public string InheritedProperty => "base";

        /// <summary>Provides an inherited method.</summary>
        [Description("inherited method")]
        public void InheritedMethod() { }
    }

    /// <summary>Declares public members with distinct attribute values.</summary>
    public sealed class Provider : BaseProvider
    {
        /// <summary>A public field.</summary>
        [Description("field")]
        public static readonly string Field = "field";

        /// <summary>Gets a public property.</summary>
        [Description("property")]
        public string Property => "property";

        /// <summary>A public method.</summary>
        [Description("method")]
        public void Method() { }

        /// <summary>A parameterless overload.</summary>
        [Description("zero")]
        public void Overload() { }

        /// <summary>An overload with an argument.</summary>
        /// <param name="value">A fixture value.</param>
        [Description("one")]
        public void Overload(int value) => _ = value;
    }
}
