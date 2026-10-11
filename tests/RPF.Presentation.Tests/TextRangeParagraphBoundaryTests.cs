// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks paragraph terminators against native WPF endpoint normalization.</summary>
public sealed class TextRangeParagraphBoundaryTests
{
    /// <summary>Extracts text across paragraph and section boundaries.</summary>
    /// <param name="layout">The document structure.</param>
    /// <param name="start">The starting endpoint.</param>
    /// <param name="end">The ending endpoint.</param>
    /// <param name="expected">The native WPF text.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("single", "A.CE", "A.EE", "\r\n")]
    [Arguments("two", "D.S", "A.EE", "A")]
    [Arguments("two", "D.S", "B.CS", "A\r\n")]
    [Arguments("two", "A.CE", "A.EE", "")]
    [Arguments("two", "A.CE", "B.CS", "\r\n")]
    [Arguments("two", "A.EE", "B.CS", "")]
    [Arguments("two", "A.CE", "D.E", "\r\nB\r\n")]
    [Arguments("section-single", "D.S", "A.EE", "A")]
    [Arguments("section-single", "A.CE", "A.EE", "")]
    [Arguments("section-single", "A.EE", "S.EE", "\r\n")]
    [Arguments("section-two", "D.S", "S.CE", "A\r\nB")]
    [Arguments("section-two", "B.CE", "B.EE", "")]
    [Arguments("section-two", "B.EE", "D.E", "\r\n")]
    [Arguments("adjacent-sections", "D.S", "S.EE", "A")]
    [Arguments("adjacent-sections", "D.S", "T.CS", "A\r\n")]
    [Arguments("adjacent-sections", "A.EE", "S.EE", "")]
    [Arguments("adjacent-sections", "A.EE", "T.CS", "\r\n")]
    [Arguments("adjacent-sections", "S.EE", "B.CS", "")]
    [Arguments("adjacent-sections", "D.S", "D.E", "A\r\nB\r\n")]
    [Arguments("nested-section", "D.S", "T.EE", "A")]
    [Arguments("nested-section", "A.EE", "T.EE", "")]
    [Arguments("nested-section", "A.EE", "B.CS", "\r\n")]
    [Arguments("nested-section", "T.EE", "B.CS", "")]
    [Arguments("nested-section", "B.EE", "S.EE", "\r\n")]
    [Arguments("empty-first", "D.S", "A.EE", "")]
    [Arguments("empty-first", "D.S", "B.CS", "\r\n")]
    [Arguments("empty-first", "A.EE", "B.CS", "")]
    public async Task ParagraphTerminatorsFollowNormalizedEndpoints(string layout, string start, string end, string expected)
    {
        string actual = await OnSta(() => ExtractText(layout, start, end));
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Empty sections do not add text when normalization starts after a paragraph.</summary>
    /// <param name="placement">The empty section's position among the paragraphs.</param>
    /// <param name="includeSecondText">Whether the end includes paragraph B's text.</param>
    /// <param name="expected">The native WPF text.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("between", true, "B")]
    [Arguments("between", false, "")]
    [Arguments("before", true, "B")]
    [Arguments("before", false, "")]
    [Arguments("after", true, "B")]
    [Arguments("after", false, "")]
    public async Task EmptySectionDoesNotIntroduceParagraphTerminator(string placement, bool includeSecondText, string expected)
    {
        string actual = await OnSta(() =>
        {
            var document = new FlowDocument();
            var first = new Paragraph(new Run("A"));
            var second = new Paragraph(new Run("B"));
            var empty = new Section();
            if (placement == "before")
            {
                document.Blocks.Add(empty);
            }

            document.Blocks.Add(first);
            if (placement == "between")
            {
                document.Blocks.Add(empty);
            }

            document.Blocks.Add(second);
            if (placement == "after")
            {
                document.Blocks.Add(empty);
            }

            TextPointer end = includeSecondText ? second.ContentEnd : second.ContentStart;
            return new TextRange(first.ElementEnd, end).Text;
        });
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Builds the selected native oracle scenario and reads its range.</summary>
    /// <param name="layout">The document structure.</param>
    /// <param name="start">The starting endpoint.</param>
    /// <param name="end">The ending endpoint.</param>
    /// <returns>The extracted text.</returns>
    private static string ExtractText(string layout, string start, string end)
    {
        var document = new FlowDocument();
        var first = new Paragraph(new Run("A"));
        var second = new Paragraph(new Run("B"));
        var outer = new Section();
        var inner = new Section();
        if (layout is "single" or "two" or "empty-first")
        {
            if (layout == "empty-first")
            {
                first.Inlines.Clear();
            }

            document.Blocks.Add(first);
            if (layout != "single")
            {
                document.Blocks.Add(second);
            }
        }
        else
        {
            if (layout == "nested-section")
            {
                inner.Blocks.Add(first);
                outer.Blocks.Add(inner);
                outer.Blocks.Add(second);
            }
            else
            {
                outer.Blocks.Add(first);
                if (layout == "section-two")
                {
                    outer.Blocks.Add(second);
                }
            }

            document.Blocks.Add(outer);
            if (layout == "adjacent-sections")
            {
                inner.Blocks.Add(second);
                document.Blocks.Add(inner);
            }
        }

        TextPointer Endpoint(string name) => ResolveEndpoint(document, first, second, outer, inner, name);
        return new TextRange(Endpoint(start), Endpoint(end)).Text;
    }

    /// <summary>Resolves a named endpoint from the native oracle matrix.</summary>
    /// <param name="document">The document.</param>
    /// <param name="first">Paragraph A.</param>
    /// <param name="second">Paragraph B.</param>
    /// <param name="outer">Section S.</param>
    /// <param name="inner">Section T.</param>
    /// <param name="name">The endpoint name.</param>
    /// <returns>The document pointer.</returns>
    private static TextPointer ResolveEndpoint(FlowDocument document, Paragraph first, Paragraph second, Section outer, Section inner, string name)
    {
        if (name == "D.S")
        {
            return document.ContentStart;
        }

        if (name == "D.E")
        {
            return document.ContentEnd;
        }

        TextElement element = name[0] switch
        {
            'A' => first,
            'B' => second,
            'S' => outer,
            'T' => inner,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        const int EndpointKindOffset = 2;
        return name[EndpointKindOffset..] switch
        {
            "CS" => element.ContentStart,
            "CE" => element.ContentEnd,
            "ES" => element.ElementStart,
            "EE" => element.ElementEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
    }

    /// <summary>Executes document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
