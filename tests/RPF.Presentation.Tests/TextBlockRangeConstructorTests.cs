// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native WPF range-constructor normalization and connected inline ownership.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Wraps normalized content at the common owner without losing existing inline identities.</summary>
    /// <param name="kind">The formatting constructor.</param>
    /// <param name="scenario">The native oracle range.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeConstructorsPreserveNativeNormalizedTree(
        [Matrix("Span", "Bold", "Italic", "Underline", "Hyperlink")] string kind,
        [Matrix("whole", "middle", "empty", "edges", "nested", "link", "empty-doc")] string scenario)
    {
        var fixture = CreateFixture();
        var (start, end) = SelectRange(fixture, scenario);
        var wrapper = Make(kind, start, end);
        await Assert.That(Tree(fixture.Document)).IsEqualTo(ExpectedTree(kind, scenario));
        await Assert.That(wrapper.Parent).IsNotNull();
        var expectedText = scenario switch
        {
            "empty-doc" => "\r\n",
            "link" => "abcd\r\nijkl\r\n",
            _ => "abcdefgh\r\nijkl\r\n",
        };
        await Assert.That(new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text).IsEqualTo(expectedText);
        await VerifyOwnership(fixture.Document);
    }

    /// <summary>Validates argument pairs in WPF order before changing existing content.</summary>
    /// <param name="kind">The formatting constructor.</param>
    /// <param name="scenario">The invalid range.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeConstructorsUseNativeValidationOrderAndMessages(
        [Matrix("Span", "Bold", "Italic", "Underline", "Hyperlink")] string kind,
        [Matrix("nulls", "null-end", "different", "reverse", "cross", "block-edges")] string scenario)
    {
        var fixture = CreateFixture();
        var (start, end) = SelectInvalidRange(fixture, scenario);
        if (scenario is "nulls" or "null-end")
        {
            var failure = await Assert.That(() => Make(kind, start!, end!)).Throws<ArgumentNullException>();
            await Assert.That(failure!.ParamName).IsEqualTo(scenario == "nulls" ? "start" : "end");
        }
        else
        {
            var failure = await Assert.That(() => Make(kind, start!, end!)).Throws<ArgumentException>();
            await Assert.That(failure!.GetType()).IsEqualTo(typeof(ArgumentException));
            await Assert.That(failure.ParamName).IsNull();
            await Assert.That(failure.Message).IsEqualTo(ExpectedError(scenario));
        }

        await Assert.That(Tree(fixture.Document)).IsEqualTo("D[P[Bold[R(abcd)],R(efgh)],P[R(ijkl)]]");
    }

    /// <summary>Constructs the requested public range overload without runtime reflection.</summary>
    /// <param name="kind">The constructor selector.</param>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last position.</param>
    /// <returns>The attached formatting element.</returns>
    private static Span Make(string kind, TextPointer start, TextPointer end) => kind switch
    {
        "Bold" => new Bold(start, end),
        "Italic" => new Italic(start, end),
        "Underline" => new Underline(start, end),
        "Hyperlink" => new Hyperlink(start, end),
        _ => new Span(start, end),
    };

    /// <summary>Gets the native oracle's exact expected tree.</summary>
    /// <param name="kind">The formatting element name.</param>
    /// <param name="scenario">The range selector.</param>
    /// <returns>The expected structure.</returns>
    private static string ExpectedTree(string kind, string scenario) => scenario switch
    {
        "whole" => $"D[P[{kind}[Bold[R(abcd)]],R(efgh)],P[R(ijkl)]]",
        "middle" => $"D[P[Bold[R(a),{kind}[R(bc)],R(d)],R(efgh)],P[R(ijkl)]]",
        "empty" => $"D[P[Bold[R(ab),{kind}[],R(cd)],R(efgh)],P[R(ijkl)]]",
        "edges" => $"D[P[Bold[{kind}[R(abcd)]],R(efgh)],P[R(ijkl)]]",
        "nested" => $"D[P[Bold[R(a)],{kind}[Bold[R(bcd)],R(ef)],R(gh)],P[R(ijkl)]]",
        "link" => kind == "Hyperlink" ? "D[P[Hyperlink[R(),R(abcd)],R()],P[R(ijkl)]]" : $"D[P[{kind}[R(),Hyperlink[R(abcd)]],R()],P[R(ijkl)]]",
        _ => $"D[P[{kind}[],R()]]",
    };

    /// <summary>Gets the native WPF argument error text.</summary>
    /// <param name="scenario">The invalid range selector.</param>
    /// <returns>The exact message.</returns>
    private static string ExpectedError(string scenario) => scenario switch
    {
        "different" => "'start' and 'end' TextPointers are not in the same document.",
        "reverse" => "'start' not expected after 'end'.",
        _ => "'start' and 'end' TextPointers are not in the same Paragraph.",
    };
}
