// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies event setter handler conversion and its parser boundary.</summary>
public sealed class EventSetterHandlerConverterTests
{
    /// <summary>The canonical WPF context parameter name.</summary>
    private const string ContextParameter = "typeDescriptorContext";

    /// <summary>The root method name used for handler lookup.</summary>
    private const string HandlerName = "Handler";

    /// <summary>The routed event metadata identifies the canonical framework converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedEventMetadataSuppliesEventSetterConverter()
    {
        var attribute = typeof(RoutedEvent).GetCustomAttribute<TypeConverterAttribute>();
        var member = System.Windows.Markup.XamlReader.GetWpfSchemaContext()
            .GetXamlType(typeof(EventSetter)).GetMember(nameof(EventSetter.Event));
        await Assert.That(attribute!.ConverterTypeName).IsEqualTo(
            "System.Windows.Markup.RoutedEventConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null");
        await Assert.That(member.TypeConverter.ConverterType).IsEqualTo(typeof(RoutedEventConverter));
    }

    /// <summary>Click is a registered bubbling event with its WPF owner and handler type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonClickEventHasRegisteredMetadata()
    {
        var click = ButtonBase.ClickEvent;
        await Assert.That(click.Name).IsEqualTo("Click");
        await Assert.That(click.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(click.HandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(click.OwnerType).IsEqualTo(typeof(ButtonBase));
        await Assert.That(EventManager.GetRoutedEventsForOwner(typeof(Button))).Contains(click);
    }

    /// <summary>Only strings are supported as inputs and no destination type is supported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConversionCapabilitiesMatchWpf()
    {
        var converter = new EventSetterHandlerConverter();
        await Assert.That(converter.CanConvertFrom(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(null, typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertFrom(null, null!)).IsFalse();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsFalse();
        await Assert.That(converter.CanConvertTo(null, null!)).IsFalse();
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null!, typeof(string))).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null!, null!)).Throws<NullReferenceException>();
    }

    /// <summary>Public override parameter names preserve the WPF named-argument contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverrideParameterNamesMatchWpf()
    {
        var type = typeof(EventSetterHandlerConverter);
        var canFrom = type.GetMethod(nameof(EventSetterHandlerConverter.CanConvertFrom), [typeof(ITypeDescriptorContext), typeof(Type)])!;
        var canTo = type.GetMethod(nameof(EventSetterHandlerConverter.CanConvertTo), [typeof(ITypeDescriptorContext), typeof(Type)])!;
        var convertFrom = type.GetMethod(nameof(EventSetterHandlerConverter.ConvertFrom), [typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object)])!;
        var convertTo = type.GetMethod(nameof(EventSetterHandlerConverter.ConvertTo), [typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object), typeof(Type)])!;
        var fromParameters = canFrom.GetParameters();
        var toParameters = canTo.GetParameters();
        var conversionFromParameters = convertFrom.GetParameters();
        var conversionToParameters = convertTo.GetParameters();
        await Assert.That(fromParameters[0].Name).IsEqualTo(ContextParameter);
        await Assert.That(fromParameters[1].Name).IsEqualTo("sourceType");
        await Assert.That(toParameters[0].Name).IsEqualTo(ContextParameter);
        await Assert.That(toParameters[1].Name).IsEqualTo("destinationType");
        await Assert.That(conversionFromParameters[0].Name).IsEqualTo(ContextParameter);
        await Assert.That(conversionFromParameters[1].Name).IsEqualTo("cultureInfo");
        await Assert.That(conversionFromParameters[2].Name).IsEqualTo("source");
        await Assert.That(conversionToParameters[0].Name).IsEqualTo(ContextParameter);
        await Assert.That(conversionToParameters[1].Name).IsEqualTo("cultureInfo");
        await Assert.That(conversionToParameters[2].Name).IsEqualTo("value");
        await Assert.That(conversionToParameters[3].Name).IsEqualTo("destinationType");
    }

    /// <summary>Null arguments and an arbitrary service context are rejected before service lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConvertFromRejectsUntrustedContexts()
    {
        var converter = new EventSetterHandlerConverter();
        var context = new UntrustedContext();
        var missingContext = await Assert.That(() => converter.ConvertFrom(null!, null!, null!)).Throws<ArgumentNullException>();
        var missingSource = await Assert.That(() => converter.ConvertFrom(context, null!, null!)).Throws<ArgumentNullException>();
        var untrusted = await Assert.That(() => converter.ConvertFrom(context, null!, "Handle")).Throws<ArgumentException>();
        var untrustedNonString = await Assert.That(() => converter.ConvertFrom(context, null!, typeof(object))).Throws<ArgumentException>();
        await Assert.That(missingContext!.ParamName).IsEqualTo(ContextParameter);
        await Assert.That(missingSource!.ParamName).IsEqualTo("source");
        await Assert.That(untrusted!.ParamName).IsEqualTo(ContextParameter);
        await Assert.That(untrustedNonString!.ParamName).IsEqualTo(ContextParameter);
        await Assert.That(context.WasQueried).IsFalse();
    }

    /// <summary>A real writer context rejects a non-string or a non-setter target using the conversion exception.</summary>
    /// <param name="nonString">Whether to pass a non-string source instead of a handler name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WriterContextRejectsUnsupportedConversion(bool nonString)
    {
        using var writer = new XamlObjectWriter(new());
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(FallbackRoot));
        var extensionType = schema.GetXamlType(typeof(FallbackProbeExtension));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(FallbackRoot.Result)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(FallbackProbeExtension.NonString)));
        writer.WriteValue(nonString);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var root = (FallbackRoot)writer.Result;
        await Assert.That(root.Result).IsTypeOf<NotSupportedException>();
    }

    /// <summary>The writer converts a whitespace-padded handler name against the document root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterBindsHandlerToRoot()
    {
        var root = WriteSetter("  Handle  ");
        await Assert.That(root.Setter).IsNotNull();
        await Assert.That(root.Setter!.Handler).IsTypeOf<RoutedEventHandler>();
        ((RoutedEventHandler)root.Setter.Handler)(root, new());
        await Assert.That(root.InvocationCount).IsEqualTo(1);
    }

    /// <summary>The writer reports an unknown handler through its normal conversion error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WriterRejectsUnknownHandler()
    {
        await Assert.That(static () => WriteSetter("MissingHandler")).Throws<XamlObjectWriterException>();
    }

    /// <summary>The WPF parser binds public and non-public root and inherited instance handlers.</summary>
    /// <param name="handler">The handler name in the XAML.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HandlerName)]
    [Arguments(" Handler ")]
    [Arguments("Inherited")]
    [Arguments("Private")]
    [Arguments("ProtectedInherited")]
    [Arguments("PrivateInherited")]
    public async Task ParseBindsInstanceHandler(string handler)
    {
        var root = ParseHandlerRoot(handler, true);
        var setter = (EventSetter)root.Style!.Setters[0];
        await Assert.That(setter.Handler.Method.Name).IsEqualTo(handler.Trim());
        await Assert.That(setter.Handler.Target).IsSameReferenceAs(root);
    }

    /// <summary>The parsed event setter handles a real button click routed through its style.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParsedEventSetterHandlesButtonClick()
    {
        var root = ParseHandlerRoot(HandlerName, true);
        var button = new Button { Style = root.Style };
        button.RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(root.RootCalls).IsEqualTo(1);
    }

    /// <summary>Static, absent, and incompatible names fail through the parser.</summary>
    /// <param name="handler">The invalid handler name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("StaticHandler")]
    [Arguments("Missing")]
    [Arguments("handler")]
    [Arguments("WrongSignature")]
    [Arguments("")]
    public async Task ParseRejectsInvalidHandler(string handler)
    {
        var error = await Assert.That(() => ParseHandlerRoot(handler, true)).Throws<System.Windows.Markup.XamlParseException>();
        await Assert.That(error!.InnerException).IsTypeOf<ArgumentException>();
    }

    /// <summary>Writing Handler before Event fails before the event provides a delegate type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseHandlerBeforeEventFails() =>
        await Assert.That(static () => ParseHandlerRoot(HandlerName, false)).Throws<NullReferenceException>();

    /// <summary>Parses a style containing a named event handler.</summary>
    /// <param name="handler">The name to parse.</param>
    /// <param name="eventFirst">Whether the event attribute precedes its handler.</param>
    /// <returns>The parsed document root.</returns>
    private static ConverterParserRoot ParseHandlerRoot(string handler, bool eventFirst)
    {
        var attributes = eventFirst ? $"Event='Click' Handler='{handler}'" : $"Handler='{handler}' Event='Click'";
        var xml = "<local:ConverterParserRoot xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests' " +
            "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<local:ConverterParserRoot.Style><Style TargetType='{x:Type Button}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
            "<EventSetter " + attributes + "/></Style></local:ConverterParserRoot.Style></local:ConverterParserRoot>";
        return (ConverterParserRoot)System.Windows.Markup.XamlReader.Parse(xml);
    }

    /// <summary>Writes a setter directly through the object writer.</summary>
    /// <param name="handlerName">The handler name to convert.</param>
    /// <returns>The document root.</returns>
    private static HandlerRoot WriteSetter(string handlerName)
    {
        using var writer = new XamlObjectWriter(new());
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(HandlerRoot));
        var setterType = schema.GetXamlType(typeof(EventSetter));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(HandlerRoot.Setter)));
        writer.WriteStartObject(setterType);
        writer.WriteStartMember(setterType.GetMember(nameof(EventSetter.Event)));
        writer.WriteValue(HandlerRoot.ProbeEvent);
        writer.WriteEndMember();
        writer.WriteStartMember(setterType.GetMember(nameof(EventSetter.Handler)));
        writer.WriteValue(handlerName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        return (HandlerRoot)writer.Result;
    }

    /// <summary>A XAML root with a routed event handler.</summary>
    public sealed class HandlerRoot
    {
        /// <summary>The event used to select the handler delegate type.</summary>
        public static readonly RoutedEvent ProbeEvent = EventManager.RegisterRoutedEvent(
            "ConverterProbe",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(HandlerRoot));

        /// <summary>Gets or sets the parsed setter.</summary>
        public EventSetter? Setter { get; set; }

        /// <summary>Gets the number of handler calls.</summary>
        public int InvocationCount { get; private set; }

        /// <summary>Handles the probe event.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event data.</param>
        public void Handle(object sender, RoutedEventArgs args) => InvocationCount++;
    }

    /// <summary>Supplies a non-setter target for a conversion service.</summary>
    public sealed class FallbackRoot
    {
        /// <summary>Gets or sets the conversion exception from the extension.</summary>
        public object? Result { get; set; }
    }

    /// <summary>Probes a converter while the real writer context is active.</summary>
    public sealed class FallbackProbeExtension : MarkupExtension
    {
        /// <summary>Gets or sets whether the input is non-string.</summary>
        public bool NonString { get; set; }

        /// <summary>Calls the converter using the current writer context.</summary>
        /// <param name="serviceProvider">The writer-provided services.</param>
        /// <returns>The conversion error.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            try
            {
                return new EventSetterHandlerConverter().ConvertFrom(
                    (ITypeDescriptorContext)serviceProvider,
                    null!,
                    NonString ? typeof(object) : HandlerName);
            }
            catch (NotSupportedException exception)
            {
                return exception;
            }
        }
    }

    /// <summary>Tracks service access on an untrusted context.</summary>
    private sealed class UntrustedContext : ITypeDescriptorContext
    {
        /// <summary>Gets whether the context was queried.</summary>
        public bool WasQueried { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            WasQueried = true;
            return null;
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // This context does not provide change notifications.
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
