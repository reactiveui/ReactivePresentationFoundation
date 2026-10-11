// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Printing;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies serializer writer and factory contracts and subclass dispatch.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class SerializerWriterTests
{
    /// <summary>The number of declared writer methods, including event accessors.</summary>
    private const int WriterMethodCount = 41;

    /// <summary>The number of declared factory methods, including property getters.</summary>
    private const int FactoryMethodCount = 5;

    /// <summary>The number of print tickets accepted by the collator factory.</summary>
    private const int CollatorTicketCount = 2;

    /// <summary>The WPF payload types.</summary>
    private static readonly Type[] PayloadTypes =
    [
        typeof(Visual), typeof(DocumentPaginator), typeof(FixedPage),
        typeof(FixedDocument), typeof(FixedDocumentSequence),
    ];

    /// <summary>The WPF writer events.</summary>
    private static readonly (string Name, Type Handler)[] EventTypes =
    [
        ("WritingPrintTicketRequired", typeof(WritingPrintTicketRequiredEventHandler)),
        ("WritingProgressChanged", typeof(WritingProgressChangedEventHandler)),
        ("WritingCompleted", typeof(WritingCompletedEventHandler)),
        ("WritingCancelled", typeof(WritingCancelledEventHandler)),
    ];

    /// <summary>Every writer method and event matches the abstract WPF contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterHasExactAbstractContract()
    {
        var type = typeof(SerializerWriter);
        var constructor = type.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsFamily).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(WriterMethodCount);
        foreach (var payload in PayloadTypes)
        {
            await AssertMethod(nameof(SerializerWriter.Write), typeof(void), [payload]);
            await AssertMethod(nameof(SerializerWriter.Write), typeof(void), [payload, typeof(PrintTicket)]);
            await AssertMethod(nameof(SerializerWriter.WriteAsync), typeof(void), [payload]);
            await AssertMethod(nameof(SerializerWriter.WriteAsync), typeof(void), [payload, typeof(PrintTicket)]);
            await AssertMethod(nameof(SerializerWriter.WriteAsync), typeof(void), [payload, typeof(object)]);
            await AssertMethod(nameof(SerializerWriter.WriteAsync), typeof(void), [payload, typeof(PrintTicket), typeof(object)]);
        }

        await AssertMethod(nameof(SerializerWriter.CancelAsync), typeof(void), []);
        await AssertMethod(nameof(SerializerWriter.CreateVisualsCollator), typeof(SerializerWriterCollator), []);
        await AssertMethod(nameof(SerializerWriter.CreateVisualsCollator), typeof(SerializerWriterCollator), [typeof(PrintTicket), typeof(PrintTicket)]);
        await Assert.That(type.GetEvents().Length).IsEqualTo(EventTypes.Length);
        foreach (var (name, handler) in EventTypes)
        {
            var notification = type.GetEvent(name);
            await Assert.That(notification).IsNotNull();
            await Assert.That(notification!.EventHandlerType).IsEqualTo(handler);
            await Assert.That(notification.AddMethod!.IsAbstract).IsTrue();
            await Assert.That(notification.RemoveMethod!.IsAbstract).IsTrue();
        }
    }

    /// <summary>Each overload forwards its exact content, ticket and state to the implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterDispatchesEveryOverload()
    {
        RecordingWriter recording = new();
        SerializerWriter writer = recording;
        PrintTicket ticket = new();
        object state = new();
        object[] payloads = [new DrawingVisual(), new FixedDocument().DocumentPaginator, new FixedPage(), new FixedDocument(), new FixedDocumentSequence()];
        for (var index = 0; index < PayloadTypes.Length; index++)
        {
            var payload = payloads[index];
            var payloadType = PayloadTypes[index];
            var calls = new (string Name, Type[] Types, object[] Arguments)[]
            {
                (nameof(SerializerWriter.Write), [payloadType], [payload]),
                (nameof(SerializerWriter.Write), [payloadType, typeof(PrintTicket)], [payload, ticket]),
                (nameof(SerializerWriter.WriteAsync), [payloadType], [payload]),
                (nameof(SerializerWriter.WriteAsync), [payloadType, typeof(object)], [payload, state]),
                (nameof(SerializerWriter.WriteAsync), [payloadType, typeof(PrintTicket)], [payload, ticket]),
                (nameof(SerializerWriter.WriteAsync), [payloadType, typeof(PrintTicket), typeof(object)], [payload, ticket, state]),
            };
            foreach (var (name, types, arguments) in calls)
            {
                _ = typeof(SerializerWriter).GetMethod(name, types)!.Invoke(writer, arguments);
                await Assert.That(recording.Operation).IsEqualTo(name);
                await Assert.That(recording.PayloadType).IsEqualTo(payloadType);
                await Assert.That(recording.Arguments.Length).IsEqualTo(arguments.Length);
                for (var argumentIndex = 0; argumentIndex < arguments.Length; argumentIndex++)
                {
                    await Assert.That(ReferenceEquals(recording.Arguments[argumentIndex], arguments[argumentIndex])).IsTrue();
                }
            }
        }

        writer.CancelAsync();
        await Assert.That(recording.Operation).IsEqualTo(nameof(SerializerWriter.CancelAsync));
        var collator = writer.CreateVisualsCollator();
        await Assert.That(ReferenceEquals(collator, recording.Collator)).IsTrue();
        await Assert.That(recording.Operation).IsEqualTo(nameof(SerializerWriter.CreateVisualsCollator));
        await Assert.That(recording.Arguments.Length).IsEqualTo(0);
        collator = writer.CreateVisualsCollator(ticket, ticket);
        await Assert.That(ReferenceEquals(collator, recording.Collator)).IsTrue();
        await Assert.That(recording.Arguments.Length).IsEqualTo(CollatorTicketCount);
        await Assert.That(ReferenceEquals(recording.Arguments[0], ticket)).IsTrue();
        await Assert.That(ReferenceEquals(recording.Arguments[1], ticket)).IsTrue();
    }

    /// <summary>Abstract event accessors dispatch without retaining subscribers in the base.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WriterDispatchesEventSubscriptions()
    {
        RecordingWriter recording = new();
        SerializerWriter writer = recording;
        foreach (var (name, handlerType) in EventTypes)
        {
            var notification = typeof(SerializerWriter).GetEvent(name)!;
            var handler = Delegate.CreateDelegate(handlerType, typeof(SerializerWriterTests).GetMethod(nameof(ReceiveEvent), BindingFlags.NonPublic | BindingFlags.Static)!);
            notification.AddEventHandler(writer, handler);
            await Assert.That(recording.Operation).IsEqualTo($"Add{name}");
            await Assert.That(ReferenceEquals(recording.Arguments[0], handler)).IsTrue();
            notification.RemoveEventHandler(writer, handler);
            await Assert.That(recording.Operation).IsEqualTo($"Remove{name}");
            await Assert.That(ReferenceEquals(recording.Arguments[0], handler)).IsTrue();
        }
    }

    /// <summary>The factory metadata and stream dispatch match the WPF interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryHasExactContractAndForwardsOutputStream()
    {
        var type = typeof(ISerializerFactory);
        await Assert.That(type.IsInterface).IsTrue();
        var properties = new (string Name, Type Type)[]
        {
            ("DisplayName", typeof(string)), ("ManufacturerName", typeof(string)),
            ("ManufacturerWebsite", typeof(Uri)), ("DefaultFileExtension", typeof(string)),
        };
        await Assert.That(type.GetProperties().Length).IsEqualTo(properties.Length);
        await Assert.That(type.GetMethods().Length).IsEqualTo(FactoryMethodCount);
        foreach (var (name, propertyType) in properties)
        {
            var property = type.GetProperty(name);
            await Assert.That(property).IsNotNull();
            await Assert.That(property!.PropertyType).IsEqualTo(propertyType);
            await Assert.That(property.CanWrite).IsFalse();
        }

        var method = type.GetMethod("CreateSerializerWriter", [typeof(Stream)]);
        await Assert.That(method).IsNotNull();
        await Assert.That(method!.ReturnType).IsEqualTo(typeof(SerializerWriter));
        RecordingFactory recording = new();
        ISerializerFactory factory = recording;
        await using MemoryStream stream = new();
        await Assert.That(ReferenceEquals(factory.CreateSerializerWriter(stream), recording.Writer)).IsTrue();
        await Assert.That(ReferenceEquals(recording.Stream, stream)).IsTrue();
        await Assert.That(factory.DisplayName).IsEqualTo("Recording serializer");
        await Assert.That(factory.ManufacturerName).IsEqualTo("RPF");
        await Assert.That(factory.ManufacturerWebsite).IsEqualTo(new("https://example.com/"));
        await Assert.That(factory.DefaultFileExtension).IsEqualTo(".record");
        await Assert.That(stream.CanWrite).IsTrue();
    }

    /// <summary>Asserts one abstract method signature.</summary>
    /// <param name="name">The method name.</param>
    /// <param name="returnType">The required return type.</param>
    /// <param name="parameters">The parameter types.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertMethod(string name, Type returnType, Type[] parameters)
    {
        var method = typeof(SerializerWriter).GetMethod(name, parameters);
        await Assert.That(method).IsNotNull();
        await Assert.That(method!.IsAbstract).IsTrue();
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
    }

    /// <summary>Receives any writer event in accessor dispatch tests.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    private static void ReceiveEvent(object sender, EventArgs args)
    {
        _ = sender;
        _ = args;
    }

    /// <summary>Records factory dispatch.</summary>
    private sealed class RecordingFactory : ISerializerFactory
    {
        /// <summary>Gets the writer returned by this factory.</summary>
        public RecordingWriter Writer { get; } = new();

        /// <summary>Gets the caller's output stream.</summary>
        public Stream? Stream { get; private set; }

        /// <summary>Gets the serializer display name.</summary>
        public string DisplayName => "Recording serializer";

        /// <summary>Gets the serializer manufacturer.</summary>
        public string ManufacturerName => "RPF";

        /// <summary>Gets the serializer manufacturer website.</summary>
        public Uri ManufacturerWebsite => new("https://example.com/");

        /// <summary>Gets the default output extension.</summary>
        public string DefaultFileExtension => ".record";

        /// <summary>Creates the recording writer for the specified output stream.</summary>
        /// <param name="stream">The caller's output stream.</param>
        /// <returns>The stable recording writer.</returns>
        public SerializerWriter CreateSerializerWriter(Stream stream)
        {
            Stream = stream;
            return Writer;
        }
    }

    /// <summary>Records each abstract writer dispatch independently.</summary>
    private sealed class RecordingWriter : SerializerWriter
    {
        public override event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
        {
            add => Record("AddWritingPrintTicketRequired", null, [value]);
            remove => Record("RemoveWritingPrintTicketRequired", null, [value]);
        }

        public override event WritingProgressChangedEventHandler WritingProgressChanged
        {
            add => Record("AddWritingProgressChanged", null, [value]);
            remove => Record("RemoveWritingProgressChanged", null, [value]);
        }

        public override event WritingCompletedEventHandler WritingCompleted
        {
            add => Record("AddWritingCompleted", null, [value]);
            remove => Record("RemoveWritingCompleted", null, [value]);
        }

        public override event WritingCancelledEventHandler WritingCancelled
        {
            add => Record("AddWritingCancelled", null, [value]);
            remove => Record("RemoveWritingCancelled", null, [value]);
        }

        /// <summary>Gets the batch writer returned by both factory overrides.</summary>
        public SerializerWriterCollator Collator { get; } = new RecordingCollator();

        /// <summary>Gets the last invoked operation.</summary>
        public string? Operation { get; private set; }

        /// <summary>Gets the declared payload type.</summary>
        public Type? PayloadType { get; private set; }

        /// <summary>Gets the original invocation arguments.</summary>
        public object[] Arguments { get; private set; } = [];

        public override void Write(Visual visual) => Record(nameof(SerializerWriter.Write), typeof(Visual), [visual]);

        public override void Write(Visual visual, PrintTicket printTicket) => Record(nameof(SerializerWriter.Write), typeof(Visual), [visual, printTicket]);

        public override void Write(DocumentPaginator documentPaginator) => Record(nameof(SerializerWriter.Write), typeof(DocumentPaginator), [documentPaginator]);

        public override void Write(DocumentPaginator documentPaginator, PrintTicket printTicket) => Record(nameof(SerializerWriter.Write), typeof(DocumentPaginator), [documentPaginator, printTicket]);

        public override void Write(FixedPage fixedPage) => Record(nameof(SerializerWriter.Write), typeof(FixedPage), [fixedPage]);

        public override void Write(FixedPage fixedPage, PrintTicket printTicket) => Record(nameof(SerializerWriter.Write), typeof(FixedPage), [fixedPage, printTicket]);

        public override void Write(FixedDocument fixedDocument) => Record(nameof(SerializerWriter.Write), typeof(FixedDocument), [fixedDocument]);

        public override void Write(FixedDocument fixedDocument, PrintTicket printTicket) => Record(nameof(SerializerWriter.Write), typeof(FixedDocument), [fixedDocument, printTicket]);

        public override void Write(FixedDocumentSequence fixedDocumentSequence) => Record(nameof(SerializerWriter.Write), typeof(FixedDocumentSequence), [fixedDocumentSequence]);

        public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
            Record(nameof(SerializerWriter.Write), typeof(FixedDocumentSequence), [fixedDocumentSequence, printTicket]);

        public override void WriteAsync(Visual visual) => Record(nameof(SerializerWriter.WriteAsync), typeof(Visual), [visual]);

        public override void WriteAsync(Visual visual, object userState) => Record(nameof(SerializerWriter.WriteAsync), typeof(Visual), [visual, userState]);

        public override void WriteAsync(Visual visual, PrintTicket printTicket) => Record(nameof(SerializerWriter.WriteAsync), typeof(Visual), [visual, printTicket]);

        public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState) => Record(nameof(SerializerWriter.WriteAsync), typeof(Visual), [visual, printTicket, userState]);

        public override void WriteAsync(DocumentPaginator documentPaginator) => Record(nameof(SerializerWriter.WriteAsync), typeof(DocumentPaginator), [documentPaginator]);

        public override void WriteAsync(DocumentPaginator documentPaginator, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(DocumentPaginator), [documentPaginator, userState]);

        public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(DocumentPaginator), [documentPaginator, printTicket]);

        public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(DocumentPaginator), [documentPaginator, printTicket, userState]);

        public override void WriteAsync(FixedPage fixedPage) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedPage), [fixedPage]);

        public override void WriteAsync(FixedPage fixedPage, object userState) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedPage), [fixedPage, userState]);

        public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedPage), [fixedPage, printTicket]);

        public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(FixedPage), [fixedPage, printTicket, userState]);

        public override void WriteAsync(FixedDocument fixedDocument) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocument), [fixedDocument]);

        public override void WriteAsync(FixedDocument fixedDocument, object userState) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocument), [fixedDocument, userState]);

        public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocument), [fixedDocument, printTicket]);

        public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocument), [fixedDocument, printTicket, userState]);

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence) => Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocumentSequence), [fixedDocumentSequence]);

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocumentSequence), [fixedDocumentSequence, userState]);

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocumentSequence), [fixedDocumentSequence, printTicket]);

        public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket, object userState) =>
            Record(nameof(SerializerWriter.WriteAsync), typeof(FixedDocumentSequence), [fixedDocumentSequence, printTicket, userState]);

        public override void CancelAsync() => Record(nameof(SerializerWriter.CancelAsync), null, []);

        public override SerializerWriterCollator CreateVisualsCollator()
        {
            Record(nameof(SerializerWriter.CreateVisualsCollator), null, []);
            return Collator;
        }

        public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT, PrintTicket documentPT)
        {
            Record(nameof(SerializerWriter.CreateVisualsCollator), null, [documentSequencePT, documentPT]);
            return Collator;
        }

        /// <summary>Records an invocation without changing supplied arguments.</summary>
        /// <param name="operation">The invoked operation.</param>
        /// <param name="payloadType">The declared content type.</param>
        /// <param name="arguments">The original arguments.</param>
        private void Record(string operation, Type? payloadType, object[] arguments)
        {
            Operation = operation;
            PayloadType = payloadType;
            Arguments = arguments;
        }
    }

    /// <summary>Supplies a stable batch writer returned by the factory overrides.</summary>
    private sealed class RecordingCollator : SerializerWriterCollator
    {
        public override void BeginBatchWrite()
        {
        }

        public override void Cancel()
        {
        }

        public override void CancelAsync()
        {
        }

        public override void EndBatchWrite()
        {
        }

        public override void Write(Visual visual) => _ = visual;

        public override void Write(Visual visual, PrintTicket printTicket)
        {
            _ = visual;
            _ = printTicket;
        }

        public override void WriteAsync(Visual visual) => Write(visual);

        public override void WriteAsync(Visual visual, object userState)
        {
            _ = visual;
            _ = userState;
        }

        public override void WriteAsync(Visual visual, PrintTicket printTicket) => Write(visual, printTicket);

        public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState)
        {
            _ = visual;
            _ = printTicket;
            _ = userState;
        }
    }
}
