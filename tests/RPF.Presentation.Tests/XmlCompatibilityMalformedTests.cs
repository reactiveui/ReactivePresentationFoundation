// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks malformed compatibility directives and nested scope handling against WPF.</summary>
public sealed class XmlCompatibilityMalformedTests
{
    /// <summary>The namespace declarations shared by the fixtures.</summary>
    private const string Declarations = "xmlns:mc='http://schemas.openxmlformats.org/markup-compatibility/2006' xmlns:u='urn:unknown' xmlns:k='urn:known'";

    /// <summary>Malformed declarations and non-ignorable process or preserve namespaces are rejected.</summary>
    /// <param name="directive">The malformed directive.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("mc:Ignorable='missing'")]
    [Arguments("mc:MustUnderstand='missing'")]
    [Arguments("mc:ProcessContent='missing:item'")]
    [Arguments("mc:PreserveElements='missing:item'")]
    [Arguments("mc:PreserveAttributes='missing:item'")]
    [Arguments("mc:Ignorable='u' mc:ProcessContent='u:item:extra'")]
    [Arguments("mc:ProcessContent='u:item'")]
    [Arguments("mc:PreserveElements='u:item'")]
    [Arguments("mc:PreserveAttributes='u:item'")]
    public async Task InvalidDirectiveNamesAreRejected(string directive)
    {
        using var reader = CreateReader($"<root {Declarations} {directive}/>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>Processing and preservation require an ignorable declaration on the same element.</summary>
    /// <param name="directive">The child scope directive.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("mc:ProcessContent='u:item'")]
    [Arguments("mc:PreserveElements='u:item'")]
    [Arguments("mc:PreserveAttributes='u:item'")]
    public async Task EnclosingIgnorableDoesNotAuthorizeChildDeclarations(string directive)
    {
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u'><child {directive}/></root>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>Repeating an inherited ignorable declaration permits a child process declaration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalIgnorableAuthorizesChildProcessContent()
    {
        const string content = "<child mc:Ignorable='u' mc:ProcessContent='u:item'><u:item><visible/></u:item></child>";
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u'>{content}</root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,child,visible,/child,/root");
    }

    /// <summary>Wildcard and specific process declarations conflict in either order.</summary>
    /// <param name="patterns">The declaration order.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("u:* u:item")]
    [Arguments("u:item u:*")]
    public async Task ProcessContentRejectsWildcardAndLiteralInEitherOrder(string patterns)
    {
        const string content = "<u:item><first/></u:item><u:other><second/></u:other>";
        using var reader = CreateReader($"<root {Declarations} mc:Ignorable='u' mc:ProcessContent='{patterns}'>{content}</root>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>Choice and fallback validate their placement and attributes.</summary>
    /// <param name="body">The alternate-content body.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<mc:Choice Requires=' '/>")]
    [Arguments("<mc:Choice Requires='k' extra='x'/>")]
    [Arguments("<mc:Choice Requires='u'/><mc:Fallback extra='x'/>")]
    [Arguments("<mc:Choice Requires='u'/><mc:Fallback/><mc:Choice Requires='k'/>")]
    public async Task InvalidAlternateContentIsRejected(string body)
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent>{body}</mc:AlternateContent></root>");
        await Assert.That(() => ReadElements(reader)).Throws<XmlException>();
    }

    /// <summary>A first unknown requirement prevents evaluation of a later unbound prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownRequirementShortCircuitsLaterUnboundPrefix()
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent>" +
            "<mc:Choice Requires='u missing'><bad/></mc:Choice><mc:Fallback><selected/></mc:Fallback></mc:AlternateContent></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,selected,/root");
    }

    /// <summary>Nested alternate-content choices retain their own choice state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedAlternateContentSelectsIndependently()
    {
        using var reader = CreateReader($"<root {Declarations}><mc:AlternateContent><mc:Choice Requires='k'><outer/><mc:AlternateContent>" +
            "<mc:Choice Requires='u'><bad/></mc:Choice><mc:Fallback><inner/></mc:Fallback></mc:AlternateContent></mc:Choice>" +
            "<mc:Fallback><bad/></mc:Fallback></mc:AlternateContent><tail/></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,outer,inner,tail,/root");
    }

    /// <summary>Ignorable scope ends when its declaring element ends.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IgnorableScopeDoesNotLeakToSibling()
    {
        using var reader = CreateReader($"<root {Declarations}><scope mc:Ignorable='u'><u:hidden/></scope><u:visible/></root>");
        await Assert.That(ReadElements(reader)).IsEqualTo("root,scope,/scope,u:visible,/root");
    }

    /// <summary>Creates the internal compatibility reader with a known namespace.</summary>
    /// <param name="markup">The XML fixture.</param>
    /// <returns>The reader under test.</returns>
    private static XmlReader CreateReader(string markup)
    {
        const string typeName = "System.Windows.Markup.XmlCompatibilityReader";
        var type = typeof(DependencyObject).Assembly.GetType(typeName) ?? typeof(XamlReader).Assembly.GetType(typeName, true)!;
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(XmlReader), typeof(IEnumerable<string>)], null)!;
        return (XmlReader)constructor.Invoke([XmlReader.Create(new StringReader(markup)), new[] { "urn:known" }]);
    }

    /// <summary>Collects the names of the visible elements.</summary>
    /// <param name="reader">The reader under test.</param>
    /// <returns>A comma-separated sequence of names.</returns>
    private static string ReadElements(XmlReader reader)
    {
        var names = new List<string>();
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                names.Add(reader.Name);
            }
            else if (reader.NodeType == XmlNodeType.EndElement)
            {
                names.Add($"/{reader.Name}");
            }
        }

        return string.Join(',', names);
    }
}
