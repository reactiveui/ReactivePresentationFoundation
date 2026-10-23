// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies accessor visibility rules while parsing XAML members.</summary>
public sealed class XamlMemberVisibilityTests
{
    /// <summary>The ordinary CLR namespace used by the member fixtures.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The value assigned by scalar member markup.</summary>
    private const string ScalarValue = "value";

    /// <summary>The value inserted into the read-only collection.</summary>
    private const string CollectionValue = "item";

    /// <summary>Verifies a public getter does not make a scalar with a private setter writable from XAML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicGetterWithPrivateSetterIsUnknown()
    {
        AccessorVisibilityPrivateSetter instance = new();
        instance.SetValue(ScalarValue);
        XamlMember member = ReadMember(
            $"<local:AccessorVisibilityPrivateSetter xmlns:local=\"{FixtureNamespace}\" PrivateSetterValue=\"{ScalarValue}\" />",
            nameof(AccessorVisibilityPrivateSetter.PrivateSetterValue),
            new());

        await Assert.That(member.IsUnknown).IsTrue();
        await Assert.That(instance.PrivateSetterValue).IsEqualTo(ScalarValue);
    }

    /// <summary>Verifies a public read-only collection stays visible and receives items during object writing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPublicCollectionIsKnownAndPopulated()
    {
        const string markup = $"<local:AccessorVisibilityCollectionRoot xmlns:local=\"{FixtureNamespace}\" " +
            "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
            $"<local:AccessorVisibilityCollectionRoot.Items><x:String>{CollectionValue}</x:String>" +
            "</local:AccessorVisibilityCollectionRoot.Items></local:AccessorVisibilityCollectionRoot>";
        XamlMember member = ReadMember(markup, nameof(AccessorVisibilityCollectionRoot.Items), new());
        AccessorVisibilityCollectionRoot result = Transform<AccessorVisibilityCollectionRoot>(markup, new());

        await Assert.That(member.IsUnknown).IsFalse();
        await Assert.That(result.Items.Count).IsEqualTo(1);
        await Assert.That(result.Items[0]).IsEqualTo(CollectionValue);
    }

    /// <summary>Verifies an internal scalar setter is available only when its assembly is local.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalSetterUsesLocalAssemblyVisibility()
    {
        const string markup = $"<local:AccessorVisibilityInternalSetter xmlns:local=\"{FixtureNamespace}\" InternalSetterValue=\"{ScalarValue}\" />";
        XamlMember withoutLocalAssembly = ReadMember(markup, nameof(AccessorVisibilityInternalSetter.InternalSetterValue), new());
        XamlMember withLocalAssembly = ReadMember(
            markup,
            nameof(AccessorVisibilityInternalSetter.InternalSetterValue),
            new() { LocalAssembly = typeof(AccessorVisibilityInternalSetter).Assembly });

        await Assert.That(withoutLocalAssembly.IsUnknown).IsTrue();
        await Assert.That(withLocalAssembly.IsUnknown).IsFalse();
    }

    /// <summary>Verifies the protected-member option applies to root members and not nested objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedSetterIsAllowedOnlyOnRoot()
    {
        XamlXmlReaderSettings settings = new() { AllowProtectedMembersOnRoot = true };
        const string rootMarkup = $"<local:AccessorVisibilityProtectedSetter xmlns:local=\"{FixtureNamespace}\" ProtectedSetterValue=\"{ScalarValue}\" />";
        const string nestedMarkup = $"<local:AccessorVisibilityHost xmlns:local=\"{FixtureNamespace}\">" +
            $"<local:AccessorVisibilityHost.Child><local:AccessorVisibilityProtectedSetter ProtectedSetterValue=\"{ScalarValue}\" />" +
            "</local:AccessorVisibilityHost.Child></local:AccessorVisibilityHost>";
        XamlMember rootMember = ReadMember(rootMarkup, nameof(AccessorVisibilityProtectedSetter.ProtectedSetterValue), settings);
        XamlMember nestedMember = ReadMember(nestedMarkup, nameof(AccessorVisibilityProtectedSetter.ProtectedSetterValue), settings);

        await Assert.That(rootMember.IsUnknown).IsFalse();
        await Assert.That(nestedMember.IsUnknown).IsTrue();
    }

    /// <summary>Verifies the protected-member option does not expose a private setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedMemberOptionDoesNotExposePrivateSetter()
    {
        XamlMember member = ReadMember(
            $"<local:AccessorVisibilityPrivateSetter xmlns:local=\"{FixtureNamespace}\" PrivateSetterValue=\"{ScalarValue}\" />",
            nameof(AccessorVisibilityPrivateSetter.PrivateSetterValue),
            new() { AllowProtectedMembersOnRoot = true });

        await Assert.That(member.IsUnknown).IsTrue();
    }

    /// <summary>Reads a named member node from XAML.</summary>
    /// <param name="markup">The one-object XAML document.</param>
    /// <param name="memberName">The requested member name.</param>
    /// <param name="settings">The XML reader settings.</param>
    /// <returns>The parsed member descriptor.</returns>
    private static XamlMember ReadMember(string markup, string memberName, XamlXmlReaderSettings settings)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), settings);
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member.Name == memberName)
            {
                return reader.Member;
            }
        }

        throw new InvalidOperationException($"The XAML reader did not produce the '{memberName}' member node.");
    }

    /// <summary>Transforms markup and returns the created root object.</summary>
    /// <typeparam name="T">The expected root type.</typeparam>
    /// <param name="markup">The XAML document.</param>
    /// <param name="settings">The XML reader settings.</param>
    /// <returns>The created root object.</returns>
    private static T Transform<T>(string markup, XamlXmlReaderSettings settings)
        where T : class
    {
        XamlSchemaContext schema = new();
        using var reader = new XamlXmlReader(new StringReader(markup), schema, settings);
        using var writer = new XamlObjectWriter(schema);
        XamlServices.Transform(reader, writer);
        return writer.Result as T ?? throw new InvalidOperationException("The XAML object writer created an unexpected root type.");
    }
}
