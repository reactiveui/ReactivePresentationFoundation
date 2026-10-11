// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained direct fixups against pinned WPF source, without native runtime receipts.</summary>
/// <remarks>
/// NameFixupToken.ResolveName searches captured dictionaries, NameFixupGraph.ResolveDependenciesTo
/// checks their resolved identity, and GetRemainingSimpleFixups removes tokens before yielding.
/// XamlObjectWriter.Clear retains the dependency graph in dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The registration requested by the abandoned graph.</summary>
    private const string RequestedName = "requested";

    /// <summary>A new private graph cannot satisfy a direct reference captured in an abandoned graph.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearPreservesDirectFixupWithOriginalPrivateScope()
    {
        using var writer = new XamlObjectWriter(new());
        var abandoned = StartPendingRoot(writer);
        writer.Clear();
        WriteNamedRoot(writer);
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(abandoned.Value).IsNull();

        // GetRemainingSimpleFixups drains even unresolved tokens before completion throws.
        writer.Clear();
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(FixupRoot)));
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsTypeOf<FixupRoot>();
        await Assert.That(abandoned.Value).IsNull();
    }

    /// <summary>A captured external dictionary remains live after the private graph is cleared.</summary>
    /// <param name="registerExternal">Whether registrations use the provided dictionary directly.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearRetainsDirectFixupExternalDictionary(bool registerExternal)
    {
        var external = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = external,
            RegisterNamesOnExternalNamescope = registerExternal,
        });
        var abandoned = StartPendingRoot(writer);
        writer.Clear();
        var expected = new object();
        external.RegisterName(RequestedName, expected);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(FixupRoot)));
        writer.WriteEndObject();
        await Assert.That(abandoned.Value).IsSameReferenceAs(expected);
    }

    /// <summary>Creates a root whose reference is unresolved when its graph is abandoned.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <returns>The captured incomplete root.</returns>
    private static FixupRoot StartPendingRoot(XamlObjectWriter writer)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(FixupRoot));
        var referenceType = writer.SchemaContext.GetXamlType(typeof(Reference));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(nameof(FixupRoot));
        writer.WriteEndMember();
        var root = (FixupRoot)writer.RootNameScope.FindName(nameof(FixupRoot))!;
        writer.WriteStartMember(rootType.GetMember(nameof(FixupRoot.Value)));
        writer.WriteStartObject(referenceType);
        writer.WriteStartMember(referenceType.GetMember(nameof(Reference.Name)));
        writer.WriteValue(RequestedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        return root;
    }

    /// <summary>Starts an independent graph registering the previously requested name.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void WriteNamedRoot(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(FixupRoot)));
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(RequestedName);
        writer.WriteEndMember();
    }

    /// <summary>Provides an ordinary incomplete root with a pending property assignment.</summary>
    public sealed class FixupRoot
    {
        /// <summary>Gets or sets the property assigned by a retained reference.</summary>
        public object? Value { get; set; }
    }
}
