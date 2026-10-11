// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native font-size attached accessors and the shared dependency-property range.</summary>
public sealed class TextElementFontSizeAccessorTests
{
    /// <summary>The native accessor's target parameter name.</summary>
    private const string ElementParameter = "element";

    /// <summary>The native minimum font size expressed in device-independent units.</summary>
    private const double MinimumSize = 1.0 / 300;

    /// <summary>The native maximum font size expressed in device-independent units.</summary>
    private const double MaximumSize = 160_000;

    /// <summary>The valid value retained after rejected assignments.</summary>
    private const double RetainedSize = 20;

    /// <summary>Gets exact native accepted boundaries and ordinary values for both target types.</summary>
    /// <returns>The font-size assignment cases.</returns>
    public static IEnumerable<(bool TextTarget, double Size)> ValidSizes()
    {
        foreach (var textTarget in new[] { false, true })
        {
            yield return (textTarget, MinimumSize);
            yield return (textTarget, 1);
            yield return (textTarget, RetainedSize);
            yield return (textTarget, MaximumSize);
        }
    }

    /// <summary>Gets native rejected values, including the adjacent floating-point boundary values.</summary>
    /// <returns>The rejected font sizes.</returns>
    public static IEnumerable<double> InvalidSizes()
    {
        yield return Math.BitDecrement(MinimumSize);
        yield return Math.BitIncrement(MaximumSize);
        yield return double.Epsilon;
        yield return 0;
        yield return -1;
        yield return double.NaN;
        yield return double.PositiveInfinity;
        yield return double.NegativeInfinity;
        yield return double.MaxValue;
    }

    /// <summary>Stores native accepted values in the existing attached dependency property.</summary>
    /// <param name="textTarget">Whether the target is a text run.</param>
    /// <param name="size">The accepted font size.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(ValidSizes))]
    public async Task AcceptsNativeRange(bool textTarget, double size)
    {
        DependencyObject element = textTarget ? new Run() : new DependencyObject();
        TextElement.SetFontSize(element, size);
        await Assert.That(TextElement.GetFontSize(element)).IsEqualTo(size);
        await Assert.That(element.ReadLocalValue(TextElement.FontSizeProperty)).IsEqualTo((object)size);
    }

    /// <summary>Rejects invalid sizes through attached, CLR and direct dependency-property routes.</summary>
    /// <param name="size">The native rejected value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(InvalidSizes))]
    public async Task RejectsNativeInvalidValuesWithoutChangingPriorValue(double size)
    {
        Run run = new() { FontSize = RetainedSize };
        var attached = await Assert.That(() => TextElement.SetFontSize(run, size)).Throws<ArgumentException>();
        await Assert.That(attached!.ParamName).IsNull();
        await Assert.That(run.FontSize).IsEqualTo(RetainedSize);
        var clr = await Assert.That(() => run.FontSize = size).Throws<ArgumentException>();
        await Assert.That(clr!.ParamName).IsNull();
        await Assert.That(run.FontSize).IsEqualTo(RetainedSize);
        var direct = await Assert.That(() => run.SetValue(TextElement.FontSizeProperty, size)).Throws<ArgumentException>();
        await Assert.That(direct!.ParamName).IsNull();
        await Assert.That(run.FontSize).IsEqualTo(RetainedSize);
    }

    /// <summary>Matches native parameter guards before value validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsNullTargetBeforeInvalidSize()
    {
        var getter = await Assert.That(static () => TextElement.GetFontSize(null)).Throws<ArgumentNullException>();
        var setter = await Assert.That(static () => TextElement.SetFontSize(null, double.NaN)).Throws<ArgumentNullException>();
        await Assert.That(getter!.ParamName).IsEqualTo(ElementParameter);
        await Assert.That(setter!.ParamName).IsEqualTo(ElementParameter);
    }

    /// <summary>Matches the native converter attribute on the declared attached getter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaresNativeConverterMetadata()
    {
        var getter = typeof(TextElement).GetMethod(nameof(TextElement.GetFontSize), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var setter = typeof(TextElement).GetMethod(nameof(TextElement.SetFontSize), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(getter.ReturnType).IsEqualTo(typeof(double));
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(getter.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).IsEqualTo(typeof(FontSizeConverter).AssemblyQualifiedName);
        await Assert.That(setter.GetParameters()[0].Name).IsEqualTo(ElementParameter);
        await Assert.That(setter.GetParameters()[1].Name).IsEqualTo("value");
        await Assert.That(new NullabilityInfoContext().Create(getter.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
