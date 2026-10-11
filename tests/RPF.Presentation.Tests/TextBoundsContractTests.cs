// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained formatter bounds data without exposing public construction.</summary>
public sealed class TextBoundsContractTests
{
    /// <summary>A source index after the end position.</summary>
    private const int StartIndex = 7;

    /// <summary>An end position before the start.</summary>
    private const int EndIndex = 2;

    /// <summary>The unvalidated reversed span length.</summary>
    private const int NegativeLength = -5;

    /// <summary>An unrecognized direction retained by the carrier.</summary>
    private const FlowDirection UnrecognizedDirection = (FlowDirection)37;

    /// <summary>The retained rectangle.</summary>
    private static readonly Rect BoundsRectangle = new(1, 2, 3, 4);

    /// <summary>Bounds retain the actual run and mutable list supplied by the formatter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsRunAndListWithoutWrapping()
    {
        TextRun run = new TextEndOfSegment(1);
        TextRunBounds runBounds = CreateRun(BoundsRectangle, 0, 1, run);
        List<TextRunBounds> runs = [runBounds];
        TextBounds bounds = CreateBounds(BoundsRectangle, FlowDirection.RightToLeft, runs);
        await Assert.That(runBounds.TextRun).IsSameReferenceAs(run);
        await Assert.That(runBounds.Rectangle).IsEqualTo(BoundsRectangle);
        await Assert.That(bounds.TextRunBounds).IsSameReferenceAs(runs);
        await Assert.That(bounds.Rectangle).IsEqualTo(BoundsRectangle);
        await Assert.That(bounds.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        bounds.TextRunBounds.Clear();
        await Assert.That(runs.Count).IsEqualTo(0);
        runs.Add(runBounds);
        await Assert.That(bounds.TextRunBounds[0]).IsSameReferenceAs(runBounds);
    }

    /// <summary>Source spans are stored with unchecked subtraction and no normalization.</summary>
    /// <param name="start">The unvalidated start index.</param>
    /// <param name="end">The unvalidated end index.</param>
    /// <param name="length">The expected wrapped difference.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(StartIndex, EndIndex, NegativeLength)]
    [Arguments(int.MinValue, int.MaxValue, -1)]
    public async Task PreservesUnvalidatedSpanArithmetic(int start, int end, int length)
    {
        TextRunBounds bounds = CreateRun(Rect.Empty, start, end, null);
        await Assert.That(bounds.TextSourceCharacterIndex).IsEqualTo(start);
        await Assert.That(bounds.Length).IsEqualTo(length);
        await Assert.That(bounds.Rectangle).IsEqualTo(Rect.Empty);
        await Assert.That(bounds.TextRun).IsNull();
    }

    /// <summary>Internal construction does not reject null lists or arbitrary direction values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesNullAndUnknownDirection()
    {
        TextBounds bounds = CreateBounds(Rect.Empty, UnrecognizedDirection, null);
        await Assert.That(bounds.TextRunBounds).IsNull();
        await Assert.That(bounds.FlowDirection).IsEqualTo(UnrecognizedDirection);
        await Assert.That(bounds.Rectangle).IsEqualTo(Rect.Empty);
    }

    /// <summary>Only canonical sealed result types and ordinary explicit getters are public.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConstructionAndGetterMetadataMatchWpf()
    {
        foreach (Type type in new[] { typeof(TextBounds), typeof(TextRunBounds) })
        {
            await Assert.That(type.IsSealed).IsTrue();
            await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                await Assert.That(property.SetMethod).IsNull();
                await Assert.That(property.GetMethod!.IsVirtual).IsFalse();
                await Assert.That(property.GetMethod.GetCustomAttribute<CompilerGeneratedAttribute>()).IsNull();
            }
        }
    }

    /// <summary>Invokes the canonical internal run-bounds constructor.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="start">The start index.</param>
    /// <param name="end">The end index.</param>
    /// <param name="run">The retained run.</param>
    /// <returns>The constructed carrier.</returns>
    private static TextRunBounds CreateRun(Rect rectangle, int start, int end, TextRun? run) =>
        (TextRunBounds)typeof(TextRunBounds).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0].Invoke([rectangle, start, end, run]);

    /// <summary>Invokes the canonical internal text-bounds constructor.</summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="runs">The retained list.</param>
    /// <returns>The constructed carrier.</returns>
    private static TextBounds CreateBounds(Rect rectangle, FlowDirection direction, IList<TextRunBounds>? runs) =>
        (TextBounds)typeof(TextBounds).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0].Invoke([rectangle, direction, runs]);
}
