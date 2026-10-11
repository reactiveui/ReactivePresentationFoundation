// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native reference-valued attached formatting and shared dependency-property validation.</summary>
public sealed class TextElementReferenceFormattingAccessorTests
{
    /// <summary>The native font-family attached property name.</summary>
    private const string FontFamilyName = nameof(TextElement.FontFamily);

    /// <summary>The target and value parameters of an attached setter.</summary>
    private const int SetterParameterCount = 2;

    /// <summary>Gets arbitrary-target and native nullable-value cases.</summary>
    /// <returns>The verified native assignments.</returns>
    public static IEnumerable<(string Property, bool TextTarget, bool NullValue)> Values()
    {
        foreach (var textTarget in new[] { false, true })
        {
            yield return (FontFamilyName, textTarget, false);
            yield return ("Foreground", textTarget, false);
            yield return ("Foreground", textTarget, true);
        }
    }

    /// <summary>Uses the same attached local value for plain dependency objects and text runs.</summary>
    /// <param name="property">The attached formatting property.</param>
    /// <param name="textTarget">Whether the target is a text run.</param>
    /// <param name="nullValue">Whether the native accepted value is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Values))]
    public async Task RoundTripsNativeReferenceValue(string property, bool textTarget, bool nullValue)
    {
        DependencyObject element = textTarget ? new Run() : new DependencyObject();
        var value = nullValue ? null : CreateValue(property);
        Set(element, property, value);
        await Assert.That(Get(element, property)).IsSameReferenceAs(value);
        await Assert.That(element.ReadLocalValue(Property(property))).IsSameReferenceAs(value);
    }

    /// <summary>Reads the registered native default rather than materializing a local value.</summary>
    /// <param name="property">The reference-valued formatting property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FontFamilyName)]
    [Arguments("Foreground")]
    public async Task ReadsSharedDefault(string property)
    {
        DependencyObject element = new();
        await Assert.That(Get(element, property)).IsSameReferenceAs(Property(property).GetMetadata(typeof(DependencyObject)).DefaultValue);
        await Assert.That(element.ReadLocalValue(Property(property))).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Rejects a null target before evaluating the reference-valued assignment.</summary>
    /// <param name="property">The attached formatting property.</param>
    /// <param name="setter">Whether to call the setter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FontFamilyName, false)]
    [Arguments(FontFamilyName, true)]
    [Arguments("Foreground", false)]
    [Arguments("Foreground", true)]
    public async Task RejectsNullTarget(string property, bool setter)
    {
        Action action = setter ? () => Set(null, property, null) : () => _ = Get(null, property);
        var error = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("element");
    }

    /// <summary>Rejects a null font family consistently through attached, CLR and direct setters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsNullFontFamilyWithoutChangingPriorValue()
    {
        FontFamily family = new("Arial");
        Run run = new() { FontFamily = family };
        var attached = await Assert.That(() => TextElement.SetFontFamily(run, null)).Throws<ArgumentException>();
        await Assert.That(attached!.ParamName).IsNull();
        await Assert.That(run.FontFamily).IsSameReferenceAs(family);
        var clr = await Assert.That(() => run.FontFamily = null!).Throws<ArgumentException>();
        await Assert.That(clr!.ParamName).IsNull();
        await Assert.That(run.FontFamily).IsSameReferenceAs(family);
        var direct = await Assert.That(() => run.SetValue(TextElement.FontFamilyProperty, null)).Throws<ArgumentException>();
        await Assert.That(direct!.ParamName).IsNull();
        await Assert.That(run.FontFamily).IsSameReferenceAs(family);
    }

    /// <summary>Matches native declared static signatures and oblivious reference annotations.</summary>
    /// <param name="property">The attached property name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FontFamilyName)]
    [Arguments("Foreground")]
    public async Task DeclaresNativeReferenceAccessors(string property)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var getter = typeof(TextElement).GetMethod($"Get{property}", Flags)!;
        var setter = typeof(TextElement).GetMethod($"Set{property}", Flags)!;
        var parameters = setter.GetParameters();
        var valueType = property == FontFamilyName ? typeof(FontFamily) : typeof(Brush);
        await Assert.That(getter.ReturnType).IsEqualTo(valueType);
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(SetterParameterCount);
        await Assert.That(parameters[0].Name).IsEqualTo("element");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(parameters[1].Name).IsEqualTo("value");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(valueType);
        NullabilityInfoContext context = new();
        await Assert.That(context.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(parameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(getter.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Shares native inherited values and child local precedence with CLR formatting.</summary>
    /// <param name="property">The attached formatting property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FontFamilyName)]
    [Arguments("Foreground")]
    public async Task SharesInheritanceAndLocalPrecedence(string property)
    {
        Span parent = new();
        Run child = new("text");
        parent.Inlines.Add(child);
        var inherited = CreateValue(property);
        var local = CreateValue(property);
        Set(parent, property, inherited);
        await Assert.That(Get(child, property)).IsSameReferenceAs(inherited);
        Set(child, property, local);
        await Assert.That(Get(child, property)).IsSameReferenceAs(local);
        child.ClearValue(Property(property));
        await Assert.That(Get(child, property)).IsSameReferenceAs(inherited);
    }

    /// <summary>Creates an independently identifiable native formatting reference.</summary>
    /// <param name="property">The attached formatting property.</param>
    /// <returns>The assigned reference.</returns>
    private static object CreateValue(string property) => property == FontFamilyName ? new FontFamily("Arial") : new SolidColorBrush(Colors.Red);

    /// <summary>Resolves the existing dependency property shared by attached and CLR access.</summary>
    /// <param name="property">The formatting property name.</param>
    /// <returns>The registered formatting property.</returns>
    private static DependencyProperty Property(string property) => property == FontFamilyName ? TextElement.FontFamilyProperty : TextElement.ForegroundProperty;

    /// <summary>Invokes the actual native-shaped attached getter.</summary>
    /// <param name="element">The target object.</param>
    /// <param name="property">The formatting property name.</param>
    /// <returns>The effective formatting reference.</returns>
    private static object? Get(DependencyObject? element, string property) => property == FontFamilyName
        ? TextElement.GetFontFamily(element)
        : TextElement.GetForeground(element);

    /// <summary>Invokes the actual native-shaped attached setter.</summary>
    /// <param name="element">The target object.</param>
    /// <param name="property">The formatting property name.</param>
    /// <param name="value">The formatting value.</param>
    private static void Set(DependencyObject? element, string property, object? value)
    {
        if (property == FontFamilyName)
        {
            TextElement.SetFontFamily(element, (FontFamily?)value);
            return;
        }

        TextElement.SetForeground(element, (Brush?)value);
    }
}
