// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies markup compatibility ProcessContent behavior in the XML XAML reader.</summary>
public sealed class XamlProcessContentTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The test fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>A wrapper in the ignorable namespace.</summary>
    private const string WrapperNamespace = "urn:rpf:process-content";

    /// <summary>The name of the retained child in named-wrapper tests.</summary>
    private const string KeptName = "kept";

    /// <summary>The number of children retained by two-wrapper tests.</summary>
    private const int ExpectedTwoChildren = 2;

    /// <summary>The number of values in the mixed text and object test.</summary>
    private const int ExpectedMixedChildren = 3;

    /// <summary>The position of the trailing text in the mixed content test.</summary>
    private const int TrailingTextIndex = 2;

    /// <summary>Processes the named ignorable wrapper and constructs its supported children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedWrapperPreservesChildrenAndDropsItsElement()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <u:Wrap><t:ProcessContentItem Name="kept" /></u:Wrap>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(KeptName);
    }

    /// <summary>An ignorable wrapper without a ProcessContent declaration still drops its subtree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryIgnorableSubtreeIsDropped()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}" mc:Ignorable="u">
              <u:Wrap><t:ProcessContentItem Name="dropped" /></u:Wrap>
              <t:ProcessContentItem Name="kept" />
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(KeptName);
    }

    /// <summary>A named ProcessContent entry applies only to its exact local element name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmatchedIgnorableWrapperIsDropped()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <u:Other><t:ProcessContentItem Name="dropped" /></u:Other>
              <u:Wrap><t:ProcessContentItem Name="kept" /></u:Wrap>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(KeptName);
    }

    /// <summary>A wildcard ProcessContent entry unwraps every element in its ignorable namespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WildcardPreservesChildrenOfEveryWrapperName()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:*">
              <u:Wrap><t:ProcessContentItem Name="first" /></u:Wrap>
              <u:Other><t:ProcessContentItem Name="second" /></u:Other>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(ExpectedTwoChildren);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("first");
        await Assert.That(((ProcessContentItem)result.Children[1]).Name).IsEqualTo("second");
    }

    /// <summary>Nested wrappers unwrap recursively and preserve significant text between objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedWrappersPreserveObjectsAndText()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:*">
              <u:Outer>before<u:Inner><t:ProcessContentItem Name="inside" /></u:Inner>after</u:Outer>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(ExpectedMixedChildren);
        await Assert.That(result.Children[0]).IsEqualTo("before");
        await Assert.That(((ProcessContentItem)result.Children[1]).Name).IsEqualTo("inside");
        await Assert.That(result.Children[TrailingTextIndex]).IsEqualTo("after");
    }

    /// <summary>Namespace declarations on the ignored wrapper remain available to its parsed children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapperNamespaceDeclarationsRemainUsableByChildren()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <u:Wrap xmlns:item="{FixtureNamespace}"><item:ProcessContentItem Name="declared-inside" /></u:Wrap>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("declared-inside");
    }

    /// <summary>Aliases bound to the same namespace URI share the declared ProcessContent behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamespaceAliasesResolveToTheSameProcessContentSet()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}" xmlns:alias="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <alias:Wrap><t:ProcessContentItem Name="alias" /></alias:Wrap>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("alias");
    }

    /// <summary>A local ProcessContent set shadows the inherited set only in its lexical scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalProcessContentSetShadowsParentWithoutLeakingToSibling()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <t:ProcessContentHost xmlns:alias="{WrapperNamespace}"
                                    mc:Ignorable="alias" mc:ProcessContent="alias:Other">
                <alias:Wrap><t:ProcessContentItem Name="shadowed-and-dropped" /></alias:Wrap>
                <alias:Other><t:ProcessContentItem Name="local-set" /></alias:Other>
              </t:ProcessContentHost>
              <u:Wrap><t:ProcessContentItem Name="parent-sibling" /></u:Wrap>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(ExpectedTwoChildren);
        ProcessContentHost nested = (ProcessContentHost)result.Children[0];
        await Assert.That(nested.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)nested.Children[0]).Name).IsEqualTo("local-set");
        await Assert.That(((ProcessContentItem)result.Children[1]).Name).IsEqualTo("parent-sibling");
    }

    /// <summary>Compatibility directives on a nested element do not alter a later sibling's behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessContentScopeDoesNotLeakToSibling()
    {
        const string localNamespace = "urn:rpf:process-content:local";
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}" xmlns:v="{localNamespace}"
                                  mc:Ignorable="u v" mc:ProcessContent="u:Wrap">
              <t:ProcessContentHost xmlns:mc="{CompatibilityNamespace}" mc:Ignorable="v" mc:ProcessContent="v:Other">
                <v:Other><t:ProcessContentItem Name="nested" /></v:Other>
              </t:ProcessContentHost>
              <u:Wrap><t:ProcessContentItem Name="sibling" /></u:Wrap>
              <v:Other><t:ProcessContentItem Name="sibling-dropped" /></v:Other>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(ExpectedTwoChildren);
        await Assert.That(((ProcessContentItem)((ProcessContentHost)result.Children[0]).Children[0]).Name).IsEqualTo("nested");
        await Assert.That(((ProcessContentItem)result.Children[1]).Name).IsEqualTo("sibling");
    }

    /// <summary>Malformed qualified names and undeclared prefixes are rejected while draining the reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidProcessContentQualifiedNamesAreRejected()
    {
        foreach (string declaration in (string[])["u:", "missing:Wrap", ":Wrap", "u:Wrap:Extra", "u:9invalid", "u"])
        {
            string markup = $"""
                <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                      xmlns:mc="{CompatibilityNamespace}" xmlns:u="{WrapperNamespace}"
                                      mc:Ignorable="u" mc:ProcessContent="{declaration}" />
                """;
            await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
        }
    }

    /// <summary>Duplicate names, duplicate wildcards, and mixed wildcard/name entries are rejected in either order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateAndMixedProcessContentEntriesAreRejected()
    {
        foreach (string declaration in (string[])["u:Wrap u:Wrap", "u:* u:*", "u:* u:Wrap", "u:Wrap u:*"])
        {
            string markup = $"""
                <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                      xmlns:mc="{CompatibilityNamespace}" xmlns:u="{WrapperNamespace}"
                                      mc:Ignorable="u" mc:ProcessContent="{declaration}" />
                """;
            await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
        }
    }

    /// <summary>A namespace used by ProcessContent must also be ignorable in the same element scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessContentNamespaceMustBeIgnorableInTheSameScope()
    {
        string[] markupCases =
        [
            $"""
                <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                      xmlns:u="{WrapperNamespace}" mc:ProcessContent="u:Wrap" />
                """,
            $"""
                <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{WrapperNamespace}" mc:Ignorable="u">
                  <t:ProcessContentHost mc:ProcessContent="u:Wrap" />
                </t:ProcessContentHost>
                """,
        ];
        foreach (string markup in markupCases)
        {
            await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
        }
    }

    /// <summary>Skipping compatibility processing exposes the unknown wrapper object and its directive members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipXmlCompatibilityProcessingExposesWrapperAndDirectives()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <u:Wrap><t:ProcessContentItem Name="child" /></u:Wrap>
            </t:ProcessContentHost>
            """;
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        List<string> objectTypes = [];
        List<string> directives = [];
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                objectTypes.Add(reader.Type.Name);
            }
            else if (reader.NodeType == XamlNodeType.StartMember && reader.Member.IsDirective)
            {
                directives.Add(reader.Member.Name);
            }
        }

        await Assert.That(objectTypes).Contains("Wrap");
        await Assert.That(objectTypes).Contains(nameof(ProcessContentItem));
        await Assert.That(directives).Contains("Ignorable");
        await Assert.That(directives).Contains("ProcessContent");
    }

    /// <summary>An empty transparent wrapper does not suppress the closing tag of a later sibling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyWrapperLeavesFollowingSiblingIntact()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}" mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <u:Wrap />
              <t:ProcessContentItem Name="after-empty" />
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("after-empty");
    }

    /// <summary>Declaring a supported namespace ignorable satisfies validation without hiding its elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportedNamespaceDeclarationRemainsSupported()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  mc:Ignorable="t" mc:ProcessContent="t:ProcessContentItem">
              <t:ProcessContentItem Name="supported" />
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("supported");
    }

    /// <summary>An empty declaration requires no ignorable namespaces and changes no element processing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyDeclarationRequiresNoIgnorableNamespace()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" mc:ProcessContent="">
              <t:ProcessContentItem Name="empty-rule" />
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("empty-rule");
    }

    /// <summary>Loads a markup document through both the XML reader and XAML object writer.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The constructed host.</returns>
    private static ProcessContentHost ReadHost(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        return writer.Result as ProcessContentHost
            ?? throw new InvalidOperationException("The XAML object writer did not produce a process-content host.");
    }

    /// <summary>Reads all nodes so deferred compatibility errors are observed.</summary>
    /// <param name="markup">The XML XAML source.</param>
    private static void DrainReader(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }
    }
}
