// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies canonical XAML text normalization at XML reader boundaries.</summary>
public sealed class XamlTextCompatibilityTests
{
    /// <summary>The fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The name used by the XAML collection content node.</summary>
    private const string ItemsMember = "Items";

    /// <summary>The Japanese ideograph used for East Asian newline handling.</summary>
    private const string EastAsianText = "漢";

    /// <summary>The ideograph following East Asian whitespace in the test cases.</summary>
    private const string EastAsianNextCharacter = "字";

    /// <summary>The first supplementary CJK scalar used in the test cases.</summary>
    private const string SupplementaryEastAsianText = "𠀀";

    /// <summary>The second supplementary CJK scalar used in the test cases.</summary>
    private const string SupplementaryEastAsianNextCharacter = "𠀁";

    /// <summary>The default-mode whitespace result between ordinary Latin characters.</summary>
    private const string CollapsedPair = "one two";

    /// <summary>The preserved whitespace-only value used in property content.</summary>
    private const string PreservedSpaces = "   ";

    /// <summary>The collapsed separator retained between non-suppressed text runs.</summary>
    private const string WordSeparator = " ";

    /// <summary>Collapses tabs and spaces in default-mode text while retaining one word separator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextCollapsesTabsAndSpaces()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">one \t  two</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([CollapsedPair], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Collapses a non-East-Asian line break to a single space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextCollapsesNonEastAsianNewline()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">one\ntwo</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([CollapsedPair], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Collapses a lone newline between East Asian code points to one space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextCollapsesEastAsianSingleNewline()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">{EastAsianText}\n{EastAsianNextCharacter}</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([EastAsianText + WordSeparator + EastAsianNextCharacter], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Keeps one space when an ordinary space precedes the newline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextKeepsSpaceBeforeEastAsianNewline()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">{EastAsianText} \n{EastAsianNextCharacter}</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([EastAsianText + WordSeparator + EastAsianNextCharacter], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Suppresses the canonical two-character run when it starts with a newline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextSuppressesEastAsianNewlineFollowedBySpace()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">{EastAsianText}\n {EastAsianNextCharacter}</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([EastAsianText + EastAsianNextCharacter], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Uses the canonical surrogate calculation when testing supplementary CJK text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTextKeepsSpaceForSupplementaryEastAsianScalars()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">{SupplementaryEastAsianText}\n {SupplementaryEastAsianNextCharacter}</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo([SupplementaryEastAsianText + WordSeparator + SupplementaryEastAsianNextCharacter], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Removes an explicitly referenced carriage return in preserved scalar text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreserveTextRemovesExplicitCarriageReturn()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\" xml:space=\"preserve\">a&#13;b</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo(["ab"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Keeps scalar string spaces and line breaks under the preserve directive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreserveTextKeepsWhitespaceRuns()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\" xml:space=\"preserve\">  alpha \n beta  </t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo(["  alpha \n beta  "], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Ignores a whitespace-only comment-separated chunk once text already exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommentSeparatedWhitespaceOnlyChunkDoesNotCreateSeparator()
    {
        const string markup = $"<t:CompatibilityTextHost xmlns:t=\"{FixtureNamespace}\">one<!--c--> <!--c-->two</t:CompatibilityTextHost>";

        await Assert.That(ReadContentValues(markup, nameof(CompatibilityTextHost.Text)))
            .IsEquivalentTo(["onetwo"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Trims text touching a child marked to trim surrounding whitespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimSurroundingWhitespaceChildTrimsBothTextEdges()
    {
        const string markup = $"<t:ProcessContentHost xmlns:t=\"{FixtureNamespace}\">before   <t:TrimTextBoundaryChild>middle</t:TrimTextBoundaryChild>   after</t:ProcessContentHost>";

        await Assert.That(ReadContentValues(markup, nameof(ProcessContentHost.Children)))
            .IsEquivalentTo(["before", "middle", "after"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Trims only the element boundary while retaining spaces around an ordinary child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryChildKeepsTrailingSpaceBeforeAndLeadingSpaceAfter()
    {
        const string markup = $"<t:ProcessContentHost xmlns:t=\"{FixtureNamespace}\">before   <t:ProcessContentItem />   after</t:ProcessContentHost>";

        await Assert.That(ReadContentValues(markup, nameof(ProcessContentHost.Children)))
            .IsEquivalentTo(["before ", " after"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Retains default-mode whitespace between children of a whitespace-significant collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhitespaceSignificantCollectionKeepsDefaultWhitespaceBetweenChildren()
    {
        const string markup = $"<t:WhitespaceSignificantHost xmlns:t=\"{FixtureNamespace}\"><t:ProcessContentItem />   <t:ProcessContentItem /></t:WhitespaceSignificantHost>";

        await Assert.That(ReadContentValues(markup, nameof(WhitespaceSignificantHost.Children)))
            .IsEquivalentTo([WordSeparator], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Discards whitespace between children of an ordinary collection in default and preserve modes.</summary>
    /// <param name="spaceMode">The XML space mode for the content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("default")]
    [Arguments("preserve")]
    public async Task OrdinaryCollectionDiscardsWhitespaceBetweenChildren(string spaceMode)
    {
        string markup = $"<t:ProcessContentHost xmlns:t=\"{FixtureNamespace}\" xml:space=\"{spaceMode}\"><t:ProcessContentItem />   <t:ProcessContentItem /></t:ProcessContentHost>";

        await Assert.That(ReadContentValues(markup, nameof(ProcessContentHost.Children)))
            .IsEquivalentTo(Array.Empty<string>(), TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Preserves whitespace by itself in a property element before a collection container starts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreserveWhitespaceAloneInPropertyElementStartsCollectionContent()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xml:space="preserve">
            <t:ProcessContentHost.Children>{PreservedSpaces}</t:ProcessContentHost.Children></t:ProcessContentHost>
            """;

        await Assert.That(ReadContentValues(markup, nameof(ProcessContentHost.Children)))
            .IsEquivalentTo([PreservedSpaces], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Reads only values inside the requested content member.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <param name="contentMember">The content property member name.</param>
    /// <returns>The ordered text values in that content member.</returns>
    private static List<string> ReadContentValues(string markup, string contentMember)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        List<string> values = [];
        bool inContent = false;
        Stack<bool> contentScopes = new();
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember)
            {
                contentScopes.Push(inContent);
                inContent = inContent || reader.Member.Name == contentMember || reader.Member.Name == ItemsMember;
            }
            else if (reader.NodeType == XamlNodeType.EndMember)
            {
                inContent = contentScopes.Pop();
            }
            else if (inContent && reader.NodeType == XamlNodeType.Value && reader.Value is string value)
            {
                values.Add(value);
            }
        }

        return values;
    }
}
