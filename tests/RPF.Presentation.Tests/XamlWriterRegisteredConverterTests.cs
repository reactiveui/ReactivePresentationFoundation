// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;
using RPF.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Checks instance-specific converter discovery in markup serialization.</summary>
[NotInParallel]
public sealed class XamlWriterRegisteredConverterTests
{
    /// <summary>The runtime type-discovery feature switch.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The marker produced by the registered converter.</summary>
    private const string Marker = "registered-instance";

    /// <summary>The bound value used by the serialization checks.</summary>
    private const string BoundText = "bound";

    /// <summary>The expected formatted multi-binding value.</summary>
    private const string MultiBoundText = "north / south";

    /// <summary>The expected priority-binding fallback value.</summary>
    private const string PriorityBoundText = "available";

    /// <summary>The production markup-extension conversion helper.</summary>
    private const string MarkupConversionMethod = "CheckForMarkupExtension";

    /// <summary>Registers the types the registered-only paths read, because the general switch also turns off the registry fallbacks.</summary>
    [Before(Test)]
    public void RegisterProbeTypes()
    {
        RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(string));
        RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(PropertyProbe));
        RPF.XamlShouldSerializeRegistry.Register(typeof(PropertyProbe));
    }

    /// <summary>The writer uses the current instance provider for the selected property-discovery mode.</summary>
    /// <param name="reflectionEnabled">Whether reflection-based discovery is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WriterPropertiesUseCurrentInstanceProvider(bool reflectionEnabled)
    {
        RPF.RuntimeTypeRegistration<PropertyProbe>.RegisterConverter();
        var target = new PropertyProbe { Name = Marker };
        var descriptor = TypeDescriptor.GetProperties(target)[nameof(PropertyProbe.Name)]!;
        var provider = new PropertyProbeProvider(TypeDescriptor.GetProvider(target), descriptor);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        TypeDescriptor.AddProvider(provider, target);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, reflectionEnabled);
            var property = FindPropertyProbeName(target);
            await Assert.That(property is not null).IsEqualTo(!reflectionEnabled);
            if (property is not null)
            {
                await Assert.That(property.Value).IsEqualTo(Marker);
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
            TypeDescriptor.RemoveProvider(provider, target);
        }

        await Assert.That(FindPropertyProbeName(target)).IsNotNull();
    }

    /// <summary>Tracks the unresolved late-registration case after ordinary metadata inspection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [Explicit]
    public async Task WriterReadsFrameworkElementAfterEarlierMetadataLookup()
    {
        var target = new TextBlock { Text = Marker };
        _ = TypeDescriptor.GetProperties(target);
        RPF.RuntimeTypeRegistration<TextBlock>.RegisterConverter();
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            var property = GetTextMarkupProperty(target, XamlWriterMode.Value);
            await Assert.That(property.Value).IsEqualTo(Marker);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A converted property uses the current instance's registered converter.</summary>
    /// <param name="reflectionEnabled">Whether reflection-based discovery is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyValueUsesInstanceProvider(bool reflectionEnabled)
    {
        var value = new object();
        var result = WithProvider(value, new ExtensionConverter(), reflectionEnabled, () =>
            ElementPropertyMethod(MarkupConversionMethod).Invoke(null, [typeof(object), value, null, false]));
        await Assert.That(reflectionEnabled ? ReferenceEquals(result, value) : result is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
    }

    /// <summary>A local expression uses its own converter in expression writing mode.</summary>
    /// <param name="reflectionEnabled">Whether reflection-based discovery is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LocalExpressionUsesInstanceProvider(bool reflectionEnabled)
    {
        var target = new TextBlock();
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding { Source = BoundText, Mode = BindingMode.OneTime });
        var property = GetTextMarkupProperty(target, XamlWriterMode.Expression);
        var result = WithProvider(expression, new ExtensionConverter(), reflectionEnabled, () => property.Value);
        await Assert.That(reflectionEnabled ? Equals(result, BoundText) : result is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
    }

    /// <summary>The built-in dynamic-resource expression is available in registered-only mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DynamicResourceUsesRegisteredConverter()
    {
        const double ResourceWidth = 42;
        var target = new Border();
        target.Resources.Add(Marker, ResourceWidth);
        target.SetResourceReference(FrameworkElement.WidthProperty, Marker);
        var manager = new XamlDesignerSerializationManager(null!) { XamlWriterMode = XamlWriterMode.Expression };
        MarkupProperty? property = null;
        foreach (var item in MarkupWriter.GetMarkupObjectFor(target, manager).Properties)
        {
            if (item.Name == nameof(FrameworkElement.Width))
            {
                property = item;
                break;
            }
        }

        ArgumentNullException.ThrowIfNull(property);
        _ = property.DependencyProperty;
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An instance provider still overrides the registered built-in resource converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DynamicResourceRetainsInstanceProvider()
    {
        const string OriginalKey = "original-resource";
        const double ResourceWidth = 42;
        var target = new Border();
        target.Resources.Add(OriginalKey, ResourceWidth);
        target.SetResourceReference(FrameworkElement.WidthProperty, OriginalKey);
        var manager = new XamlDesignerSerializationManager(null!) { XamlWriterMode = XamlWriterMode.Expression };
        MarkupProperty? property = null;
        foreach (var item in MarkupWriter.GetMarkupObjectFor(target, manager).Properties)
        {
            if (item.Name == nameof(FrameworkElement.Width))
            {
                property = item;
                break;
            }
        }

        ArgumentNullException.ThrowIfNull(property);
        _ = property.DependencyProperty;
        var expression = target.ReadLocalValue(FrameworkElement.WidthProperty);
        var result = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => property.Value);
        await Assert.That(result is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
    }

    /// <summary>Built-in binding expressions retain their evaluated value in registered-only mode.</summary>
    /// <param name="mode">The XAML writing mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(XamlWriterMode.Value)]
    [Arguments(XamlWriterMode.Expression)]
    public async Task BindingUsesRegisteredConverter(XamlWriterMode mode)
    {
        var target = new TextBlock();
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding { Source = BoundText, Mode = BindingMode.OneTime });
        var property = GetTextMarkupProperty(target, mode);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(BoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A provider installed after built-in binding registration remains effective and removable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredBindingRetainsLaterInstanceProvider()
    {
        var target = new TextBlock();
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding { Source = BoundText, Mode = BindingMode.OneTime });
        var property = GetTextMarkupProperty(target, XamlWriterMode.Expression);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(BoundText);
            var provided = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => property.Value);
            await Assert.That(provided is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
            await Assert.That(property.Value).IsEqualTo(BoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Multi-binding expressions retain their evaluated value in registered-only mode.</summary>
    /// <param name="mode">The XAML writing mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(XamlWriterMode.Value)]
    [Arguments(XamlWriterMode.Expression)]
    public async Task MultiBindingUsesRegisteredConverter(XamlWriterMode mode)
    {
        var (target, _) = CreateMultiBindingTarget();
        var property = GetTextMarkupProperty(target, mode);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(MultiBoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A provider added after multi-binding registration remains effective and removable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredMultiBindingRetainsLaterInstanceProvider()
    {
        var (target, expression) = CreateMultiBindingTarget();
        var property = GetTextMarkupProperty(target, XamlWriterMode.Expression);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(MultiBoundText);
            var provided = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => property.Value);
            await Assert.That(provided is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
            await Assert.That(property.Value).IsEqualTo(MultiBoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Priority-binding expressions retain their evaluated value in registered-only mode.</summary>
    /// <param name="mode">The XAML writing mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(XamlWriterMode.Value)]
    [Arguments(XamlWriterMode.Expression)]
    public async Task PriorityBindingUsesRegisteredConverter(XamlWriterMode mode)
    {
        var (target, _) = CreatePriorityBindingTarget();
        var property = GetTextMarkupProperty(target, mode);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(PriorityBoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A provider added after priority-binding registration remains effective and removable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredPriorityBindingRetainsLaterInstanceProvider()
    {
        var (target, expression) = CreatePriorityBindingTarget();
        var property = GetTextMarkupProperty(target, XamlWriterMode.Expression);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(PriorityBoundText);
            var provided = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => property.Value);
            await Assert.That(provided is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
            await Assert.That(property.Value).IsEqualTo(PriorityBoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A template-binding expression converts to its original extension in registered-only mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateBindingUsesRegisteredConverter()
    {
        var extension = new TemplateBindingExtension(Control.BackgroundProperty);
        var expression = (TemplateBindingExpression)extension.ProvideValue(null!);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            var result = ElementPropertyMethod(MarkupConversionMethod).Invoke(null, [typeof(object), expression, null, false]);
            await Assert.That(result).IsSameReferenceAs(extension);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>General markup conversion registers a built-in binding expression as well.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneralConversionRegistersBindingExpression()
    {
        var target = new TextBlock();
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding { Source = BoundText, Mode = BindingMode.OneTime });
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            var result = ElementPropertyMethod(MarkupConversionMethod).Invoke(null, [typeof(object), expression, null, false]);
            await Assert.That(result).IsSameReferenceAs(expression);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An instance provider can override and restore the built-in template-binding converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredTemplateBindingRetainsLaterInstanceProvider()
    {
        var extension = new TemplateBindingExtension(Control.BackgroundProperty);
        var expression = (TemplateBindingExpression)extension.ProvideValue(null!);
        var method = ElementPropertyMethod(MarkupConversionMethod);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(method.Invoke(null, [typeof(object), expression, null, false])).IsSameReferenceAs(extension);
            var provided = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => method.Invoke(null, [typeof(object), expression, null, false]));
            await Assert.That(provided is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
            await Assert.That(method.Invoke(null, [typeof(object), expression, null, false])).IsSameReferenceAs(extension);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Compiled bindings retain their value in registered-only writing mode.</summary>
    /// <param name="nonvisual">Whether the target is a nonvisual content element.</param>
    /// <param name="mode">The XAML writing mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, XamlWriterMode.Value)]
    [Arguments(false, XamlWriterMode.Expression)]
    [Arguments(true, XamlWriterMode.Value)]
    [Arguments(true, XamlWriterMode.Expression)]
    public async Task CompiledBindingUsesRegisteredConverter(bool nonvisual, XamlWriterMode mode)
    {
        var (target, _) = CreateCompiledBindingTarget(nonvisual);
        var property = GetTextMarkupProperty(target, mode);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(BoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A compiled binding keeps a later instance converter and restores its default afterward.</summary>
    /// <param name="nonvisual">Whether the target is a nonvisual content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisteredCompiledBindingRetainsLaterInstanceProvider(bool nonvisual)
    {
        var (target, expression) = CreateCompiledBindingTarget(nonvisual);
        var property = GetTextMarkupProperty(target, XamlWriterMode.Expression);
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(property.Value).IsEqualTo(BoundText);
            var provided = WithProvider(expression, new ExtensionConverter(), reflectionEnabled: false, () => property.Value);
            await Assert.That(provided is DynamicResourceExtension { ResourceKey: Marker }).IsTrue();
            await Assert.That(property.Value).IsEqualTo(BoundText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A markup extension's constructor information uses its instance-specific converter.</summary>
    /// <param name="reflectionEnabled">Whether reflection-based discovery is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructorArgumentsUseInstanceProvider(bool reflectionEnabled)
    {
        var value = new ProbeExtension("initial");
        var markup = MarkupWriter.GetMarkupObjectFor(value);
        object?[] arguments = [value, null, null];
        var method = markup.GetType().GetMethod("TryGetConstructorInfoArguments", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var found = WithProvider(value, new ConstructorConverter(), reflectionEnabled, () => (bool)method.Invoke(markup, arguments)!);
        await Assert.That(found).IsEqualTo(!reflectionEnabled);
        if (reflectionEnabled)
        {
            return;
        }

        var enumerator = ((ICollection)arguments[2]!).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsEqualTo("initial");
        await Assert.That(enumerator.MoveNext()).IsFalse();
    }

    /// <summary>Creates a text element with a two-source multi-binding.</summary>
    /// <returns>The target and its binding expression.</returns>
    private static (TextBlock Target, BindingExpressionBase Expression) CreateMultiBindingTarget()
    {
        var target = new TextBlock();
        var binding = new MultiBinding { StringFormat = "{0} / {1}" };
        binding.Bindings.Add(new Binding { Source = "north", Mode = BindingMode.OneTime });
        binding.Bindings.Add(new Binding { Source = "south", Mode = BindingMode.OneTime });
        return (target, target.SetBinding(TextBlock.TextProperty, binding));
    }

    /// <summary>Creates a text element whose priority binding uses its fallback child.</summary>
    /// <returns>The target and its binding expression.</returns>
    private static (TextBlock Target, BindingExpressionBase Expression) CreatePriorityBindingTarget()
    {
        var target = new TextBlock();
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding("Missing") { Source = new(), Mode = BindingMode.OneTime });
        binding.Bindings.Add(new Binding { Source = PriorityBoundText, Mode = BindingMode.OneTime });
        return (target, target.SetBinding(TextBlock.TextProperty, binding));
    }

    /// <summary>Creates a visual or nonvisual target with an explicitly sourced compiled binding.</summary>
    /// <param name="nonvisual">Whether to use a content element.</param>
    /// <returns>The target and its binding expression.</returns>
    private static (DependencyObject Target, BindingExpressionBase Expression) CreateCompiledBindingTarget(bool nonvisual)
    {
        DependencyObject target = nonvisual ? new Run() : new TextBlock();
        var property = nonvisual ? Run.TextProperty : TextBlock.TextProperty;
        var binding = CompiledBinding.Create<string, string>(static value => new(value), null, null);
        binding.Source = BoundText;
        binding.Mode = BindingMode.OneTime;
        return (target, BindingOperations.SetBinding(target, property, binding));
    }

    /// <summary>Finds the probe's name property in the writer's descriptors.</summary>
    /// <param name="target">The probe instance.</param>
    /// <returns>The markup property, or null when the provider omits it.</returns>
    private static MarkupProperty? FindPropertyProbeName(PropertyProbe target)
    {
        foreach (var property in MarkupWriter.GetMarkupObjectFor(target).Properties)
        {
            if (property.Name == nameof(PropertyProbe.Name))
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Gets a text property's markup description before changing the discovery switch.</summary>
    /// <param name="target">The bound text object.</param>
    /// <param name="mode">The requested writing mode.</param>
    /// <returns>The markup property.</returns>
    private static MarkupProperty GetTextMarkupProperty(object target, XamlWriterMode mode)
    {
        var manager = new XamlDesignerSerializationManager(null!) { XamlWriterMode = mode };
        foreach (var item in MarkupWriter.GetMarkupObjectFor(target, manager).Properties)
        {
            if (item.Name == nameof(TextBlock.Text))
            {
                _ = item.DependencyProperty;
                return item;
            }
        }

        throw new InvalidOperationException("The text property was not serialized.");
    }

    /// <summary>Invokes a nonpublic production serializer helper.</summary>
    /// <param name="name">The method name.</param>
    /// <returns>The production method.</returns>
    private static MethodInfo ElementPropertyMethod(string name) => typeof(MarkupWriter).Assembly
        .GetType("System.Windows.Markup.Primitives.ElementProperty", throwOnError: true)!.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Runs a check with a converter provider installed on one instance.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="instance">The instance receiving the provider.</param>
    /// <param name="converter">The registered-only converter.</param>
    /// <param name="reflectionEnabled">Whether reflection-based discovery is enabled.</param>
    /// <param name="action">The check to run.</param>
    /// <returns>The check result.</returns>
    private static T WithProvider<T>(object instance, TypeConverter converter, bool reflectionEnabled, Func<T> action)
    {
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, instance);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, reflectionEnabled);
            return action();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
            TypeDescriptor.RemoveProvider(provider, instance);
        }
    }

    /// <summary>A model used to observe writer property discovery.</summary>
    public sealed class PropertyProbe
    {
        /// <summary>Gets or sets the value exposed by the property provider.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>Provides different property sets to reflection and registered discovery.</summary>
    /// <param name="parent">The previous instance provider.</param>
    /// <param name="property">The registered property descriptor.</param>
    private sealed class PropertyProbeProvider(TypeDescriptionProvider parent, PropertyDescriptor property) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) =>
            new PropertyProbeDescriptor(parent.GetTypeDescriptor(objectType, instance)!, property);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) =>
            new PropertyProbeDescriptor(parent.GetTypeDescriptorFromRegisteredType(objectType, instance)!, property);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Returns the property only through registered discovery.</summary>
    /// <param name="parent">The previous descriptor.</param>
    /// <param name="property">The registered property descriptor.</param>
    private sealed class PropertyProbeDescriptor(ICustomTypeDescriptor parent, PropertyDescriptor property) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetProperties() => PropertyDescriptorCollection.Empty;

        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetPropertiesFromRegisteredType() => new([property]);
    }

    /// <summary>A markup extension with one constructor argument.</summary>
    /// <param name="value">The constructor value.</param>
    private sealed class ProbeExtension(string value) : MarkupExtension
    {
        /// <summary>Gets the constructor value.</summary>
        public string Value { get; } = value;

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => this;
    }

    /// <summary>Converts the supplied value into a recognizable markup extension.</summary>
    private sealed class ExtensionConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(MarkupExtension);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => new DynamicResourceExtension(Marker);
    }

    /// <summary>Converts a markup extension into its constructor description.</summary>
    private sealed class ConstructorConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(InstanceDescriptor);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            new InstanceDescriptor(typeof(ProbeExtension).GetConstructor([typeof(string)])!, new object[] { ((ProbeExtension)value!).Value });
    }

    /// <summary>Exposes distinct reflection and registered converter paths.</summary>
    /// <param name="converter">The converter exposed by registered discovery.</param>
    private sealed class ProbeProvider(TypeConverter converter) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new ProbeDescriptor(new TypeConverter());

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Returns the supplied converter for both descriptor APIs.</summary>
    /// <param name="converter">The descriptor converter.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }
}
