// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks Setter's deferred XAML property and value conversion contract.</summary>
public sealed class SetterXamlConversionTests
{
    /// <summary>The style declaration supplying the ambient target type.</summary>
    private const string StyleStart = "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
        "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"{x:Type FrameworkElement}\">";

    /// <summary>The closing style element.</summary>
    private const string StyleEnd = "</Style>";

    /// <summary>The shared textual width value.</summary>
    private const string WidthValue = "25";

    /// <summary>The expected converted width.</summary>
    private const double ExpectedWidth = 25D;

    /// <summary>The number of dependent Setter members.</summary>
    private const int DependencyCount = 2;

    /// <summary>Style target type resolves an unqualified property and converts its value by the DP type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnqualifiedSetterPropertyUsesAmbientTargetType()
    {
        var style = (Style)System.Windows.Markup.XamlReader.Parse(
            $"{StyleStart}<Setter Property=\"Width\" Value=\"{WidthValue}\" />{StyleEnd}");
        var setter = (Setter)style.Setters[0];
        await Assert.That(ReferenceEquals(setter.Property, FrameworkElement.WidthProperty)).IsTrue();
        await Assert.That(setter.Value).IsTypeOf<double>();
        await Assert.That((double)setter.Value!).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Qualified Setter properties retain owner resolution and destination-typed values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QualifiedSetterPropertyUsesSchemaValueConverter()
    {
        var style = (Style)System.Windows.Markup.XamlReader.Parse(
            $"{StyleStart}<Setter Property=\"FrameworkElement.Width\" Value=\"{WidthValue}\" />{StyleEnd}");
        var setter = (Setter)style.Setters[0];
        await Assert.That(ReferenceEquals(setter.Property, FrameworkElement.WidthProperty)).IsTrue();
        await Assert.That(setter.Value).IsTypeOf<double>();
        await Assert.That((double)setter.Value!).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Value text can precede the property that supplies its converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueBeforePropertyUsesDeferredConversion()
    {
        var style = (Style)System.Windows.Markup.XamlReader.Parse(
            $"{StyleStart}<Setter Value=\"{WidthValue}\" Property=\"Width\" />{StyleEnd}");
        var setter = (Setter)style.Setters[0];
        await Assert.That(ReferenceEquals(setter.Property, FrameworkElement.WidthProperty)).IsTrue();
        await Assert.That(setter.Value).IsTypeOf<double>();
        await Assert.That((double)setter.Value!).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Setter advertises the canonical receiver, initialization, ambient and converter metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterPublishesDeferredConversionMetadata()
    {
        var type = typeof(Setter);
        var property = type.GetProperty(nameof(Setter.Property))!;
        var targetName = type.GetProperty(nameof(Setter.TargetName))!;
        var value = type.GetProperty(nameof(Setter.Value))!;
        await Assert.That(typeof(ISupportInitialize).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetCustomAttribute<System.Windows.Markup.XamlSetTypeConverterAttribute>()?.XamlSetTypeConverterHandler)
            .IsEqualTo(nameof(Setter.ReceiveTypeConverter));
        await Assert.That(type.GetCustomAttribute<System.Windows.Markup.XamlSetMarkupExtensionAttribute>()?.XamlSetMarkupExtensionHandler)
            .IsEqualTo(nameof(Setter.ReceiveMarkupExtension));
        await Assert.That(property.GetCustomAttribute<System.Windows.Markup.AmbientAttribute>() is not null).IsTrue();
        await Assert.That(targetName.GetCustomAttribute<System.Windows.Markup.AmbientAttribute>() is not null).IsTrue();
        await Assert.That(value.GetCustomAttribute<TypeConverterAttribute>()?.ConverterTypeName)
            .IsEqualTo(typeof(System.Windows.Markup.SetterTriggerConditionValueConverter).AssemblyQualifiedName);
        var dependencies = value.GetCustomAttributes(typeof(System.Windows.Markup.DependsOnAttribute), inherit: true);
        await Assert.That(dependencies.Length).IsEqualTo(DependencyCount);
        await Assert.That(((System.Windows.Markup.DependsOnAttribute)dependencies[0]).Name).IsEqualTo(nameof(Setter.Property));
        await Assert.That(((System.Windows.Markup.DependsOnAttribute)dependencies[1]).Name).IsEqualTo(nameof(Setter.TargetName));
    }

    /// <summary>Property resolution runs before conversion of a deferred value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidPropertyWinsOverInvalidSetterValue()
    {
        const string Markup = $"{StyleStart}<Setter Value=\"not-a-number\" Property=\"FrameworkElement.Missing\" />{StyleEnd}";
        var failure = await Assert.That(static () => System.Windows.Markup.XamlReader.Parse(Markup)).Throws<System.Windows.Markup.XamlParseException>();
        await Assert.That(failure!.InnerException).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failure.InnerException!).ParamName).IsEqualTo("property");
    }

    /// <summary>A non-Setter receiver fails before event-argument validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeConverterReceiverRejectsWrongTargetFirst()
    {
        var failure = await Assert.That(static () => Setter.ReceiveTypeConverter(new(), null!)).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("targetObject");
    }

    /// <summary>The value converter requires its context even for an already typed value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueConverterRequiresContextBeforeExaminingSource()
    {
        var converter = new System.Windows.Markup.SetterTriggerConditionValueConverter();
        var failure = await Assert.That(() => converter.ConvertFrom(null, null, ExpectedWidth)).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("serviceProvider");
    }

    /// <summary>Boolean setter text uses the property's Boolean conversion path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BooleanSetterTextUsesPropertyConverter()
    {
        var style = (Style)System.Windows.Markup.XamlReader.Parse(
            $"{StyleStart}<Setter Property=\"IsEnabled\" Value=\"false\" />{StyleEnd}");
        var setter = (Setter)style.Setters[0];
        await Assert.That(ReferenceEquals(setter.Property, UIElement.IsEnabledProperty)).IsTrue();
        await Assert.That(setter.Value).IsTypeOf<bool>();
        await Assert.That((bool)setter.Value!).IsFalse();
    }
}
