// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Linux.AtSpi;

/// <summary>
/// The Linux accessibility backend: it gives every node an AT-SPI object path and sends the AT-SPI event signals on the accessibility bus. Every
/// method runs on the UI thread, which is the only thread that releases nodes, so reading a node's path needs no lock. Messages are written into
/// pooled buffers and nothing is allocated per event.
/// </summary>
[DebuggerDisplay("AtSpiBackend: {BusName}")]
internal sealed class AtSpiBackend : IAccessibilityBackend
{
    /// <summary>The signal for a property change.</summary>
    private const string PropertyChangeSignal = "PropertyChange";

    /// <summary>The live region priority of a message that waits for the speech in progress.</summary>
    private const int PolitePriority = 1;

    /// <summary>The live region priority of a message that interrupts speech.</summary>
    private const int AssertivePriority = 2;

    /// <summary>The property name for a changed name.</summary>
    private const string NameProperty = "accessible-name";

    /// <summary>The property name for a changed description.</summary>
    private const string DescriptionProperty = "accessible-description";

    /// <summary>The property name for a changed role.</summary>
    private const string RoleProperty = "accessible-role";

    /// <summary>The property name for a changed range value.</summary>
    private const string ValueProperty = "accessible-value";

    /// <summary>The connection the signals are sent on.</summary>
    private readonly ProtocolBus _connection;

    /// <summary>The nodes the signals are about, set when the mirror attaches.</summary>
    private NodeStore? _store;

    /// <summary>Initializes a new instance of the <see cref="AtSpiBackend"/> class.</summary>
    /// <param name="connection">The connection the signals are sent on.</param>
    internal AtSpiBackend(ProtocolBus connection) => _connection = connection;

    /// <summary>Gets the unique name of the backend's connection, which references to nodes carry.</summary>
    internal string BusName => _connection.UniqueName ?? string.Empty;

    /// <summary>Gets or sets the identifier the registry gave the application.</summary>
    internal int ApplicationId { get; set; } = Environment.ProcessId;

    /// <inheritdoc/>
    public void Attach(NodeStore store) => _store = store;

    /// <inheritdoc/>
    public object? CreateTag(uint id, bool isRoot) =>
        isRoot ? AtSpiNames.RootPath : string.Create(CultureInfo.InvariantCulture, $"{AtSpiNames.ObjectPrefix}/{id}");

    /// <inheritdoc/>
    public void Changed(int slot, in AccessibleChangeSet changes, ref NodeData node)
    {
        var kinds = changes.Kinds;
        if (kinds == AccessibleChangeKinds.None)
        {
            return;
        }

        if ((kinds & AccessibleChangeKinds.Name) != 0)
        {
            SendString(slot, AtSpiNames.ObjectEventInterface, PropertyChangeSignal, NameProperty, 0, 0, node.Name);
        }

        if ((kinds & AccessibleChangeKinds.Description) != 0)
        {
            SendString(slot, AtSpiNames.ObjectEventInterface, PropertyChangeSignal, DescriptionProperty, 0, 0, node.Description);
        }

        if ((kinds & AccessibleChangeKinds.Role) != 0)
        {
            SendString(slot, AtSpiNames.ObjectEventInterface, PropertyChangeSignal, RoleProperty, 0, 0, AtSpiRoles.NameOf(AtSpiRoles.Of(_store!, slot)));
        }

        if ((kinds & AccessibleChangeKinds.States) != 0)
        {
            StatesChanged(slot, changes.OldStates, node.States);
        }

        if ((kinds & AccessibleChangeKinds.Text) != 0)
        {
            TextChanged(slot, changes.OldText, node.Text);
        }

        ChangedContent(slot, kinds, ref node);
    }

    /// <inheritdoc/>
    public void ChildrenChanged(int parentSlot, bool added, int index, object? childTag)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, PathOf(_store!, parentSlot), AtSpiNames.ObjectEventInterface, "ChildrenChanged", AtSpiNames.EventSignature);
            writer.WriteString(added ? "add" : "remove");
            writer.WriteInt32(index);
            writer.WriteInt32(0);
            writer.WriteSignature("(so)");
            writer.WriteStructureStart();
            writer.WriteString(BusName);
            writer.WriteObjectPath((string)childTag!);
            WriteEmptyProperties(ref writer);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <inheritdoc/>
    public void WindowActivity(int slot, bool active) =>
        SendNumber(slot, AtSpiNames.WindowEventInterface, active ? "Activate" : "Deactivate", string.Empty, 0);

    /// <inheritdoc/>
    public void WindowLifetime(int slot, bool created) =>
        SendNumber(slot, AtSpiNames.WindowEventInterface, created ? "Create" : "Destroy", string.Empty, 0);

    /// <inheritdoc/>
    public void FocusMoved(int slot) => SendNumber(slot, AtSpiNames.FocusEventInterface, "Focus", string.Empty, 0);

    /// <inheritdoc/>
    public void Announcement(int slot, string message, bool assertive) =>
        SendString(slot, AtSpiNames.ObjectEventInterface, "Announcement", string.Empty, assertive ? AssertivePriority : PolitePriority, 0, message);

    /// <summary>Gets the object path of a node. The caller holds the store lock, or runs on the UI thread.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The path, which the backend made when the node was created.</returns>
    internal static string PathOf(NodeStore store, int slot) => (string)store.At(slot).Tag!;

    /// <summary>Writes the empty property dictionary that ends every event.</summary>
    /// <param name="writer">The writer.</param>
    private static void WriteEmptyProperties(ref MessageWriter writer)
    {
        var properties = writer.WriteDictionaryStart();
        writer.WriteDictionaryEnd(properties);
    }

    /// <summary>Sends the events for the caret, the selection and the value.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="kinds">The kinds of change.</param>
    /// <param name="node">The node's data after the refresh.</param>
    private void ChangedContent(int slot, AccessibleChangeKinds kinds, ref NodeData node)
    {
        if ((kinds & AccessibleChangeKinds.Caret) != 0)
        {
            SendNumber(slot, AtSpiNames.ObjectEventInterface, "TextCaretMoved", string.Empty, node.Caret);
        }

        if ((kinds & AccessibleChangeKinds.Selection) != 0)
        {
            SendNumber(slot, AtSpiNames.ObjectEventInterface, "TextSelectionChanged", string.Empty, 0);
        }

        if ((kinds & AccessibleChangeKinds.Value) == 0)
        {
            return;
        }

        SendDouble(slot, ValueProperty, node.Current);
    }

    /// <summary>Sends one state change for each announced state that differs.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="before">The earlier state set.</param>
    /// <param name="after">The later state set.</param>
    private void StatesChanged(int slot, AccessibleStates before, AccessibleStates after)
    {
        var difference = before ^ after;
        var next = 0;
        while ((next = AtSpiStateMap.NextChanged(difference, next, out var name, out var neutral)) >= 0)
        {
            SendNumber(slot, AtSpiNames.ObjectEventInterface, "StateChanged", name, 0, (after & neutral) != 0 ? 1 : 0);
        }
    }

    /// <summary>Sends the delete and insert events that turn one text into another.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="before">The earlier text.</param>
    /// <param name="after">The later text.</param>
    private void TextChanged(int slot, string? before, string? after)
    {
        var oldText = before.AsSpan();
        var newText = after.AsSpan();
        var prefix = oldText.CommonPrefixLength(newText);
        var suffix = TextSegmenter.CommonSuffixLength(oldText[prefix..], newText[prefix..]);
        var deleted = oldText[prefix..^suffix];
        var inserted = newText[prefix..^suffix];
        if (!deleted.IsEmpty)
        {
            SendSpan(slot, "delete", prefix, deleted.Length, deleted);
        }

        if (inserted.IsEmpty)
        {
            return;
        }

        SendSpan(slot, "insert", prefix, inserted.Length, inserted);
    }

    /// <summary>Sends a text change event whose payload is a slice of text.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="detail">"insert" or "delete".</param>
    /// <param name="offset">Where the change starts.</param>
    /// <param name="length">How many characters changed.</param>
    /// <param name="text">The text that was inserted or deleted.</param>
    private void SendSpan(int slot, string detail, int offset, int length, ReadOnlySpan<char> text)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, PathOf(_store!, slot), AtSpiNames.ObjectEventInterface, "TextChanged", AtSpiNames.EventSignature);
            writer.WriteString(detail);
            writer.WriteInt32(offset);
            writer.WriteInt32(length);
            writer.WriteVariantString(text);
            WriteEmptyProperties(ref writer);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sends an event whose payload is a string.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="interfaceName">The signal's interface.</param>
    /// <param name="member">The signal's name.</param>
    /// <param name="detail">The detail string.</param>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <param name="text">The payload.</param>
    private void SendString(int slot, string interfaceName, string member, string detail, int first, int second, string text)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, PathOf(_store!, slot), interfaceName, member, AtSpiNames.EventSignature);
            writer.WriteString(detail);
            writer.WriteInt32(first);
            writer.WriteInt32(second);
            writer.WriteVariantString(text);
            WriteEmptyProperties(ref writer);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sends an event whose payload is a number.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="interfaceName">The signal's interface.</param>
    /// <param name="member">The signal's name.</param>
    /// <param name="detail">The detail string.</param>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    private void SendNumber(int slot, string interfaceName, string member, string detail, int first, int second = 0)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, PathOf(_store!, slot), interfaceName, member, AtSpiNames.EventSignature);
            writer.WriteString(detail);
            writer.WriteInt32(first);
            writer.WriteInt32(second);
            writer.WriteVariantInt32(0);
            WriteEmptyProperties(ref writer);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sends a property change whose value is a double.</summary>
    /// <param name="slot">The node.</param>
    /// <param name="property">The property name.</param>
    /// <param name="value">The new value.</param>
    private void SendDouble(int slot, string property, double value)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, PathOf(_store!, slot), AtSpiNames.ObjectEventInterface, PropertyChangeSignal, AtSpiNames.EventSignature);
            writer.WriteString(property);
            writer.WriteInt32(0);
            writer.WriteInt32(0);
            writer.WriteVariantDouble(value);
            WriteEmptyProperties(ref writer);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
