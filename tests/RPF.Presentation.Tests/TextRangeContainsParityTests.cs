// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks containment against native WPF .NET 10 and .NET 11 snapshots.</summary>
[NotInParallel]
public sealed class TextRangeContainsParityTests
{
    /// <summary>The parameter name exposed by native WPF.</summary>
    private const string PointerParameterName = "textPointer";

    /// <summary>The nested span document layout identifier.</summary>
    private const string NestedLayout = "nested";

    /// <summary>Verifies the native public instance method and parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainsHasNativePublicShape()
    {
        var method = typeof(TextRange).GetMethod("Contains", BindingFlags.Public | BindingFlags.Instance, [typeof(TextPointer)]);
        await Assert.That(method).IsNotNull();
        await Assert.That(method!.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(method.IsVirtual).IsFalse();
        await Assert.That(method.GetParameters()[0].Name).IsEqualTo(PointerParameterName);
    }

    /// <summary>Verifies null and foreign-document pointer argument guards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainsValidatesPointerDocument()
    {
        var document = CreateDocument(NestedLayout);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        var missing = CaptureArgument(() => range.Contains(null!));
        await Assert.That(missing.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(missing.ParamName).IsEqualTo(PointerParameterName);
        var foreign = CaptureArgument(() => range.Contains(CreateDocument(NestedLayout).ContentStart));
        await Assert.That(foreign.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(foreign.ParamName).IsEqualTo(PointerParameterName);
    }

    /// <summary>Rejects a retained pointer after its element is removed from another document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainsRejectsRemovedForeignElementPointer()
    {
        var run = new Run("ab");
        var source = new FlowDocument(new Paragraph(run));
        var pointer = run.ContentStart;
        var removedFromSource = ((Paragraph)source.Blocks.FirstBlock!).Inlines.Remove(run);
        await Assert.That(removedFromSource).IsTrue();
        await Assert.That(run.Parent).IsNull();
        var document = CreateDocument(NestedLayout);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        var removed = CaptureArgument(() => range.Contains(pointer));
        await Assert.That(removed.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(removed.ParamName).IsEqualTo(PointerParameterName);
    }

    /// <summary>Checks every raw symbol position with both query gravities.</summary>
    /// <param name="layout">The native document layout.</param>
    /// <param name="first">The raw range start.</param>
    /// <param name="last">The raw range end.</param>
    /// <param name="expected">The native containment bitmap.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(NestedLayout, 0, 8, "111111111")]
    [Arguments(NestedLayout, 0, 0, "111100000")]
    [Arguments(NestedLayout, 8, 8, "000001111")]
    [Arguments(NestedLayout, 2, 3, "111100000")]
    [Arguments(NestedLayout, 3, 3, "111100000")]
    [Arguments(NestedLayout, 3, 4, "111110000")]
    [Arguments(NestedLayout, 4, 5, "000011111")]
    [Arguments(NestedLayout, 5, 5, "000001111")]
    [Arguments("hyperlink", 1, 1, "111100000")]
    [Arguments("hyperlink", 7, 7, "000001111")]
    [Arguments("unicode", 0, 8, "111111111")]
    [Arguments("unicode", 0, 0, "111000000")]
    [Arguments("unicode", 8, 8, "000000111")]
    [Arguments("unicode", 2, 3, "111100000")]
    [Arguments("unicode", 3, 3, "000100000")]
    [Arguments("unicode", 3, 4, "000100000")]
    [Arguments("unicode", 4, 5, "000001000")]
    [Arguments("unicode", 5, 5, "000001000")]
    [Arguments("two", 0, 10, "11111111111")]
    [Arguments("two", 0, 0, "11100000000")]
    [Arguments("two", 10, 10, "00000000111")]
    [Arguments("two", 2, 3, "11111100000")]
    [Arguments("two", 3, 3, "00011100000")]
    [Arguments("two", 3, 4, "00011100000")]
    [Arguments("two", 4, 5, "00011100000")]
    [Arguments("two", 5, 5, "00000111000")]
    [Arguments("empty-section", 0, 2, "111")]
    [Arguments("empty-section", 0, 0, "100")]
    [Arguments("empty-section", 2, 2, "001")]
    public async Task ContainsMatchesNativeSymbolMatrix(string layout, int first, int last, string expected)
    {
        var document = CreateDocument(layout);
        var start = document.ContentStart.GetPositionAtOffset(first, LogicalDirection.Forward)!;
        var end = document.ContentStart.GetPositionAtOffset(last, LogicalDirection.Forward)!;
        var range = new TextRange(start, end);
        foreach (var direction in new[] { LogicalDirection.Backward, LogicalDirection.Forward })
        {
            for (int offset = 0; offset < expected.Length; offset++)
            {
                var pointer = document.ContentStart.GetPositionAtOffset(offset, direction)!;
                await Assert.That(range.Contains(pointer)).IsEqualTo(expected[offset] == '1');
            }
        }
    }

    /// <summary>Creates one of the native document layouts.</summary>
    /// <param name="layout">The layout identifier.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument(string layout) => layout switch
    {
        NestedLayout => new(new Paragraph(new Span(new Run("ab")))),
        "hyperlink" => new(new Paragraph(new Hyperlink(new Run("ab")))),
        "unicode" => new(new Paragraph(new Run("A\uD83D\uDE00B"))),
        "two" => new(new Paragraph(new Run("A"))) { Blocks = { new Paragraph(new Run("B")) } },
        _ => new(new Section()),
    };

    /// <summary>Captures the argument validation exception.</summary>
    /// <param name="action">The action that should reject its argument.</param>
    /// <returns>The captured exception.</returns>
    private static ArgumentException CaptureArgument(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected an argument exception.");
    }
}
