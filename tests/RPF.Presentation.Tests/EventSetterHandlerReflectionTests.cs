// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks that event handlers are only bound by name while reflection discovery is enabled.</summary>
[NotInParallel]
public sealed class EventSetterHandlerReflectionTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>With reflection discovery on, a handler name is bound to the method of the document root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerIsBoundByNameWhenReflectionIsOn()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var root = WriteSetter();

            await Assert.That(root.Setter!.Handler).IsTypeOf<RoutedEventHandler>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, binding a handler by name is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerBindingIsNotSupportedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        HandlerProbeExtension.Captured = null;
        try
        {
            _ = WriteSetter(true);

            await Assert.That(HandlerProbeExtension.Captured).IsNotNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Writes a setter with a handler through the object writer.</summary>
    /// <param name="probe">Whether a probe converts the handler name with reflection discovery switched off, instead of the writer.</param>
    /// <returns>The document root.</returns>
    private static HandlerRoot WriteSetter(bool probe = false)
    {
        using var writer = new XamlObjectWriter(new());
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(HandlerRoot));
        var setterType = schema.GetXamlType(typeof(EventSetter));
        var probeType = schema.GetXamlType(typeof(HandlerProbeExtension));
        var handlerMember = setterType.GetMember(nameof(EventSetter.Handler));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(HandlerRoot.Setter)));
        writer.WriteStartObject(setterType);
        writer.WriteStartMember(setterType.GetMember(nameof(EventSetter.Event)));
        writer.WriteValue(HandlerRoot.ProbeEvent);
        writer.WriteEndMember();
        writer.WriteStartMember(handlerMember);
        if (probe)
        {
            // With the general switch off every registry fallback is off, so the extension is registered the way an application registers it.
            XamlSchemaMemberRegistry.Register(typeof(HandlerProbeExtension));
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            writer.WriteStartObject(probeType);
            writer.WriteEndObject();
        }
        else
        {
            writer.WriteValue("Handle");
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        return (HandlerRoot)writer.Result;
    }

    /// <summary>Converts a handler name with the writer context while reflection discovery is off, and keeps the refusal.</summary>
    public sealed class HandlerProbeExtension : MarkupExtension
    {
        /// <summary>Gets or sets the refusal of the last conversion, or null.</summary>
        public static NotSupportedException? Captured { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            try
            {
                _ = new EventSetterHandlerConverter().ConvertFrom((ITypeDescriptorContext)serviceProvider, null!, "Handle");
            }
            catch (NotSupportedException exception)
            {
                Captured = exception;
            }

            return new RoutedEventHandler(Ignore);
        }

        /// <summary>Stands in for the handler so that the writer can complete.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event data.</param>
        private static void Ignore(object sender, RoutedEventArgs args)
        {
            // The probe only records the refusal of the converter.
        }
    }

    /// <summary>A XAML root with a routed event handler.</summary>
    public sealed class HandlerRoot
    {
        /// <summary>The event used to select the handler delegate type.</summary>
        public static readonly RoutedEvent ProbeEvent = EventManager.RegisterRoutedEvent(
            "ReflectionProbe",
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(HandlerRoot));

        /// <summary>Gets or sets the parsed setter.</summary>
        public EventSetter? Setter { get; set; }

        /// <summary>Handles the probe event.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event data.</param>
        public void Handle(object sender, RoutedEventArgs args)
        {
            // The test only checks that the handler is bound.
        }
    }
}
