// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies nonmergeable ranges, normalization side effects, and public constructor signatures.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Retains the native nonmergeable, semantic hyperlink editing metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkRetainsNativeNonmergeableEditingBehavior()
    {
        var attribute = typeof(Hyperlink).GetCustomAttribute<TextElementEditingBehaviorAttribute>(false);
        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.IsMergeable).IsFalse();
        await Assert.That(attribute.IsTypographicOnly).IsFalse();
        var data = typeof(Hyperlink).GetCustomAttributesData();
        List<CustomAttributeData> behaviors = [];
        foreach (var item in data)
        {
            if (item.AttributeType == typeof(TextElementEditingBehaviorAttribute))
            {
                behaviors.Add(item);
            }
        }

        await Assert.That(behaviors.Count).IsEqualTo(1);
        var behavior = behaviors[0];
        await Assert.That(behavior.ConstructorArguments.Count).IsEqualTo(0);
        await Assert.That(behavior.NamedArguments.Count).IsEqualTo(MiddleOffset);
        await Assert.That(behavior.NamedArguments[0].MemberName).IsEqualTo(nameof(TextElementEditingBehaviorAttribute.IsMergeable));
        await Assert.That(behavior.NamedArguments[1].MemberName).IsEqualTo(nameof(TextElementEditingBehaviorAttribute.IsTypographicOnly));
        await Assert.That((bool)behavior.NamedArguments[0].TypedValue.Value!).IsFalse();
        await Assert.That((bool)behavior.NamedArguments[1].TypedValue.Value!).IsFalse();
    }

    /// <summary>Validates paragraph identity before hyperlink ancestry after both endpoints are normalized.</summary>
    /// <param name="kind">The formatting constructor.</param>
    /// <param name="scenario">The native guard scenario.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeGuardsRetainNativeValidationPrecedenceAndNormalization(
        [Matrix("Span", "Bold", "Italic", "Underline", "Hyperlink")] string kind,
        [Matrix("null-start", "link-interior", "link-cross", "empty-cross")] string scenario)
    {
        var run = new Run("abcd");
        var paragraph = new Paragraph(new Hyperlink(run));
        var second = new Paragraph(new Run("tail"));
        var document = new FlowDocument(paragraph);
        document.Blocks.Add(second);
        TextPointer? start = run.ContentStart.GetPositionAtOffset(1);
        var end = run.ContentStart.GetPositionAtOffset(InteriorEnd)!;
        if (scenario == "empty-cross")
        {
            paragraph.Inlines.Clear();
            second.Inlines.Clear();
            start = paragraph.ContentStart;
            end = second.ContentEnd;
        }
        else if (scenario == "null-start")
        {
            start = null;
        }
        else if (scenario == "link-cross")
        {
            end = second.ContentEnd;
        }

        await AssertRangeGuard(kind, scenario, start, end);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(second.Inlines.Count).IsEqualTo(1);
        await Assert.That(Tree(document)).IsEqualTo(scenario == "empty-cross" ? "D[P[R()],P[R()]]" : "D[P[Hyperlink[R(abcd)]],P[R(tail)]]");
        await VerifyOwnership(document);
    }

    /// <summary>Retains the WPF declaring type, inheritance, parameter identities, and nullable-oblivious contract.</summary>
    /// <param name="owner">The constructor owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    [Arguments(typeof(Hyperlink))]
    public async Task RangeConstructorMetadataMatchesNativeContract(Type owner)
    {
        var constructor = owner.GetConstructor([typeof(TextPointer), typeof(TextPointer)]);
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.DeclaringType).IsEqualTo(owner);
        await Assert.That(constructor.IsPublic).IsTrue();
        await Assert.That(constructor.IsStatic).IsFalse();
        await Assert.That(owner.BaseType).IsEqualTo(owner == typeof(Span) ? typeof(Inline) : typeof(Span));
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(MiddleOffset);
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            await Assert.That(parameter.Name).IsEqualTo(index == 0 ? "start" : "end");
            await Assert.That(parameter.ParameterType).IsEqualTo(typeof(TextPointer));
            await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(parameter.IsOptional).IsFalse();
            await Assert.That(parameter.HasDefaultValue).IsFalse();
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
            var nullability = new NullabilityInfoContext().Create(parameter);
            await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Checks exact native exception identity, parameter name and message.</summary>
    /// <param name="kind">The formatting constructor.</param>
    /// <param name="scenario">The native guard case.</param>
    /// <param name="start">The first position.</param>
    /// <param name="end">The last position.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRangeGuard(string kind, string scenario, TextPointer? start, TextPointer end)
    {
        if (scenario == "null-start")
        {
            var failure = await Assert.That(() => Make(kind, start!, end)).Throws<ArgumentNullException>();
            await Assert.That(failure!.ParamName).IsEqualTo("start");
        }
        else if (scenario == "link-interior")
        {
            var failure = await Assert.That(() => Make(kind, start!, end)).Throws<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo("Cannot split 'Hyperlink' element at this position.");
        }
        else
        {
            var failure = await Assert.That(() => Make(kind, start!, end)).Throws<ArgumentException>();
            await Assert.That(failure!.GetType()).IsEqualTo(typeof(ArgumentException));
            await Assert.That(failure.ParamName).IsNull();
            await Assert.That(failure.Message).IsEqualTo("'start' and 'end' TextPointers are not in the same Paragraph.");
        }
    }
}
