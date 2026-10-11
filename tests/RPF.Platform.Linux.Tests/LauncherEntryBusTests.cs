// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies the launcher entry signal and the quicklist menu over a private session bus, as a dock would see them.</summary>
public sealed class LauncherEntryBusTests
{
    /// <summary>The desktop file ID that the checks use.</summary>
    private const string DesktopId = "rpf-checks.desktop";

    /// <summary>The well-known bus name owned by the dock in the checks.</summary>
    private const string DockService = "org.rpf.TestDock";

    /// <summary>The message of a bus that is not there.</summary>
    private const string NoBus = "No bus.";

    /// <summary>The name of the event that a click raises.</summary>
    private const string Clicked = "clicked";

    /// <summary>A progress value used by the checks.</summary>
    private const double Progress = 0.4;

    /// <summary>The identifier of the item that the checks ask about.</summary>
    private const int FirstItemId = 2;

    /// <summary>The identifier of the item that the checks click.</summary>
    private const int SecondItemId = 4;

    /// <summary>The number of items in the menu of the checks: two headings and separators among them.</summary>
    private const int EntryCount = 5;

    /// <summary>The title of the first jump task.</summary>
    private const string FirstTitle = "First";

    /// <summary>The number of jump tasks that the menu events run.</summary>
    private const int ActivatedCount = 2;

    /// <summary>How long a check waits for the bus.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(15);

    /// <summary>Writes the arguments of a call.</summary>
    /// <param name="writer">The writer.</param>
    private delegate void WriteArguments(ref MessageWriter writer);

    /// <summary>The signal that tells the dock about progress arrives with the properties of the taskbar item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ProgressReachesTheDock()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var dock = await OwnedBus.ConnectAsync(daemon.Address);
        TaskCompletionSource<(string Uri, Dictionary<string, VariantValue> Properties)> seen = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = await dock.ProtocolConnection.WatchSignalAsync(
            null,
            $"{LauncherEntryMessages.PathPrefix}rpf{Environment.ProcessId}",
            LauncherEntryMessages.InterfaceName,
            LauncherEntryMessages.UpdateMember,
            static (message, _) =>
            {
                var reader = message.GetBodyReader();
                return (reader.ReadString(), reader.ReadDictionaryOfStringToVariantValue());
            },
            notification => _ = notification.HasValue && seen.TrySetResult(notification.Value),
            null,
            ObserverFlags.None,
            null);

        using LauncherEntryPublisher publisher = new(DesktopId, token => OwnedBus.ConnectAsync(daemon.Address, token));
        publisher.SetProgress(TaskbarItemProgressState.Error, Progress);
        await publisher.Completion;
        var update = await seen.Task.WaitAsync(Deadline);

        await Assert.That(update.Uri).IsEqualTo($"application://{DesktopId}");
        await Assert.That(update.Properties["progress-visible"].GetBool()).IsTrue();
        await Assert.That(update.Properties["progress"].GetDouble()).IsEqualTo(Progress);
        await Assert.That(update.Properties["urgent"].GetBool()).IsTrue();
        await Assert.That(update.Properties["count-visible"].GetBool()).IsFalse();
        await Assert.That(update.Properties.ContainsKey("quicklist")).IsFalse();
    }

    /// <summary>A publisher with no desktop file ID is switched off, and one that cannot reach the bus gives up quietly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnavailablePublisherDoesNothing()
    {
        using LauncherEntryPublisher none = new(null, static _ => throw new InvalidOperationException(NoBus));
        none.SetProgress(TaskbarItemProgressState.Normal, Progress);
        await Assert.That(none.IsAvailable).IsFalse();

        using LauncherEntryPublisher broken = new(DesktopId, static _ => throw new InvalidOperationException(NoBus));
        await Assert.That(broken.IsAvailable).IsTrue();
        broken.SetProgress(TaskbarItemProgressState.Normal, Progress);
        await broken.Completion;
        await Assert.That(broken.IsAvailable).IsFalse();
    }

    /// <summary>The jump list is readable by bus clients, but only events from the registered dock run its items.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task QuicklistMenuIsServedAndClicksRun()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var dock = await OwnedBus.ConnectAsync(daemon.Address);
        using var attacker = await OwnedBus.ConnectAsync(daemon.Address);
        await dock.ProtocolConnection.RequestNameAsync(DockService, RequestNameOptions.None);
        OwnedBus? app = null;
        using LauncherEntryPublisher publisher = new(
            DesktopId,
            async token =>
            {
                app = await OwnedBus.ConnectAsync(daemon.Address, token);
                return app;
            },
            DockService);
        List<string> ran = [];
        JumpTask first = new() { Title = FirstTitle };
        JumpTask second = new() { Title = "Second" };
        var model = DbusMenuModel.FromCategories(1, [("Projects", [first]), (null, [second, new JumpTask()])], item => ran.Add(((JumpTask)item).Title));
        publisher.SetMenu(model);
        await publisher.Completion;

        var name = app!.UniqueName!;
        var layout = await ReadLayoutAsync(dock, name);
        var label = await ReadLabelAsync(dock, name, FirstItemId);
        var eventRejected = false;
        var groupRejected = false;
        try
        {
            await SendEventAsync(attacker, name, SecondItemId, Clicked);
        }
        catch (DBusErrorReplyException)
        {
            eventRejected = true;
        }

        try
        {
            _ = await SendEventGroupAsync(attacker, name, FirstItemId, Clicked);
        }
        catch (DBusErrorReplyException)
        {
            groupRejected = true;
        }

        await SendEventAsync(dock, name, SecondItemId, Clicked);
        var unknown = await SendEventGroupAsync(dock, name, FirstItemId, Clicked);

        await Assert.That(layout.Revision).IsEqualTo(1U);
        await Assert.That(layout.RootId).IsEqualTo(0);
        await Assert.That(layout.ChildCount).IsEqualTo(EntryCount);
        await Assert.That(model.Entries.Count).IsEqualTo(EntryCount);
        await Assert.That(label).IsEqualTo(FirstTitle);
        await Assert.That(eventRejected).IsTrue();
        await Assert.That(groupRejected).IsTrue();
        await Assert.That(unknown.Length).IsEqualTo(0);
        await Assert.That(ran.Count).IsEqualTo(ActivatedCount);
        await Assert.That(ran[0]).IsEqualTo("Second");
        await Assert.That(ran[1]).IsEqualTo(FirstTitle);
    }

    /// <summary>Calls <c>GetLayout</c> of the menu of the application on the private bus.</summary>
    /// <param name="caller">The connection that calls.</param>
    /// <param name="destination">The unique name of the application.</param>
    /// <returns>The revision, the identifier of the root and the number of its children.</returns>
    private static Task<MenuLayout> ReadLayoutAsync(OwnedBus caller, string destination) => CallAsync(
        caller,
        destination,
        "GetLayout",
        "iias",
        static (ref MessageWriter writer) =>
        {
            writer.WriteInt32(0);
            writer.WriteInt32(-1);
            ReadOnlySpan<string> none = [];
            writer.WriteArray(none);
        },
        static (message, _) =>
        {
            var reader = message.GetBodyReader();
            var revision = reader.ReadUInt32();
            reader.AlignStruct();
            var id = reader.ReadInt32();
            _ = reader.ReadDictionaryOfStringToVariantValue();
            return new MenuLayout(revision, id, reader.ReadArrayOfVariantValue().Length);
        });

    /// <summary>Calls <c>GetProperty</c> for the label of an item.</summary>
    /// <param name="caller">The connection that calls.</param>
    /// <param name="destination">The unique name of the application.</param>
    /// <param name="id">The identifier of the item.</param>
    /// <returns>The label.</returns>
    private static Task<string> ReadLabelAsync(OwnedBus caller, string destination, int id) => CallAsync(
        caller,
        destination,
        "GetProperty",
        "is",
        (ref MessageWriter writer) =>
        {
            writer.WriteInt32(id);
            writer.WriteString("label");
        },
        static (message, _) => message.GetBodyReader().ReadVariantValue().GetString());

    /// <summary>Calls <c>Event</c> for an item.</summary>
    /// <param name="caller">The connection that calls.</param>
    /// <param name="destination">The unique name of the application.</param>
    /// <param name="id">The identifier of the item.</param>
    /// <param name="type">The type of the event.</param>
    /// <returns>The asynchronous call.</returns>
    private static async Task SendEventAsync(OwnedBus caller, string destination, int id, string type) => _ = await CallAsync(
        caller,
        destination,
        "Event",
        "isvu",
        (ref MessageWriter writer) =>
        {
            writer.WriteInt32(id);
            writer.WriteString(type);
            writer.WriteVariantInt32(0);
            writer.WriteUInt32(0);
        },
        static (_, _) => true);

    /// <summary>Calls <c>EventGroup</c> for an item.</summary>
    /// <param name="caller">The connection that calls.</param>
    /// <param name="destination">The unique name of the application.</param>
    /// <param name="id">The identifier of the item.</param>
    /// <param name="type">The type of the event.</param>
    /// <returns>The item identifiers the menu did not recognize.</returns>
    private static Task<int[]> SendEventGroupAsync(OwnedBus caller, string destination, int id, string type) => CallAsync(
        caller,
        destination,
        "EventGroup",
        "a(isvu)",
        (ref MessageWriter writer) =>
        {
            var events = writer.WriteArrayStart(DBusType.Struct);
            writer.WriteStructureStart();
            writer.WriteInt32(id);
            writer.WriteString(type);
            writer.WriteVariantInt32(0);
            writer.WriteUInt32(0);
            writer.WriteArrayEnd(events);
        },
        static (message, _) => message.GetBodyReader().ReadArrayOfInt32());

    /// <summary>Calls a method of the menu of the application on the private bus.</summary>
    /// <typeparam name="T">The type of the reply.</typeparam>
    /// <param name="caller">The connection that calls.</param>
    /// <param name="destination">The unique name of the application.</param>
    /// <param name="member">The member to call.</param>
    /// <param name="signature">The signature of the arguments.</param>
    /// <param name="write">Writes the arguments.</param>
    /// <param name="read">Reads the reply.</param>
    /// <returns>The reply.</returns>
    private static async Task<T> CallAsync<T>(OwnedBus caller, string destination, string member, string signature, WriteArguments write, MessageValueReader<T> read)
    {
        var protocol = caller.ProtocolConnection;
        MessageBuffer message;
        var writer = protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(destination, DbusMenuHandler.MenuPath, DbusMenuHandler.InterfaceName, member, signature);
            write(ref writer);
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        return await protocol.CallMethodAsync(message, read).WaitAsync(Deadline);
    }

    /// <summary>What <c>GetLayout</c> answered.</summary>
    /// <param name="Revision">The revision of the layout.</param>
    /// <param name="RootId">The identifier of the root item.</param>
    /// <param name="ChildCount">The number of children of the root.</param>
    private sealed record MenuLayout(uint Revision, int RootId, int ChildCount);
}
