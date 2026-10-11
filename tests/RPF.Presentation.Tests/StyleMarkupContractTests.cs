// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public declarative and namescope contract exposed by styles.</summary>
public sealed class StyleMarkupContractTests
{
    /// <summary>The markup setter value used by child-contract assertions.</summary>
    private const double WidthValue = 25;

    /// <summary>The canonical setter parameter name.</summary>
    private const string ValueParameter = "value";

    /// <summary>Style attributes and content metadata match the markup contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StylePublishesTheExpectedMarkupMetadata()
    {
        var styleType = typeof(Style);
        var content = styleType.GetCustomAttribute<System.Windows.Markup.ContentPropertyAttribute>()?.Name;
        var key = styleType.GetCustomAttribute<System.Windows.Markup.DictionaryKeyPropertyAttribute>()?.Name;
        var settersContent = styleType.GetProperty(nameof(Style.Setters))?.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility;
        var triggersContent = styleType.GetProperty(nameof(Style.Triggers))?.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility;
        var basedOnDefault = styleType.GetProperty(nameof(Style.BasedOn))?.GetCustomAttribute<DefaultValueAttribute>()?.Value;
        await Assert.That(content).IsEqualTo(nameof(Style.Setters));
        await Assert.That(key).IsEqualTo(nameof(Style.TargetType));
        await Assert.That(settersContent).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(triggersContent).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(basedOnDefault).IsNull();
        await Assert.That(new Style().TargetType).IsEqualTo(typeof(IFrameworkInputElement));
    }

    /// <summary>Name registration is public while lookup remains explicit through INameScope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleNamesAreScopedAndLookupIsExplicit()
    {
        var style = new Style();
        var namedObject = new object();
        style.RegisterName("part", namedObject);
        var scope = (System.Windows.Markup.INameScope)style;
        var found = scope.FindName("part");
        style.UnregisterName("part");
        var missing = scope.FindName("part");
        await Assert.That(ReferenceEquals(found, namedObject)).IsTrue();
        await Assert.That(missing is null).IsTrue();
        await Assert.That(typeof(Style).GetMethod(nameof(Style.RegisterName)) is not null).IsTrue();
        await Assert.That(typeof(Style).GetMethod(nameof(System.Windows.Markup.INameScope.FindName)) is null).IsTrue();
    }

    /// <summary>Markup child calls accept only setters and ignore whitespace text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleAcceptsSetterChildrenAndWhitespaceText()
    {
        var style = new Style();
        var markup = (System.Windows.Markup.IAddChild)style;
        var setter = new Setter(FrameworkElement.WidthProperty, WidthValue);
        markup.AddText(" \r\n\t");
        markup.AddChild(setter);
        var invalid = new object();
        await Assert.That(style.Setters.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(style.Setters[0], setter)).IsTrue();
        await Assert.That(() => markup.AddChild(invalid)).Throws<ArgumentException>();
        await Assert.That(() => markup.AddChild(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => markup.AddText("setter text")).Throws<ArgumentException>();
    }

    /// <summary>XAML loading routes a nested setter through Style's child contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlStyleContentLoadsSetterChildren()
    {
        const string MarkupText = """
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                   TargetType="{x:Type FrameworkElement}">
                <Setter Property="FrameworkElement.Width" />
            </Style>
            """;
        var style = (Style)System.Windows.Markup.XamlReader.Parse(MarkupText);
        await Assert.That(style.Setters.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(((Setter)style.Setters[0]).Property, FrameworkElement.WidthProperty)).IsTrue();
    }

    /// <summary>Target validation occurs during assignment and constructors forward it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TargetTypeRejectsInvalidValuesImmediately()
    {
        var style = new Style();
        var nullFailure = await Assert.That(() => style.TargetType = null!).Throws<ArgumentNullException>();
        var invalidFailure = await Assert.That(() => style.TargetType = typeof(string)).Throws<ArgumentException>();
        await Assert.That(nullFailure!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(invalidFailure!.ParamName).IsNull();
        await Assert.That(invalidFailure!.Message).IsEqualTo("'String' type must derive from FrameworkElement or FrameworkContentElement.");
        await Assert.That(static () => new Style(typeof(string))).Throws<ArgumentException>();
        var self = new Style(typeof(FrameworkElement));
        var selfFailure = await Assert.That(() => self.BasedOn = self).Throws<ArgumentException>();
        await Assert.That(selfFailure!.ParamName).IsNull();
    }

    /// <summary>Class and target metadata retain the pinned WPF localizability values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleLocalizabilityMetadataMatchesTheSource()
    {
        var styleMetadata = typeof(Style).GetCustomAttribute<LocalizabilityAttribute>();
        var targetMetadata = typeof(Style).GetProperty(nameof(Style.TargetType))?.GetCustomAttribute<LocalizabilityAttribute>();
        await Assert.That(styleMetadata?.Category).IsEqualTo(LocalizationCategory.Ignore);
        await Assert.That(targetMetadata?.Category).IsEqualTo(LocalizationCategory.NeverLocalize);
        var basedOnDefault = typeof(Style).GetProperty(nameof(Style.BasedOn))?.GetCustomAttribute<DefaultValueAttribute>();
        await Assert.That(basedOnDefault is not null).IsTrue();
        await Assert.That(typeof(Style).GetProperty(nameof(Style.TargetType))?.GetCustomAttribute<System.Windows.Markup.AmbientAttribute>() is not null).IsTrue();
        await Assert.That(typeof(Style).GetProperty(nameof(Style.BasedOn))?.GetCustomAttribute<System.Windows.Markup.AmbientAttribute>() is not null).IsTrue();
    }

    /// <summary>Both constructors use the TargetType setter's null argument contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleConstructorsPreserveTargetValidationArguments()
    {
        var targetFailure = await Assert.That(static () => new Style(null!)).Throws<ArgumentNullException>();
        var inheritedFailure = await Assert.That(static () => new Style(null!, new Style())).Throws<ArgumentNullException>();
        var invalidFailure = await Assert.That(static () => new Style(typeof(object), new Style())).Throws<ArgumentException>();
        await Assert.That(targetFailure!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(inheritedFailure!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(invalidFailure!.ParamName).IsNull();
        await Assert.That(invalidFailure!.Message).IsEqualTo("'Object' type must derive from FrameworkElement or FrameworkContentElement.");
    }

    /// <summary>The default interface and both framework element families are valid targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleAcceptsAllCanonicalTargetFamilies()
    {
        var style = new Style(typeof(FrameworkContentElement));
        await Assert.That(style.TargetType).IsEqualTo(typeof(FrameworkContentElement));
        style.TargetType = typeof(Border);
        await Assert.That(style.TargetType).IsEqualTo(typeof(Border));
        style.TargetType = typeof(IFrameworkInputElement);
        await Assert.That(style.TargetType).IsEqualTo(typeof(IFrameworkInputElement));
        await Assert.That(() => style.TargetType = typeof(string)).Throws<ArgumentException>();
        await Assert.That(style.TargetType).IsEqualTo(typeof(IFrameworkInputElement));
    }

    /// <summary>Null, empty and Unicode whitespace text is ignored even after sealing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleTextUsesUnicodeWhitespaceAndAcceptsNull()
    {
        var style = new Style();
        var markup = (System.Windows.Markup.IAddChild)style;
        markup.AddText(null!);
        markup.AddText(string.Empty);
        markup.AddText("\u0085\u00a0\u1680\u2000\u2028\u2029\u202f\u205f\u3000");
        style.Seal();
        markup.AddText(null!);
        markup.AddText(" \t");
        var failure = await Assert.That(() => markup.AddText("\u200b")).Throws<ArgumentException>();
        await Assert.That(failure!.ParamName).IsNull();
        await Assert.That(failure!.Message).IsEqualTo("'\u200b' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Child validation precedes collection mutation, including on sealed styles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleChildValidationPreservesErrorMessagesAndOrdering()
    {
        var style = new Style();
        style.Seal();
        var markup = (System.Windows.Markup.IAddChild)style;
        var nullFailure = await Assert.That(() => markup.AddChild(null!)).Throws<ArgumentNullException>();
        var invalidFailure = await Assert.That(() => markup.AddChild(new())).Throws<ArgumentException>();
        await Assert.That(nullFailure!.ParamName).IsEqualTo(ValueParameter);
        await Assert.That(invalidFailure!.ParamName).IsEqualTo(ValueParameter);
        var expected = new ArgumentException(
            $"Parameter is unexpected type '{typeof(object)}'. Expected type is '{typeof(SetterBase)}'.",
            ValueParameter);
        await Assert.That(invalidFailure!.Message).IsEqualTo(expected.Message);
        await Assert.That(() => markup.AddChild(new Setter(FrameworkElement.WidthProperty, WidthValue))).Throws<InvalidOperationException>();
    }

    /// <summary>Sealing does not close the independent style namescope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleNamesRemainIndependentAndMutableAfterSealing()
    {
        var inherited = new Style();
        var style = new Style(typeof(IFrameworkInputElement), inherited);
        var value = new object();
        inherited.RegisterName("part", value);
        var scope = (System.Windows.Markup.INameScope)style;
        await Assert.That(scope.FindName("part") is null).IsTrue();
        await Assert.That(scope.FindName(null!) is null).IsTrue();
        await Assert.That(scope.FindName(string.Empty) is null).IsTrue();
        style.Seal();
        style.RegisterName("part", value);
        style.RegisterName("part", value);
        await Assert.That(ReferenceEquals(scope.FindName("part"), value)).IsTrue();
        await Assert.That(() => style.RegisterName("part", new())).Throws<ArgumentException>();
        style.UnregisterName("part");
        await Assert.That(scope.FindName("part") is null).IsTrue();
    }

    /// <summary>Namescope delegation preserves null argument names and rejects invalid registrations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleNameValidationDelegatesToNameScope()
    {
        var style = new Style();
        var nullName = await Assert.That(() => style.RegisterName(null!, new())).Throws<ArgumentNullException>();
        var nullElement = await Assert.That(() => style.RegisterName("part", null!)).Throws<ArgumentNullException>();
        var nullRemoval = await Assert.That(() => style.UnregisterName(null!)).Throws<ArgumentNullException>();
        await Assert.That(nullName!.ParamName).IsEqualTo("name");
        await Assert.That(nullElement!.ParamName).IsEqualTo("scopedElement");
        await Assert.That(nullRemoval!.ParamName).IsEqualTo("name");
        await Assert.That(() => style.RegisterName(string.Empty, new())).Throws<ArgumentException>();
        await Assert.That(() => style.RegisterName("invalid name", new())).Throws<ArgumentException>();
        await Assert.That(() => style.UnregisterName("missing")).Throws<ArgumentException>();
    }
}
