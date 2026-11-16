// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Sockets;
using RPF.Wayland.Protocol;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Tests;

/// <summary>Checks the drag-and-drop requests and events of the data device, data source and data offer.</summary>
public sealed class DragDropProtocolTests
{
    /// <summary>The size of a request header.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The size of one argument word.</summary>
    private const int WordBytes = 4;

    /// <summary>The shift of the size within the second header word.</summary>
    private const int SizeShift = 16;

    /// <summary>The object id of the offer the server announces.</summary>
    private const uint OfferId = 0xFF000001;

    /// <summary>The id of the surface that the drag enters.</summary>
    private const uint SurfaceId = 7;

    /// <summary>The serial of the enter event.</summary>
    private const uint EnterSerial = 41;

    /// <summary>The serial of the button press that starts a drag.</summary>
    private const uint ButtonSerial = 99;

    /// <summary>The horizontal position of the drag in the surface.</summary>
    private const double PositionX = 12.5;

    /// <summary>The vertical position of the drag in the surface.</summary>
    private const double PositionY = 30.25;

    /// <summary>The time of a motion event.</summary>
    private const uint MotionTime = 1234;

    /// <summary>The wl_data_device start_drag request opcode.</summary>
    private const int StartDragOpcode = 0;

    /// <summary>The wl_data_device events.</summary>
    private const int DataOfferEvent = 0;

    /// <summary>The wl_data_device enter event opcode.</summary>
    private const int EnterEvent = 1;

    /// <summary>The wl_data_device leave event opcode.</summary>
    private const int LeaveEvent = 2;

    /// <summary>The wl_data_device motion event opcode.</summary>
    private const int MotionEvent = 3;

    /// <summary>The wl_data_device drop event opcode.</summary>
    private const int DropEvent = 4;

    /// <summary>The wl_data_device selection event opcode.</summary>
    private const int SelectionEvent = 5;

    /// <summary>The plain text MIME type.</summary>
    private const string PlainMime = "text/plain";

    /// <summary>The index of the first argument word of a request, after the two header words.</summary>
    private const int FirstArgument = 2;

    /// <summary>The index of the second argument word of a request.</summary>
    private const int SecondArgument = 3;

    /// <summary>The index of the third argument word of a request.</summary>
    private const int ThirdArgument = 4;

    /// <summary>The index of the fourth argument word of a request.</summary>
    private const int FourthArgument = 5;

    /// <summary>The wl_data_source set_actions request opcode.</summary>
    private const int SourceSetActionsOpcode = 2;

    /// <summary>The wl_data_offer finish request opcode.</summary>
    private const int OfferFinishOpcode = 3;

    /// <summary>The wl_data_offer set_actions request opcode.</summary>
    private const int OfferSetActionsOpcode = 4;

    /// <summary>The wl_data_offer event that announces a MIME type.</summary>
    private const int OfferMimeEvent = 0;

    /// <summary>The wl_data_offer source_actions event opcode.</summary>
    private const int SourceActionsEvent = 1;

    /// <summary>The wl_data_offer action event opcode.</summary>
    private const int SelectedActionEvent = 2;

    /// <summary>The wl_data_source target event opcode.</summary>
    private const int TargetEvent = 0;

    /// <summary>The wl_data_source dnd_drop_performed event opcode.</summary>
    private const int DropPerformedEvent = 3;

    /// <summary>The wl_data_source dnd_finished event opcode.</summary>
    private const int FinishedEvent = 4;

    /// <summary>The wl_data_source action event opcode.</summary>
    private const int SourceActionEvent = 5;

    /// <summary>The number of MIME types the offer announces.</summary>
    private const int TwoMimeTypes = 2;

    /// <summary>The number of words of the start_drag request.</summary>
    private const int StartDragWords = 4;

    /// <summary>The number of words of the set_actions request of the offer.</summary>
    private const int SetActionsWords = 2;

    /// <summary>A start_drag request carries the source, the origin surface, the icon surface and the serial of the button press.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task StartDragWritesSourceOriginIconAndSerial()
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        var source = new WlDataSource(connection);
        device.StartDrag(source, SurfaceId, 0, ButtonSerial);
        var written = connection.Writer.Written.ToArray();
        await Assert.That(written.Length).IsEqualTo(HeaderBytes + (StartDragWords * WordBytes));
        await AssertHeader(written, device.Id, StartDragOpcode, HeaderBytes + (StartDragWords * WordBytes));
        await Assert.That(Word(written, FirstArgument)).IsEqualTo(source.Id);
        await Assert.That(Word(written, SecondArgument)).IsEqualTo(SurfaceId);
        await Assert.That(Word(written, ThirdArgument)).IsEqualTo(0U);
        await Assert.That(Word(written, FourthArgument)).IsEqualTo(ButtonSerial);
    }

    /// <summary>A drag of this client without a source writes a null source.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task StartDragWithoutASourceWritesANullObject()
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        device.StartDrag(null, SurfaceId, 0, ButtonSerial);
        await Assert.That(Word(connection.Writer.Written.ToArray(), FirstArgument)).IsEqualTo(0U);
    }

    /// <summary>The source announces the actions it allows.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SourceSetActionsWritesTheMask()
    {
        using var connection = NewConnection();
        var source = new WlDataSource(connection);
        source.SetActions(DragActions.Copy | DragActions.Move);
        var written = connection.Writer.Written.ToArray();
        await AssertHeader(written, source.Id, SourceSetActionsOpcode, HeaderBytes + WordBytes);
        await Assert.That(Word(written, FirstArgument)).IsEqualTo(DragActions.Copy | DragActions.Move);
    }

    /// <summary>The offer accepts a MIME type, refuses with a null type, announces its actions and finishes.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OfferWritesAcceptSetActionsAndFinish()
    {
        using var connection = NewConnection();
        var offer = new WlDataOffer(connection, OfferId);
        offer.Accept(EnterSerial, PlainMime);
        var accepted = connection.Writer.Written.ToArray();
        var acceptedLength = accepted.Length;
        offer.Accept(EnterSerial, null);
        offer.SetActions(DragActions.Copy | DragActions.Move, DragActions.Move);
        offer.Finish();
        var written = connection.Writer.Written.ToArray();
        await AssertHeader(written, OfferId, 0, acceptedLength);
        await Assert.That(Word(written, FirstArgument)).IsEqualTo(EnterSerial);
        await Assert.That(Word(written, SecondArgument)).IsEqualTo(PlainMime.Length + 1U);
        var refusal = written.AsSpan(acceptedLength).ToArray();
        await AssertHeader(refusal, OfferId, 0, HeaderBytes + (SetActionsWords * WordBytes));
        await Assert.That(Word(refusal, SecondArgument)).IsEqualTo(0U);
        var actions = refusal.AsSpan(HeaderBytes + (SetActionsWords * WordBytes)).ToArray();
        await AssertHeader(actions, OfferId, OfferSetActionsOpcode, HeaderBytes + (SetActionsWords * WordBytes));
        await Assert.That(Word(actions, FirstArgument)).IsEqualTo(DragActions.Copy | DragActions.Move);
        await Assert.That(Word(actions, SecondArgument)).IsEqualTo(DragActions.Move);
        var finish = actions.AsSpan(HeaderBytes + (SetActionsWords * WordBytes)).ToArray();
        await AssertHeader(finish, OfferId, OfferFinishOpcode, HeaderBytes);
    }

    /// <summary>The offer records the MIME types, the actions of the source and the action the compositor selected.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OfferRecordsMimeTypesAndActions()
    {
        using var connection = NewConnection();
        var offer = new WlDataOffer(connection, OfferId);
        uint changed = 0;
        offer.ActionChanged = action => changed = action;
        Dispatch(offer, OfferMimeEvent, static w => w.WriteString(PlainMime));
        Dispatch(offer, OfferMimeEvent, static w => w.WriteString("text/uri-list"));
        Dispatch(offer, SourceActionsEvent, static w => w.WriteUInt(DragActions.Copy | DragActions.Move));
        Dispatch(offer, SelectedActionEvent, static w => w.WriteUInt(DragActions.Move));
        await Assert.That(offer.MimeTypes.Count).IsEqualTo(TwoMimeTypes);
        await Assert.That(offer.MimeTypes[1]).IsEqualTo("text/uri-list");
        await Assert.That(offer.SourceActions).IsEqualTo(DragActions.Copy | DragActions.Move);
        await Assert.That(offer.SelectedAction).IsEqualTo(DragActions.Move);
        await Assert.That(changed).IsEqualTo(DragActions.Move);
    }

    /// <summary>The device reports the enter, motion, drop and leave events of a drag with the offer of the enter event.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DeviceReportsTheEventsOfADrag()
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        var log = new List<string>();
        WlDataOffer? entered = null;
        device.DragEntered = (serial, surface, x, y, offer) =>
        {
            entered = offer;
            log.Add($"enter {serial} {surface} {x} {y}");
        };
        device.DragMoved = (time, x, y) => log.Add($"motion {time} {x} {y}");
        device.Dropped = () => log.Add("drop");
        device.DragLeft = () => log.Add("leave");
        Dispatch(device, DataOfferEvent, static w => w.WriteUInt(OfferId));
        Dispatch(
            device,
            EnterEvent,
            static w =>
            {
                w.WriteUInt(EnterSerial);
                w.WriteUInt(SurfaceId);
                w.WriteFixed(PositionX);
                w.WriteFixed(PositionY);
                w.WriteUInt(OfferId);
            });
        Dispatch(
            device,
            MotionEvent,
            static w =>
            {
                w.WriteUInt(MotionTime);
                w.WriteFixed(PositionX);
                w.WriteFixed(PositionY);
            });
        Dispatch(device, DropEvent, static _ => { });
        Dispatch(device, LeaveEvent, static _ => { });
        await Assert.That(string.Join("|", log)).IsEqualTo("enter 41 7 12.5 30.25|motion 1234 12.5 30.25|drop|leave");
        await Assert.That(entered?.Id).IsEqualTo(OfferId);
        await Assert.That(device.DragOffer?.Id).IsEqualTo(OfferId);
    }

    /// <summary>A selection event during a drag keeps the offer of the drag, and ending the drag destroys it once.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SelectionDoesNotDestroyTheOfferOfTheDrag()
    {
        using var connection = NewConnection();
        var device = connection.Add(new WlDataDevice(connection));
        Dispatch(device, DataOfferEvent, static w => w.WriteUInt(OfferId));
        Dispatch(
            device,
            EnterEvent,
            static w =>
            {
                w.WriteUInt(EnterSerial);
                w.WriteUInt(SurfaceId);
                w.WriteFixed(0);
                w.WriteFixed(0);
                w.WriteUInt(OfferId);
            });
        Dispatch(device, DataOfferEvent, static w => w.WriteUInt(OfferId + 1));
        Dispatch(device, SelectionEvent, static w => w.WriteUInt(OfferId + 1));
        var before = connection.Writer.Length;
        await Assert.That(device.DragOffer?.Id).IsEqualTo(OfferId);
        device.EndDrag();
        device.EndDrag();
        await Assert.That(device.DragOffer).IsNull();
        await Assert.That(connection.Writer.Length - before).IsEqualTo(HeaderBytes);
    }

    /// <summary>The source reports the target, the action, the drop and the end of the drag, and stays silent once it is destroyed.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SourceReportsTheEventsOfADrag()
    {
        using var connection = NewConnection();
        var source = new WlDataSource(connection);
        var log = new List<string>();
        source.Targeted = mime => log.Add($"target {mime ?? "none"}");
        source.ActionSelected = action => log.Add($"action {action}");
        source.DropPerformed = () => log.Add("drop");
        source.Finished = () => log.Add("finished");
        Dispatch(source, TargetEvent, static w => w.WriteString(PlainMime));
        Dispatch(source, TargetEvent, static w => w.WriteNullString());
        Dispatch(source, SourceActionEvent, static w => w.WriteUInt(DragActions.Move));
        Dispatch(source, DropPerformedEvent, static _ => { });
        Dispatch(source, FinishedEvent, static _ => { });
        source.Destroy();
        Dispatch(source, FinishedEvent, static _ => { });
        await Assert.That(string.Join("|", log)).IsEqualTo("target text/plain|target none|action 2|drop|finished");
    }

    /// <summary>Creates a connection that is not connected to a compositor.</summary>
    /// <returns>The connection.</returns>
    private static WaylandConnection NewConnection() => new(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp));

    /// <summary>Reads a word of a written request.</summary>
    /// <param name="bytes">The request bytes.</param>
    /// <param name="index">The index of the word, where words 0 and 1 are the header.</param>
    /// <returns>The word.</returns>
    private static uint Word(byte[] bytes, int index) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(index * WordBytes));

    /// <summary>Checks the object id, the opcode and the size of the first request.</summary>
    /// <param name="bytes">The request bytes.</param>
    /// <param name="id">The expected object id.</param>
    /// <param name="opcode">The expected opcode.</param>
    /// <param name="size">The expected size of the request.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertHeader(byte[] bytes, uint id, int opcode, int size)
    {
        await Assert.That(Word(bytes, 0)).IsEqualTo(id);
        await Assert.That(Word(bytes, 1)).IsEqualTo(((uint)size << SizeShift) | (uint)opcode);
    }

    /// <summary>Delivers an event whose body is written by a method.</summary>
    /// <param name="target">The object that receives the event.</param>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="write">The method that writes the body.</param>
    private static void Dispatch(WaylandObject target, int opcode, Action<WireWriter> write)
    {
        var writer = new WireWriter();
        writer.Begin(target.Id, opcode);
        write(writer);
        writer.End();
        var reader = new WireReader(writer.Written[HeaderBytes..]);
        target.Dispatch(opcode, ref reader);
    }
}
