// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Verifies XAML event handlers bind against the logical document root.</summary>
public sealed class XamlEventRootParityTests
{
    /// <summary>The handler method name written into XAML event members.</summary>
    private const string HandlerName = "HandleEvent";

    /// <summary>An event handler name binds to the local document root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EventHandlerNameBindsToLocalDocumentRoot()
    {
        using var writer = new XamlObjectWriter(new());
        WriteRootWithTarget(writer, HandlerName);
        var root = (EventRoot)writer.Result;
        root.Target!.Raise();
        await Assert.That(root.InvocationCount).IsEqualTo(1);
        await Assert.That(root.Target.InvocationCount).IsEqualTo(1);
    }

    /// <summary>A saved-context writer binds child events to the enclosing root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedContextChildBindsEventToEnclosingDocumentRoot()
    {
        using var parentWriter = new XamlObjectWriter(new());
        var schema = parentWriter.SchemaContext;
        var rootType = schema.GetXamlType(typeof(EventRoot));
        parentWriter.WriteStartObject(rootType);
        parentWriter.WriteStartMember(rootType.GetMember(nameof(EventRoot.Label)));
        parentWriter.WriteStartObject(schema.GetXamlType(typeof(CaptureWriterFactoryExtension)));
        parentWriter.WriteEndObject();
        parentWriter.WriteEndMember();
        parentWriter.WriteEndObject();
        var documentRoot = (EventRoot)parentWriter.Result;
        await Assert.That(documentRoot.CapturedFactory).IsNotNull();

        using var childWriter = documentRoot.CapturedFactory!.GetXamlObjectWriter(new());
        WriteRootWithTarget(childWriter, HandlerName);
        var localRoot = (EventRoot)childWriter.Result;
        await Assert.That(localRoot).IsNotSameReferenceAs(documentRoot);
        localRoot.Target!.Raise();
        await Assert.That(documentRoot.InvocationCount).IsEqualTo(1);
        await Assert.That(localRoot.InvocationCount).IsEqualTo(0);
        await Assert.That(localRoot.Target.InvocationCount).IsEqualTo(1);
    }

    /// <summary>An independent writer resolves the handler against its own root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndependentWriterBindsEventToItsOwnRoot()
    {
        using var writer = new XamlObjectWriter(new());
        WriteRootWithTarget(writer, HandlerName);
        var root = (EventRoot)writer.Result;
        root.Target!.Raise();
        await Assert.That(root.InvocationCount).IsEqualTo(1);
    }

    /// <summary>A missing handler name reports a writer error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingEventHandlerNameThrowsWriterException()
    {
        using var writer = new XamlObjectWriter(new());
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(EventRoot));
        var targetType = schema.GetXamlType(typeof(EventTarget));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(EventRoot.Target)));
        writer.WriteStartObject(targetType);
        writer.WriteStartMember(targetType.GetMember(nameof(EventTarget.Triggered)));
        writer.WriteValue("MissingHandler");
        var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        writer.Clear();
        await Assert.That(exception!.Message).Contains("Failed to create a");
        await Assert.That(exception.InnerException).IsNotNull();
    }

    /// <summary>A converterless child event sends raw text to the saved-context value hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedContextRawEventValueReachesAssignmentHookUnconverted()
    {
        using var parentWriter = new XamlObjectWriter(new());
        var schema = parentWriter.SchemaContext;
        var rootType = schema.GetXamlType(typeof(EventRoot));
        parentWriter.WriteStartObject(rootType);
        parentWriter.WriteStartMember(rootType.GetMember(nameof(EventRoot.Label)));
        parentWriter.WriteStartObject(schema.GetXamlType(typeof(CaptureWriterFactoryExtension)));
        parentWriter.WriteEndObject();
        parentWriter.WriteEndMember();
        parentWriter.WriteEndObject();
        var documentRoot = (EventRoot)parentWriter.Result;

        object? eventValue = null;
        using var childWriter = documentRoot.CapturedFactory!.GetXamlObjectWriter(new XamlObjectWriterSettings
        {
            XamlSetValueHandler = (_, args) =>
            {
                if (!args.Member.IsEvent)
                {
                    return;
                }

                eventValue = args.Value;
                args.Handled = true;
            },
        });
        WriteRootWithTarget(childWriter, HandlerName, useRawEventMember: true);

        await Assert.That(eventValue).IsTypeOf<string>();
        await Assert.That(eventValue).IsEqualTo(HandlerName);
        await Assert.That(documentRoot.InvocationCount).IsEqualTo(0);
    }

    /// <summary>An unhandled converterless event value remains raw and fails event assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnhandledRawEventValueFailsInsteadOfBindingAsDelegate()
    {
        object? eventValue = null;
        using var writer = new XamlObjectWriter(new XamlSchemaContext(), new XamlObjectWriterSettings
        {
            XamlSetValueHandler = (_, args) => eventValue = args.Member.IsEvent ? args.Value : eventValue,
        });
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(EventRoot));
        var targetType = schema.GetXamlType(typeof(EventTarget));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(EventRoot.Target)));
        writer.WriteStartObject(targetType);
        writer.WriteStartMember(new RawEventMember(typeof(EventTarget).GetEvent(nameof(EventTarget.Triggered))!, schema));
        writer.WriteValue(HandlerName);
        var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        writer.Clear();

        await Assert.That(eventValue).IsTypeOf<string>();
        await Assert.That(eventValue).IsEqualTo(HandlerName);
        await Assert.That(exception!.Message).Contains("Set property");
        await Assert.That(exception.InnerException).IsTypeOf<ArgumentException>();
    }

    /// <summary>Writes a root and target with a string-named handler.</summary>
    /// <param name="writer">The XAML writer.</param>
    /// <param name="handlerName">The handler method name.</param>
    /// <param name="useRawEventMember">Whether to use an event member without a converter.</param>
    private static void WriteRootWithTarget(XamlObjectWriter writer, string handlerName, bool useRawEventMember = false)
    {
        var schema = writer.SchemaContext;
        var rootType = schema.GetXamlType(typeof(EventRoot));
        var targetType = schema.GetXamlType(typeof(EventTarget));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(EventRoot.Target)));
        writer.WriteStartObject(targetType);
        var eventMember = useRawEventMember
            ? new RawEventMember(typeof(EventTarget).GetEvent(nameof(EventTarget.Triggered))!, schema)
            : targetType.GetMember(nameof(EventTarget.Triggered));
        writer.WriteStartMember(eventMember);
        writer.WriteValue(handlerName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Captures the enclosing root writer factory.</summary>
    public sealed class CaptureWriterFactoryExtension : MarkupExtension
    {
        /// <summary>Captures the writer factory and returns the label value.</summary>
        /// <param name="serviceProvider">Current XAML services.</param>
        /// <returns>The label value.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var root = (EventRoot)((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject;
            root.CapturedFactory = (IXamlObjectWriterFactory?)serviceProvider.GetService(typeof(IXamlObjectWriterFactory));
            return "captured";
        }
    }

    /// <summary>A root with a named event handler.</summary>
    public sealed class EventRoot
    {
        /// <summary>Gets or sets the nested target.</summary>
        public EventTarget? Target { get; set; }

        /// <summary>Gets or sets the factory-capture value.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the saved-context child factory.</summary>
        public IXamlObjectWriterFactory? CapturedFactory { get; set; }

        /// <summary>Gets the root handler invocation count.</summary>
        public int InvocationCount { get; private set; }

        /// <summary>Handles the target event.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event arguments.</param>
        public void HandleEvent(object? sender, EventArgs args) => InvocationCount++;
    }

    /// <summary>A raisable event target.</summary>
    public sealed class EventTarget
    {
        /// <summary>Occurs when the target is raised.</summary>
        public event EventHandler? Triggered;

        /// <summary>Gets the number of times this target raised its event.</summary>
        public int InvocationCount { get; private set; }

        /// <summary>Raises the event.</summary>
        public void Raise()
        {
            InvocationCount++;
            Triggered?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>A native event member without an event-string converter.</summary>
    public sealed class RawEventMember : XamlMember
    {
        /// <summary>Initializes a new instance of the <see cref="RawEventMember"/> class.</summary>
        /// <param name="eventInfo">The event represented by this member.</param>
        /// <param name="schemaContext">The schema context.</param>
        public RawEventMember(EventInfo eventInfo, XamlSchemaContext schemaContext)
            : base(eventInfo, schemaContext)
        {
        }

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter>? LookupTypeConverter() => null;
    }
}
