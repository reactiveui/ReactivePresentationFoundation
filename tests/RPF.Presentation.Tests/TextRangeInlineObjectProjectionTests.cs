// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native WPF text extraction for embedded inline objects.</summary>
[NotInParallel]
public sealed class TextRangeInlineObjectProjectionTests
{
    /// <summary>The nested span scenario.</summary>
    private const string Nested = "nested";

    /// <summary>Reads both paragraph and document ranges containing inline UI containers.</summary>
    /// <param name="layout">The inline arrangement.</param>
    /// <param name="expected">The native paragraph text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("occupied", "A B")]
    [Arguments("empty", "AB")]
    [Arguments("multiple", "A  B")]
    [Arguments("mixed", "A  B")]
    [Arguments(Nested, "A  B")]
    [Arguments("literal", "A\uFFFC B\uFFFC")]
    public async Task InlineObjectsProjectToText(string layout, string expected)
    {
        var actual = await OnSta(() => ReadText(layout));
        await Assert.That(actual.Paragraph).IsEqualTo(expected);
        await Assert.That(actual.Document).IsEqualTo($"{expected}\r\n");
    }

    /// <summary>Builds an inline arrangement and reads its full paragraph and document ranges.</summary>
    /// <param name="layout">The inline arrangement.</param>
    /// <returns>The extracted paragraph and document text.</returns>
    private static (string Paragraph, string Document) ReadText(string layout)
    {
        var paragraph = new Paragraph();
        var document = new FlowDocument(paragraph);
        Inline[] inlines = layout switch
        {
            "occupied" => [new Run("A"), new InlineUIContainer(new Button()), new Run("B")],
            "empty" => [new Run("A"), new InlineUIContainer(), new Run("B")],
            "multiple" => [new Run("A"), new InlineUIContainer(new Button()), new InlineUIContainer(new Button()), new Run("B")],
            "mixed" => [new Run("A"), new InlineUIContainer(new Button()), new InlineUIContainer(), new InlineUIContainer(new Button()), new Run("B")],
            Nested => [new Run("A"), CreateNestedSpan(), new Run("B")],
            "literal" => [new Run("A\uFFFC"), new InlineUIContainer(new Button()), new Run("B\uFFFC")],
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
        foreach (Inline inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        return (new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text,
            new TextRange(document.ContentStart, document.ContentEnd).Text);
    }

    /// <summary>Creates a span with occupied and empty containers.</summary>
    /// <returns>The nested inline structure.</returns>
    private static Span CreateNestedSpan()
    {
        var span = new Span();
        span.Inlines.Add(new InlineUIContainer(new Button()));
        span.Inlines.Add(new InlineUIContainer());
        span.Inlines.Add(new InlineUIContainer(new Button()));
        return span;
    }

    /// <summary>Runs document operations on an STA thread when available.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The operation result.</returns>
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
