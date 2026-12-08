// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Exercises managed input hints through their public WPF and XAML contracts.</summary>
[NotInParallel]
public sealed class InputScopeTests
{
    /// <summary>WPF observes the designer instance separately for its null and type checks.</summary>
    private const int DesignerInstanceQueries = 2;

    /// <summary>Collections retain identity, reject wrong types, and preserve mutable typed values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScopeCollectionsAndPatternsRetainValues()
    {
        var scope = new InputScope();
        await Assert.That(scope.Names).IsSameReferenceAs(scope.Names);
        await Assert.That(scope.PhraseList).IsSameReferenceAs(scope.PhraseList);
        await Assert.That(scope.Names.IsReadOnly).IsFalse();
        await Assert.That(scope.PhraseList.IsFixedSize).IsFalse();
        await Assert.That(scope.Names.Count).IsEqualTo(0);
        await Assert.That(scope.PhraseList.Count).IsEqualTo(0);
        await Assert.That(scope.RegularExpression).IsNull();
        await Assert.That(scope.SrgsMarkup).IsNull();
        scope.RegularExpression = "[A-Z]+";
        scope.SrgsMarkup = "<grammar/>";
        await Assert.That(scope.RegularExpression).IsEqualTo("[A-Z]+");
        await Assert.That(scope.SrgsMarkup).IsEqualTo("<grammar/>");
        await Assert.That(() => scope.RegularExpression = null!).Throws<ArgumentNullException>();
        await Assert.That(() => scope.SrgsMarkup = null!).Throws<ArgumentNullException>();
        var name = new InputScopeName(InputScopeNameValue.EmailSmtpAddress);
        var phrase = new InputScopePhrase("hello");
        _ = scope.Names.Add(name);
        _ = scope.PhraseList.Add(phrase);
        await Assert.That(scope.Names[0]).IsSameReferenceAs(name);
        await Assert.That(scope.PhraseList[0]).IsSameReferenceAs(phrase);
        await Assert.That(() => scope.Names.Add(phrase)).Throws<ArgumentException>();
        await Assert.That(() => scope.PhraseList.Add(name)).Throws<ArgumentException>();
    }

    /// <summary>Name setters validate, constructors retain raw values, and IAddChild has WPF behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamesAndPhrasesFollowWpfMutationRules()
    {
        var name = new InputScopeName();
        await Assert.That(name.NameValue).IsEqualTo(InputScopeNameValue.Default);
        foreach (var category in Enum.GetValues<InputScopeNameValue>())
        {
            name.NameValue = category;
            await Assert.That(name.NameValue).IsEqualTo(category);
        }

        const InputScopeNameValue Invalid = (InputScopeNameValue)int.MaxValue;
        await Assert.That(new InputScopeName(Invalid).NameValue).IsEqualTo(Invalid);
        await Assert.That(() => name.NameValue = Invalid).Throws<ArgumentException>();
        await Assert.That(() => name.AddChild(new())).Throws<NotImplementedException>();
        var previous = name.NameValue;
        name.AddText("Number");
        name.AddText(null!);
        await Assert.That(name.NameValue).IsEqualTo(previous);
        var phrase = new InputScopePhrase();
        await Assert.That(phrase.Name).IsNull();
        phrase.Name = null!;
        phrase.AddText("one");
        phrase.AddText("two");
        await Assert.That(phrase.Name).IsEqualTo("two");
        await Assert.That(() => phrase.AddText(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new InputScopePhrase(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => phrase.AddChild(null!)).Throws<NotImplementedException>();
    }

    /// <summary>Converters preserve qualified, case-sensitive, default, and undefined numeric input distinctions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertersMatchWpfParsingRules()
    {
        var scopeConverter = new InputScopeConverter();
        var nameConverter = new InputScopeNameConverter();
        var namedScope = (InputScope)scopeConverter.ConvertFrom(context: null, culture: null, source: nameof(InputScopeNameValue.Number));
        var namedName = (InputScopeName)nameConverter.ConvertFrom(context: null, culture: null, source: nameof(InputScopeNameValue.Digits));
        await Assert.That(((InputScopeName)namedScope.Names[0]!).NameValue).IsEqualTo(InputScopeNameValue.Number);
        await Assert.That(namedName.NameValue).IsEqualTo(InputScopeNameValue.Digits);
        foreach (var converter in new TypeConverter[] { scopeConverter, nameConverter })
        {
            await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
            await Assert.That(converter.CanConvertFrom(typeof(int))).IsFalse();
            foreach (var value in new object?[] { null, new object(), string.Empty, " ", "InputScopeNameValue.", "prefix.Number", " Number ", "29" })
            {
                var result = converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!);
                var category = result is InputScope scope ? ((InputScopeName)scope.Names[0]!).NameValue : ((InputScopeName)result!).NameValue;
                var expected = value is string text && (text.Contains("Number", StringComparison.Ordinal) || text == "29")
                    ? InputScopeNameValue.Number
                    : InputScopeNameValue.Default;
                await Assert.That(category).IsEqualTo(expected);
            }

            await Assert.That(() => converter.ConvertFromInvariantString("number")).Throws<ArgumentException>();
            await Assert.That(() => converter.ConvertFromInvariantString("missing")).Throws<ArgumentException>();
        }

        var numeric = int.MaxValue.ToString(CultureInfo.InvariantCulture);
        var rawScope = (InputScope)scopeConverter.ConvertFromInvariantString(numeric)!;
        await Assert.That(((InputScopeName)rawScope.Names[0]!).NameValue).IsEqualTo((InputScopeNameValue)int.MaxValue);
        await Assert.That(() => nameConverter.ConvertFromInvariantString(numeric)).Throws<ArgumentException>();
        await Assert.That(scopeConverter.ConvertToInvariantString(rawScope)).IsNull();
    }

    /// <summary>Conversion capabilities and direct conversion intentionally differ, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertersMatchWpfOutputRules()
    {
        var name = new InputScopeName(InputScopeNameValue.Url);
        var scope = new InputScope();
        _ = scope.Names.Add(name);
        var nameConverter = new InputScopeNameConverter();
        var scopeConverter = new InputScopeConverter();
        await Assert.That(scopeConverter.CanConvertTo(typeof(string))).IsFalse();
        await Assert.That(scopeConverter.CanConvertTo(typeof(int))).IsFalse();
        await Assert.That(nameConverter.CanConvertTo(typeof(string))).IsFalse();
        var context = new ConversionContext(name);
        await Assert.That(nameConverter.CanConvertTo(context, typeof(string))).IsTrue();
        await Assert.That(context.Reads).IsEqualTo(DesignerInstanceQueries);
        await Assert.That(nameConverter.CanConvertTo(new ConversionContext(null), typeof(string))).IsFalse();
        await Assert.That(nameConverter.CanConvertTo(new ConversionContext(scope), typeof(string))).IsFalse();
        await Assert.That(nameConverter.CanConvertTo(new ConversionContext(name), typeof(int))).IsFalse();
        await Assert.That(nameConverter.ConvertToInvariantString(name)).IsEqualTo("Url");
        await Assert.That(scopeConverter.ConvertToInvariantString(scope)).IsEqualTo("Url");
        await Assert.That(() => scopeConverter.ConvertTo(new InputScope(), typeof(string))).Throws<ArgumentOutOfRangeException>();
        foreach (var converter in new TypeConverter[] { scopeConverter, nameConverter })
        {
            await Assert.That(() => converter.ConvertTo(name, typeof(int))).Throws<NotSupportedException>();
            await Assert.That(converter.ConvertTo(new(), typeof(string))).IsEqualTo(typeof(object).FullName);
            await Assert.That(() => converter.ConvertTo(null, null, name, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Attached accessors share the inherited identity with visual and nonvisual owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritedScopeTracksReplacementOverridesAndReparenting()
    {
        var first = new InputScope();
        var second = new InputScope();
        var child = new TextBox();
        var left = new StackPanel { InputScope = first };
        var right = new StackPanel { InputScope = second };
        await Assert.That(child.InputScope).IsNull();
        _ = left.Children.Add(child);
        await Assert.That(child.InputScope).IsSameReferenceAs(first);
        await Assert.That(InputMethod.GetInputScope(child)).IsSameReferenceAs(first);
        InputMethod.SetInputScope(child, second);
        await Assert.That(child.InputScope).IsSameReferenceAs(second);
        child.ClearValue(FrameworkElement.InputScopeProperty);
        await Assert.That(child.InputScope).IsSameReferenceAs(first);
        left.InputScope = second;
        await Assert.That(child.InputScope).IsSameReferenceAs(second);
        left.Children.Remove(child);
        await Assert.That(child.InputScope).IsNull();
        _ = right.Children.Add(child);
        await Assert.That(child.InputScope).IsSameReferenceAs(second);
        child.InputScope = null;
        await Assert.That(child.InputScope).IsNull();
        var span = new Span { InputScope = first };
        var run = new Run("text");
        span.Inlines.Add(run);
        await Assert.That(run.InputScope).IsSameReferenceAs(first);
        span.InputScope = second;
        await Assert.That(run.InputScope).IsSameReferenceAs(second);
        run.InputScope = first;
        await Assert.That(run.InputScope).IsSameReferenceAs(first);
        var target = new DependencyObject();
        await Assert.That(InputMethod.GetInputScope(target)).IsNull();
        InputMethod.SetInputScope(target, first);
        await Assert.That(InputMethod.GetInputScope(target)).IsSameReferenceAs(first);
        InputMethod.SetInputScope(target, null!);
        await Assert.That(InputMethod.GetInputScope(target)).IsNull();
        await Assert.That(static () => InputMethod.GetInputScope(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => InputMethod.SetInputScope(null!, first)).Throws<ArgumentNullException>();
    }

    /// <summary>WPF presentation namespace supports both shorthand and nested input scopes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RuntimeXamlLoadsShorthandAndNestedScopes()
    {
        var shorthand = (TextBox)XamlServices.Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" InputScope="EmailSmtpAddress" />
            """);
        await Assert.That(((InputScopeName)shorthand.InputScope!.Names[0]!).NameValue).IsEqualTo(InputScopeNameValue.EmailSmtpAddress);
        var attached = (TextBox)XamlServices.Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" InputMethod.InputScope="Number" />
            """);
        await Assert.That(((InputScopeName)attached.InputScope!.Names[0]!).NameValue).IsEqualTo(InputScopeNameValue.Number);
        var nested = (TextBox)XamlServices.Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.InputScope>
                <InputScope RegularExpression="[0-9]+" SrgsMarkup="grammar">
                  <InputScope.Names><InputScopeName NameValue="Digits" /></InputScope.Names>
                  <InputScope.PhraseList><InputScopePhrase Name="123" /></InputScope.PhraseList>
                </InputScope>
              </TextBox.InputScope>
            </TextBox>
            """);
        await Assert.That(nested.InputScope!.RegularExpression).IsEqualTo("[0-9]+");
        await Assert.That(((InputScopeName)nested.InputScope.Names[0]!).NameValue).IsEqualTo(InputScopeNameValue.Digits);
        await Assert.That(((InputScopePhrase)nested.InputScope.PhraseList[0]!).Name).IsEqualTo("123");
    }

    /// <summary>Converter metadata matches the assembly-qualified WPF 11 declarations.</summary>
    /// <param name="type">The annotated input-scope type.</param>
    /// <param name="converter">The declared converter type name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(InputScope), "InputScopeConverter")]
    [Arguments(typeof(InputScopeName), "InputScopeNameConverter")]
    public async Task ConverterAttributeMatchesWpf(Type type, string converter)
    {
        var attribute = (TypeConverterAttribute)Attribute.GetCustomAttribute(type, typeof(TypeConverterAttribute))!;
        await Assert.That(attribute.ConverterTypeName).IsEqualTo($"System.Windows.Input.{converter}, PresentationCore, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null");
    }

    /// <summary>Public owners and converter/content attributes resolve to canonical portable assemblies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataUsesCanonicalOwnersAndConverters()
    {
        foreach (var type in new[] { typeof(InputScope), typeof(InputScopeName), typeof(InputScopePhrase), typeof(InputScopeConverter), typeof(InputScopeNameConverter), typeof(InputMethod) })
        {
            await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        }

        await Assert.That(TypeDescriptor.GetConverter(typeof(InputScope))).IsTypeOf<InputScopeConverter>();
        await Assert.That(TypeDescriptor.GetConverter(typeof(InputScopeName))).IsTypeOf<InputScopeNameConverter>();
        await Assert.That(typeof(InputScopeName).GetCustomAttribute<ContentPropertyAttribute>()!.Name).IsEqualTo(nameof(InputScopeName.NameValue));
        await Assert.That(typeof(InputScopePhrase).GetCustomAttribute<ContentPropertyAttribute>()!.Name).IsEqualTo(nameof(InputScopePhrase.Name));
        await Assert.That(FrameworkElement.InputScopeProperty).IsSameReferenceAs(InputMethod.InputScopeProperty);
        await Assert.That(FrameworkContentElement.InputScopeProperty).IsSameReferenceAs(InputMethod.InputScopeProperty);
        await Assert.That(InputMethod.InputScopeProperty.OwnerType).IsEqualTo(typeof(InputMethod));
        var annotations = new NullabilityInfoContext();
        await Assert.That(annotations.Create(typeof(FrameworkElement).GetProperty(nameof(FrameworkElement.InputScope))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(annotations.Create(typeof(FrameworkContentElement).GetProperty(nameof(FrameworkContentElement.InputScope))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        var method = Activator.CreateInstance(typeof(InputMethod), nonPublic: true);
        await Assert.That(method).IsTypeOf<InputMethod>();
    }

    /// <summary>Supplies a converter's designer instance.</summary>
    /// <param name="instance">The current instance.</param>
    private sealed class ConversionContext(object? instance) : ITypeDescriptorContext
    {
        /// <summary>Gets the number of observable designer instance queries.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance
        {
            get
            {
                Reads++;
                return instance;
            }
        }

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged() { }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}
