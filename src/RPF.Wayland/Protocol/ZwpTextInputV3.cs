// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Speaks the zwp_text_input_v3 protocol for one seat: it sends the state of the focused text field and receives preedit and commit events.</summary>
internal sealed class ZwpTextInputV3 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The enable request opcode.</summary>
    private const int EnableRequest = 1;

    /// <summary>The disable request opcode.</summary>
    private const int DisableRequest = 2;

    /// <summary>The set_surrounding_text request opcode.</summary>
    private const int SetSurroundingTextRequest = 3;

    /// <summary>The set_text_change_cause request opcode.</summary>
    private const int SetTextChangeCauseRequest = 4;

    /// <summary>The set_content_type request opcode.</summary>
    private const int SetContentTypeRequest = 5;

    /// <summary>The set_cursor_rectangle request opcode.</summary>
    private const int SetCursorRectangleRequest = 6;

    /// <summary>The commit request opcode.</summary>
    private const int CommitRequest = 7;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 0;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 1;

    /// <summary>The preedit_string event opcode.</summary>
    private const int PreeditStringEvent = 2;

    /// <summary>The commit_string event opcode.</summary>
    private const int CommitStringEvent = 3;

    /// <summary>The delete_surrounding_text event opcode.</summary>
    private const int DeleteSurroundingTextEvent = 4;

    /// <summary>The done event opcode.</summary>
    private const int DoneEvent = 5;

    /// <summary>Whether the object was destroyed.</summary>
    private bool _destroyed;

    /// <summary>Initializes a new instance of the <see cref="ZwpTextInputV3"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZwpTextInputV3(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when text input focus enters a surface, with the surface id.</summary>
    internal Action<uint>? Entered { get; set; }

    /// <summary>Gets or sets the handler called when text input focus leaves a surface, with the surface id.</summary>
    internal Action<uint>? Left { get; set; }

    /// <summary>Gets or sets the handler called with the pending preedit text and the cursor begin and end in UTF-8 bytes, -1 for a hidden cursor.</summary>
    internal Action<string, int, int>? PreeditReceived { get; set; }

    /// <summary>Gets or sets the handler called with the pending commit text.</summary>
    internal Action<string>? CommitReceived { get; set; }

    /// <summary>Gets or sets the handler called with the pending number of UTF-8 bytes to delete before and after the cursor.</summary>
    internal Action<uint, uint>? DeleteReceived { get; set; }

    /// <summary>Gets or sets the handler called when the pending state is complete, with the serial that the compositor knows.</summary>
    internal Action<uint>? Done { get; set; }

    /// <summary>Gets the number of commit requests that were sent, which is the serial that a current done event carries.</summary>
    internal uint CommitCount { get; private set; }

    /// <summary>Asks the compositor to start text input on the focused surface.</summary>
    internal void Enable()
    {
        var writer = Request(EnableRequest);
        writer.End();
    }

    /// <summary>Asks the compositor to stop text input.</summary>
    internal void Disable()
    {
        var writer = Request(DisableRequest);
        writer.End();
    }

    /// <summary>Sends the text around the cursor.</summary>
    /// <param name="text">The text, at most 4000 bytes of UTF-8.</param>
    /// <param name="cursor">The cursor position in UTF-8 bytes.</param>
    /// <param name="anchor">The selection anchor position in UTF-8 bytes.</param>
    internal void SetSurroundingText(string text, int cursor, int anchor)
    {
        var writer = Request(SetSurroundingTextRequest);
        writer.WriteString(text);
        writer.WriteInt(cursor);
        writer.WriteInt(anchor);
        writer.End();
    }

    /// <summary>Tells the compositor why the surrounding text changed.</summary>
    /// <param name="cause">Zero when the input method changed it, one for any other cause.</param>
    internal void SetTextChangeCause(uint cause)
    {
        var writer = Request(SetTextChangeCauseRequest);
        writer.WriteUInt(cause);
        writer.End();
    }

    /// <summary>Sends the kind of text that the field takes.</summary>
    /// <param name="hint">The content hint flags.</param>
    /// <param name="purpose">The content purpose.</param>
    internal void SetContentType(uint hint, uint purpose)
    {
        var writer = Request(SetContentTypeRequest);
        writer.WriteUInt(hint);
        writer.WriteUInt(purpose);
        writer.End();
    }

    /// <summary>Sends the rectangle of the cursor in surface coordinates.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetCursorRectangle(int x, int y, int width, int height)
    {
        var writer = Request(SetCursorRectangleRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Applies the state that was sent since the last commit.</summary>
    internal void Commit()
    {
        CommitCount++;
        var writer = Request(CommitRequest);
        writer.End();
    }

    /// <summary>Destroys the object and drops its handlers.</summary>
    internal void Destroy()
    {
        if (_destroyed)
        {
            return;
        }

        _destroyed = true;
        Entered = null;
        Left = null;
        PreeditReceived = null;
        CommitReceived = null;
        DeleteReceived = null;
        Done = null;
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (_destroyed)
        {
            return;
        }

        _ = opcode switch
        {
            EnterEvent => Notify(Entered, ref body),
            LeaveEvent => Notify(Left, ref body),
            PreeditStringEvent => AnnouncePreedit(ref body),
            CommitStringEvent => AnnounceCommit(ref body),
            DeleteSurroundingTextEvent => AnnounceDelete(ref body),
            DoneEvent => Notify(Done, ref body),
            _ => false,
        };
    }

    /// <summary>Reads an event that has one object id or serial argument and passes it to a handler.</summary>
    /// <param name="handler">The handler, or null.</param>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool Notify(Action<uint>? handler, ref WireReader body)
    {
        handler?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a commit_string event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceCommit(ref WireReader body)
    {
        CommitReceived?.Invoke(Encoding.UTF8.GetString(body.ReadString()));
        return true;
    }

    /// <summary>Reads a delete_surrounding_text event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDelete(ref WireReader body)
    {
        DeleteReceived?.Invoke(body.ReadUInt(), body.ReadUInt());
        return true;
    }

    /// <summary>Reads a preedit_string event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnouncePreedit(ref WireReader body)
    {
        var text = Encoding.UTF8.GetString(body.ReadString());
        var begin = body.ReadInt();
        var end = body.ReadInt();
        PreeditReceived?.Invoke(text, begin, end);
        return true;
    }
}
