// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using XamlParseException = System.Windows.Markup.XamlParseException;
using XamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks StaticResourceExtension through the public XAML reader.</summary>
[NotInParallel]
public sealed class StaticResourceExtensionTests
{
    /// <summary>The namespaces shared by public-reader scenarios.</summary>
    private const string Namespaces = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
        + "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
        + "xmlns:sys=\"clr-namespace:System;assembly=System.Runtime\"";

    /// <summary>The resource dictionary alias inspected by multiple scenarios.</summary>
    private const string AliasKey = "alias";

    /// <summary>The resource value used by the dictionary alias scenario.</summary>
    private const string SourceValue = "source value";

    /// <summary>The key used by direct service-provider contract scenarios.</summary>
    private const string ServiceResourceKey = "key";

    /// <summary>The constructor argument name exposed by the public markup contract.</summary>
    private const string ResourceKeyParameterName = "resourceKey";

    /// <summary>The key shared by nested element resource scenarios.</summary>
    private const string LabelKey = "label";

    /// <summary>The style resource key used by the inherited setter scenario.</summary>
    private const string WidthKey = "width";

    /// <summary>The width resolved from the inherited style resource.</summary>
    private const double ExpectedWidth = 42D;

    /// <summary>Resource dictionary entries can refer to earlier entries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryEntryResolvesAnEarlierResource()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(
            $"<ResourceDictionary {Namespaces}><sys:String x:Key=\"source\">{SourceValue}</sys:String>"
            + $"<StaticResource x:Key=\"{AliasKey}\" ResourceKey=\"source\" /></ResourceDictionary>");

        await Assert.That(dictionary[AliasKey]).IsEqualTo(SourceValue);
    }

    /// <summary>Element resources resolve while assigning a child dependency property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElementResourcesResolveDuringMarkupAssignment()
    {
        var button = (Button)XamlReader.Parse(
            $"<Button {Namespaces}><Button.Resources><sys:String x:Key=\"{LabelKey}\">ready</sys:String>"
            + $"</Button.Resources><Button.Content><StaticResource ResourceKey=\"{LabelKey}\" /></Button.Content></Button>");

        await Assert.That(button.Content).IsEqualTo("ready");
    }

    /// <summary>Derived styles resolve resources inherited from their BasedOn style in a setter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BasedOnStyleResourcesResolveInASetter()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(
            $"<ResourceDictionary {Namespaces}><Style x:Key=\"base\" TargetType=\"{{x:Type FrameworkElement}}\">"
            + $"<Style.Resources><sys:Double x:Key=\"{WidthKey}\">{ExpectedWidth}</sys:Double></Style.Resources></Style>"
            + "<Style x:Key=\"derived\" TargetType=\"{x:Type FrameworkElement}\" BasedOn=\"{StaticResource base}\">"
            + $"<Setter Property=\"Width\" Value=\"{{StaticResource {WidthKey}}}\" /></Style></ResourceDictionary>");
        var derivedStyle = (Style)dictionary["derived"];
        var setter = (Setter)derivedStyle.Setters[0];

        await Assert.That(setter.Value).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Merged dictionaries participate in static resource lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MergedDictionaryResourceResolves()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(
            $"<ResourceDictionary {Namespaces}><ResourceDictionary.MergedDictionaries>"
            + "<ResourceDictionary><sys:String x:Key=\"shared\">merged</sys:String></ResourceDictionary>"
            + $"</ResourceDictionary.MergedDictionaries><StaticResource x:Key=\"{AliasKey}\" ResourceKey=\"shared\" />"
            + "</ResourceDictionary>");

        await Assert.That(dictionary[AliasKey]).IsEqualTo("merged");
    }

    /// <summary>A null value stored in an ambient dictionary remains a found resource.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAmbientResourceDoesNotBecomeAMissingKey()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(
            $"<ResourceDictionary {Namespaces}><x:Null x:Key=\"empty\" />"
            + $"<StaticResource x:Key=\"{AliasKey}\" ResourceKey=\"empty\" /></ResourceDictionary>");

        await Assert.That(dictionary.ContainsKey(AliasKey)).IsTrue();
        await Assert.That(dictionary[AliasKey]).IsNull();
    }

    /// <summary>Missing keys retain the canonical resource diagnostic.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingResourceReportsTheCanonicalDiagnostic()
    {
        const string Markup = $"<Button {Namespaces} Content=\"{{StaticResource absent}}\" />";
        var failure = await Assert.That(static () => _ = XamlReader.Parse(Markup))
            .Throws<XamlParseException>();

        await Assert.That(failure!.InnerException?.Message)
            .IsEqualTo("Cannot find resource named 'absent'. Resource names are case sensitive.");
        await Assert.That(failure!.InnerException!.GetType()).IsEqualTo(typeof(Exception));
    }

    /// <summary>Constructors and markup metadata preserve the public extension contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorsAndAttributesMatchTheMarkupContract()
    {
        var empty = new StaticResourceExtension();
        var key = new object();
        var keyed = new StaticResourceExtension(key);
        await Assert.That(empty.ResourceKey).IsNull();
        await Assert.That(ReferenceEquals(keyed.ResourceKey, key)).IsTrue();
        var constructorFailure = await Assert.That(static () => new StaticResourceExtension(null!))
            .Throws<ArgumentNullException>();
        var propertyFailure = await Assert.That(() => keyed.ResourceKey = null!).Throws<ArgumentNullException>();
        await Assert.That(constructorFailure!.ParamName).IsEqualTo(ResourceKeyParameterName);
        await Assert.That(propertyFailure!.ParamName).IsEqualTo("value");
        await Assert.That(typeof(StaticResourceExtension).IsSealed).IsFalse();
        var returnType = typeof(StaticResourceExtension).GetCustomAttribute<MarkupExtensionReturnTypeAttribute>();
        var localization = typeof(StaticResourceExtension).GetCustomAttribute<LocalizabilityAttribute>();
        var keyProperty = typeof(StaticResourceExtension).GetProperty(nameof(StaticResourceExtension.ResourceKey));
        var constructorArgument = keyProperty!.GetCustomAttribute<ConstructorArgumentAttribute>();
        await Assert.That(returnType!.ReturnType).IsEqualTo(typeof(object));
        await Assert.That(localization!.Category).IsEqualTo(LocalizationCategory.NeverLocalize);
        await Assert.That(constructorArgument!.ArgumentName).IsEqualTo(ResourceKeyParameterName);

        var nullability = new NullabilityInfoContext();
        var resourceKey = typeof(StaticResourceExtension).GetProperty(nameof(StaticResourceExtension.ResourceKey))!;
        var provideValue = typeof(StaticResourceExtension).GetMethod(nameof(StaticResourceExtension.ProvideValue))!;
        await Assert.That(nullability.Create(resourceKey).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(resourceKey).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(provideValue.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(provideValue.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>The nearest element scope wins over an enclosing dictionary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NearestElementResourceWins()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse(
            $"<ResourceDictionary {Namespaces}><sys:String x:Key=\"{LabelKey}\">outer</sys:String>"
            + $"<Button x:Key=\"button\"><Button.Resources><sys:String x:Key=\"{LabelKey}\">inner</sys:String>"
            + $"</Button.Resources><Button.Content><StaticResource ResourceKey=\"{LabelKey}\" /></Button.Content>"
            + "</Button></ResourceDictionary>");

        await Assert.That(((Button)dictionary["button"]).Content).IsEqualTo("inner");
    }

    /// <summary>A null service provider preserves the canonical dereference failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullServiceProviderPreservesTheCanonicalFailure()
    {
        var extension = new StaticResourceExtension(ServiceResourceKey);
        await Assert.That(() => _ = extension.ProvideValue(null!)).Throws<NullReferenceException>();
    }

    /// <summary>Missing schema services report the extension's runtime type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingSchemaContextReportsTheRuntimeExtensionName()
    {
        var extension = new DerivedResourceExtension();
        var failure = await Assert.That(() => _ = extension.ProvideValue(new MissingServices()))
            .Throws<InvalidOperationException>();

        await Assert.That(failure!.Message).IsEqualTo(
            "Markup extension 'DerivedResourceExtension' requires 'IXamlSchemaContextProvider' be implemented in the IServiceProvider for ProvideValue.");
    }

    /// <summary>Schema services alone cannot satisfy an ambient resource lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAmbientContextReportsTheCanonicalDiagnostic()
    {
        var extension = new StaticResourceExtension(ServiceResourceKey);
        var failure = await Assert.That(() => _ = extension.ProvideValue(new SchemaServices()))
            .Throws<InvalidOperationException>();

        await Assert.That(failure!.Message).IsEqualTo(
            "Markup extension 'StaticResourceExtension' requires 'IAmbientProvider' be implemented in the IServiceProvider for ProvideValue.");
    }

    /// <summary>Receiver argument validation precedes member access.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterReceiverValidatesItsArguments()
    {
        var targetFailure = await Assert.That(static () => Setter.ReceiveMarkupExtension(null!, null!))
            .Throws<ArgumentNullException>();
        var eventFailure = await Assert.That(static () => Setter.ReceiveMarkupExtension(new Setter(), null!))
            .Throws<ArgumentNullException>();

        await Assert.That(targetFailure!.ParamName).IsEqualTo("targetObject");
        await Assert.That(eventFailure!.ParamName).IsEqualTo("eventArgs");
    }

    /// <summary>Supplies an extension subtype for the runtime diagnostic contract.</summary>
    private sealed class DerivedResourceExtension : StaticResourceExtension;

    /// <summary>Represents a caller with no XAML services.</summary>
    private sealed class MissingServices : IServiceProvider
    {
        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;
    }

    /// <summary>Provides a real schema context while deliberately omitting ambient services.</summary>
    private sealed class SchemaServices : IServiceProvider, IXamlSchemaContextProvider
    {
        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext { get; } = new();

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlSchemaContextProvider) ? this : null;
    }
}
