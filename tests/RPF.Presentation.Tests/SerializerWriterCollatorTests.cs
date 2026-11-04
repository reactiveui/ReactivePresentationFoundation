// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF collator contract and virtual dispatch.</summary>
public sealed class SerializerWriterCollatorTests
{
    /// <summary>The number of write overloads receiving a visual.</summary>
    private const int VisualCallCount = 6;

    /// <summary>The number of write overloads receiving a ticket.</summary>
    private const int TicketCallCount = 3;

    /// <summary>The number of write overloads receiving state.</summary>
    private const int StateCallCount = 2;

    /// <summary>The expected sequence of invoked operations.</summary>
    private static readonly string[] ExpectedCalls =
    [
        "Begin", "Write", "WriteTicket", "WriteAsync", "WriteAsyncState",
        "WriteAsyncTicket", "WriteAsyncTicketState", "Cancel", "CancelAsync", "End",
    ];

    /// <summary>The collator exposes the WPF constructor and abstract methods.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContractHasWpfSignatures()
    {
        var type = typeof(SerializerWriterCollator);
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var signatures = new (string Name, Type[] Parameters)[]
        {
            (nameof(SerializerWriterCollator.BeginBatchWrite), []),
            (nameof(SerializerWriterCollator.Cancel), []),
            (nameof(SerializerWriterCollator.CancelAsync), []),
            (nameof(SerializerWriterCollator.EndBatchWrite), []),
            (nameof(SerializerWriterCollator.Write), [typeof(Visual)]),
            (nameof(SerializerWriterCollator.Write), [typeof(Visual), typeof(PrintTicket)]),
            (nameof(SerializerWriterCollator.WriteAsync), [typeof(Visual)]),
            (nameof(SerializerWriterCollator.WriteAsync), [typeof(Visual), typeof(object)]),
            (nameof(SerializerWriterCollator.WriteAsync), [typeof(Visual), typeof(PrintTicket)]),
            (nameof(SerializerWriterCollator.WriteAsync), [typeof(Visual), typeof(PrintTicket), typeof(object)]),
        };

        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsFamily).IsTrue();
        await Assert.That(methods.Length).IsEqualTo(signatures.Length);
        foreach (var (name, parameters) in signatures)
        {
            var method = type.GetMethod(name, parameters);
            await Assert.That(method).IsNotNull();
            await Assert.That(method!.IsAbstract).IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        }
    }

    /// <summary>All overloads dispatch independently with the supplied arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallsDispatchToEachOverride()
    {
        RecordingCollator recording = new();
        SerializerWriterCollator collator = recording;
        DrawingVisual visual = new();
        PrintTicket ticket = new();
        object state = new();

        collator.BeginBatchWrite();
        collator.Write(visual);
        collator.Write(visual, ticket);
        collator.WriteAsync(visual);
        collator.WriteAsync(visual, state);
        collator.WriteAsync(visual, ticket);
        collator.WriteAsync(visual, ticket, state);
        collator.Cancel();
        collator.CancelAsync();
        collator.EndBatchWrite();

        await Assert.That(recording.Calls).IsEquivalentTo(ExpectedCalls);
        await Assert.That(recording.Visuals.Count).IsEqualTo(VisualCallCount);
        foreach (var actual in recording.Visuals)
        {
            await Assert.That(ReferenceEquals(actual, visual)).IsTrue();
        }

        await Assert.That(recording.Tickets.Count).IsEqualTo(TicketCallCount);
        foreach (var actual in recording.Tickets)
        {
            await Assert.That(ReferenceEquals(actual, ticket)).IsTrue();
        }

        await Assert.That(recording.States.Count).IsEqualTo(StateCallCount);
        foreach (var actual in recording.States)
        {
            await Assert.That(ReferenceEquals(actual, state)).IsTrue();
        }
    }

    /// <summary>Records abstract dispatch without implementing a production serializer.</summary>
    private sealed class RecordingCollator : SerializerWriterCollator
    {
        /// <summary>Gets the invoked operations.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the supplied visuals.</summary>
        public List<Visual> Visuals { get; } = [];

        /// <summary>Gets the supplied tickets.</summary>
        public List<PrintTicket> Tickets { get; } = [];

        /// <summary>Gets the supplied state objects.</summary>
        public List<object> States { get; } = [];

        public override void BeginBatchWrite() => Calls.Add("Begin");

        public override void Cancel() => Calls.Add("Cancel");

        public override void CancelAsync() => Calls.Add("CancelAsync");

        public override void EndBatchWrite() => Calls.Add("End");

        public override void Write(Visual visual) => Record("Write", visual);

        public override void Write(Visual visual, PrintTicket printTicket) => Record("WriteTicket", visual, printTicket);

        public override void WriteAsync(Visual visual) => Record("WriteAsync", visual);

        public override void WriteAsync(Visual visual, object userState) => Record("WriteAsyncState", visual, state: userState);

        public override void WriteAsync(Visual visual, PrintTicket printTicket) => Record("WriteAsyncTicket", visual, printTicket);

        public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState) => Record("WriteAsyncTicketState", visual, printTicket, userState);

        /// <summary>Records an operation and its arguments.</summary>
        /// <param name="call">The invoked operation.</param>
        /// <param name="visual">The supplied visual.</param>
        /// <param name="ticket">The supplied ticket, if any.</param>
        /// <param name="state">The supplied state, if any.</param>
        private void Record(string call, Visual visual, PrintTicket? ticket = null, object? state = null)
        {
            Calls.Add(call);
            Visuals.Add(visual);
            if (ticket is not null)
            {
                Tickets.Add(ticket);
            }

            if (state is null)
            {
                return;
            }

            States.Add(state);
        }
    }
}
