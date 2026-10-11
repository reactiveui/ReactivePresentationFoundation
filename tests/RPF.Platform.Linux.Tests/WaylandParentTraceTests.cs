// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Text.RegularExpressions;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks native Wayland parentage using the compositor's protocol trace.</summary>
public sealed partial class WaylandParentTraceTests
{
    /// <summary>The title of the expected owner.</summary>
    private const string ParentTitle = "RPF Wayland active secondary";

    /// <summary>The title of the expected chooser.</summary>
    private const string ChildTitle = "RPF active Wayland owner test";

    /// <summary>The Wayland surface interface.</summary>
    private const string Surface = "wl_surface";

    /// <summary>The xdg surface interface.</summary>
    private const string XdgSurface = "xdg_surface";

    /// <summary>The xdg toplevel interface.</summary>
    private const string Toplevel = "xdg_toplevel";

    /// <summary>The foreign exporter interface.</summary>
    private const string Exporter = "zxdg_exporter_v2";

    /// <summary>The foreign exported object interface.</summary>
    private const string Exported = "zxdg_exported_v2";

    /// <summary>The foreign importer interface.</summary>
    private const string Importer = "zxdg_importer_v2";

    /// <summary>The foreign imported object interface.</summary>
    private const string Imported = "zxdg_imported_v2";

    /// <summary>A synthetic trace with a synthetic handle.</summary>
    private const string ValidTrace = """
        wl_compositor#5.create_surface(new id wl_surface#18)
        xdg_wm_base#7.get_xdg_surface(new id xdg_surface#19, wl_surface#18)
        xdg_surface#19.get_toplevel(new id xdg_toplevel#20)
        xdg_toplevel#20.set_title("RPF Wayland active secondary")
        zxdg_exporter_v2#29.export_toplevel(new id zxdg_exported_v2#30, wl_surface#18)
         -> zxdg_exported_v2#30.handle("synthetic-handle")
        wl_compositor#5.create_surface(new id wl_surface#9)
        zxdg_importer_v2#15.import_toplevel(new id zxdg_imported_v2#35, "synthetic-handle")
        xdg_wm_base#30.get_xdg_surface(new id xdg_surface#36, wl_surface#9)
        xdg_surface#36.get_toplevel(new id xdg_toplevel#37)
        zxdg_imported_v2#35.set_parent_of(wl_surface#9)
        xdg_toplevel#37.set_title("RPF active Wayland owner test")
        """;

    /// <summary>Accepts a complete, uniquely identifiable parent relationship.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompleteTraceProvesParentage() => await Assert.That(ProvesParentage(ValidTrace)).IsTrue();

    /// <summary>Rejects a different exported parent surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongExportedSurfaceDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace("zxdg_exported_v2#30, wl_surface#18", "zxdg_exported_v2#30, wl_surface#11", StringComparison.Ordinal))).IsFalse();

    /// <summary>Rejects a parent request for a different child surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongChildSurfaceDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace("set_parent_of(wl_surface#9)", "set_parent_of(wl_surface#10)", StringComparison.Ordinal))).IsFalse();

    /// <summary>Rejects an import of a different handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DifferentHandleDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace("zxdg_imported_v2#35, \"synthetic-handle\"", "zxdg_imported_v2#35, \"other-handle\"", StringComparison.Ordinal))).IsFalse();

    /// <summary>Rejects object IDs that could refer to another connection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateSurfaceIdDoesNotProveParentage() =>
        await Assert.That(ProvesParentage($"wl_compositor#2.create_surface(new id wl_surface#18)\n{ValidTrace}")).IsFalse();

    /// <summary>Rejects object IDs that could refer to another connection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateImportedIdDoesNotProveParentage() =>
        await Assert.That(ProvesParentage($"{ValidTrace}\nzxdg_importer_v2#4.import_toplevel(new id zxdg_imported_v2#35, \"other-handle\")")).IsFalse();

    /// <summary>Checks an explicitly supplied trace from an isolated compositor run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsolatedCompositorTraceProvesParentage()
    {
        var path = Environment.GetEnvironmentVariable("RPF_WAYLAND_PARENT_TRACE");
        if (string.IsNullOrEmpty(path))
        {
            Skip.Test("Set RPF_WAYLAND_PARENT_TRACE to the absolute path of an isolated compositor trace.");
            return;
        }

        await Assert.That(Path.IsPathFullyQualified(path)).IsTrue();
        await Assert.That(ProvesParentage(await File.ReadAllTextAsync(path))).IsTrue();
    }

    /// <summary>Rejects an export destroyed before the parent request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DestroyedExportDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace(
            "zxdg_imported_v2#35.set_parent_of",
            "zxdg_exported_v2#30.destroy()\nzxdg_imported_v2#35.set_parent_of",
            StringComparison.Ordinal))).IsFalse();

    /// <summary>Rejects an import destroyed before the title is observed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DestroyedImportDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace("xdg_toplevel#37.set_title", "zxdg_imported_v2#35.destroy()\nxdg_toplevel#37.set_title", StringComparison.Ordinal))).IsFalse();

    /// <summary>Rejects a compositor invalidation before the chooser title is observed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidatedImportDoesNotProveParentage() =>
        await Assert.That(ProvesParentage(ValidTrace.Replace("xdg_toplevel#37.set_title", "zxdg_imported_v2#35.destroyed()\nxdg_toplevel#37.set_title", StringComparison.Ordinal))).IsFalse();

    /// <summary>The compositor trace has no client identifiers, so duplicate relevant IDs are ambiguous.</summary>
    /// <remarks>Requires a complete isolated trace, including surface creation and titles. ID reuse is rejected even after destruction.
    /// A successful result proves a protocol request, not subsequent compositor state.</remarks>
    /// <param name="trace">The compositor protocol trace.</param>
    /// <returns>Whether the trace uniquely demonstrates the parent request.</returns>
    private static bool ProvesParentage(string trace)
    {
        var events = Parse(trace);
        var parent = FindSurface(events, ParentTitle);
        var child = FindSurface(events, ChildTitle);
        if (parent is null || child is null || parent.Id == child.Id)
        {
            return false;
        }

        return FindParentRequest(events, parent, child);
    }

    /// <summary>Reads protocol events without writing handle values to test output.</summary>
    /// <param name="trace">The protocol trace.</param>
    /// <returns>The parsed events in order.</returns>
    private static List<TraceEvent> Parse(string trace)
    {
        List<TraceEvent> events = [];
        foreach (var line in trace.Split('\n'))
        {
            var match = EventPattern().Match(line);
            if (!match.Success)
            {
                continue;
            }

            List<(string Type, string Id)> objects = [];
            var matches = ObjectPattern().Matches(match.Groups["args"].Value);
            for (var i = 0; i < matches.Count; i++)
            {
                var item = matches[i];
                objects.Add((item.Groups["type"].Value, item.Groups["id"].Value));
            }

            var quoted = QuotedPattern().Match(match.Groups["args"].Value);
            events.Add(new(match.Groups["type"].Value, match.Groups["id"].Value, match.Groups["method"].Value, objects, quoted.Success ? quoted.Groups["value"].Value : null));
        }

        return events;
    }

    /// <summary>Finds an unambiguous export, handle, import, and child parent request.</summary>
    /// <param name="events">The parsed events.</param>
    /// <param name="parent">The owner surface.</param>
    /// <param name="child">The chooser surface.</param>
    /// <returns>Whether the chain can be established.</returns>
    private static bool FindParentRequest(List<TraceEvent> events, WindowSurface parent, WindowSurface child)
    {
        var export = Unique(events, e => e.Type == Exporter && e.Method == "export_toplevel" && e.HasObjects(Exported, Surface) && e.Objects[1].Id == parent.Id);
        if (export is null || events.IndexOf(export) <= parent.TitleIndex ||
            Unique(events, e => e.Type == Exporter && e.Method == "export_toplevel" && e.HasObjects(Exported, Surface) && e.Objects[0].Id == export.Objects[0].Id) != export)
        {
            return false;
        }

        var handle = Unique(events, e => e.Type == Exported && e.Id == export.Objects[0].Id && e.Method == "handle");
        if (handle is null || string.IsNullOrEmpty(handle.Value) || events.IndexOf(handle) <= events.IndexOf(export))
        {
            return false;
        }

        return FindImport(events, export, handle, child);
    }

    /// <summary>Checks the imported handle and the object's lifetime through the chooser title.</summary>
    /// <param name="events">The parsed events.</param>
    /// <param name="export">The exported object creation.</param>
    /// <param name="handle">The exported handle event.</param>
    /// <param name="child">The chooser surface.</param>
    /// <returns>Whether the import and parent request match.</returns>
    private static bool FindImport(List<TraceEvent> events, TraceEvent export, TraceEvent handle, WindowSurface child)
    {
        var import = Unique(events, e => e.Type == Importer && e.Method == "import_toplevel" && e.HasObjects(Imported) && e.Value == handle.Value);
        if (import is null || events.IndexOf(import) <= events.IndexOf(handle) ||
            Unique(events, e => e.Type == Importer && e.Method == "import_toplevel" && e.HasObjects(Imported) && e.Objects[0].Id == import.Objects[0].Id) != import)
        {
            return false;
        }

        var request = Unique(events, e => e.Type == Imported && e.Id == import.Objects[0].Id && e.Method == "set_parent_of");
        if (request?.HasObjects(Surface) != true || request.Objects[0].Id != child.Id ||
            events.IndexOf(request) <= events.IndexOf(import) || events.IndexOf(request) <= child.RoleIndex)
        {
            return false;
        }

        var end = Math.Max(events.IndexOf(request), child.TitleIndex);
        return !DestroyedBefore(events, Exported, export.Objects[0].Id, end) && !DestroyedBefore(events, Imported, import.Objects[0].Id, end);
    }

    /// <summary>Finds a title's unambiguous surface and its role creation.</summary>
    /// <param name="events">The parsed events.</param>
    /// <param name="title">The expected title.</param>
    /// <returns>The surface or null if its identity is ambiguous.</returns>
    private static WindowSurface? FindSurface(List<TraceEvent> events, string title)
    {
        var named = Unique(events, e => e.Type == Toplevel && e.Method == "set_title" && e.Value == title);
        if (named is null || Unique(events, e => e.Type == Toplevel && e.Id == named.Id && e.Method == "set_title") != named)
        {
            return null;
        }

        var role = Unique(events, e => e.Type == XdgSurface && e.Method == "get_toplevel" && e.HasObjects(Toplevel) && e.Objects[0].Id == named.Id);
        if (role is null || events.IndexOf(role) >= events.IndexOf(named) ||
            Unique(events, e => e.Type == XdgSurface && e.Id == role.Id && e.Method == "get_toplevel") != role)
        {
            return null;
        }

        var surface = Unique(events, e => e.Type == "xdg_wm_base" && e.Method == "get_xdg_surface" && e.HasObjects(XdgSurface, Surface) && e.Objects[0].Id == role.Id);
        if (surface is null || events.IndexOf(surface) >= events.IndexOf(role))
        {
            return null;
        }

        var id = surface.Objects[1].Id;
        var created = Unique(events, e => e.Type == "wl_compositor" && e.Method == "create_surface" && e.HasObjects(Surface) && e.Objects[0].Id == id);
        return created is not null && events.IndexOf(created) < events.IndexOf(surface) ? new(id, events.IndexOf(role), events.IndexOf(named)) : null;
    }

    /// <summary>Returns the sole matching event, or null when missing or ambiguous.</summary>
    /// <param name="events">The parsed events.</param>
    /// <param name="predicate">The event condition.</param>
    /// <returns>The unique event, if present.</returns>
    private static TraceEvent? Unique(List<TraceEvent> events, Func<TraceEvent, bool> predicate)
    {
        TraceEvent? found = null;
        foreach (var item in events)
        {
            if (predicate(item))
            {
                if (found is not null)
                {
                    return null;
                }

                found = item;
            }
        }

        return found;
    }

    /// <summary>Determines whether an object was destroyed before the observed relationship.</summary>
    /// <param name="events">The parsed events.</param>
    /// <param name="type">The interface name.</param>
    /// <param name="id">The object ID.</param>
    /// <param name="end">The last relevant event index.</param>
    /// <returns>Whether a destroy request was observed.</returns>
    private static bool DestroyedBefore(List<TraceEvent> events, string type, string id, int end)
    {
        for (var i = 0; i <= end; i++)
        {
            if (events[i].Type == type && events[i].Id == id && events[i].Method is "destroy" or "destroyed")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Matches a protocol event.</summary>
    /// <returns>The generated expression.</returns>
    [GeneratedRegex(@"(?<type>[a-z0-9_]+)#(?<id>\d+)\.(?<method>[a-z_]+)\((?<args>.*)\)")]
    private static partial Regex EventPattern();

    /// <summary>Matches an object argument.</summary>
    /// <returns>The generated expression.</returns>
    [GeneratedRegex(@"(?<type>[a-z0-9_]+)#(?<id>\d+)")]
    private static partial Regex ObjectPattern();

    /// <summary>Matches a quoted protocol argument.</summary>
    /// <returns>The generated expression.</returns>
    [GeneratedRegex("\"(?<value>[^\"]*)\"")]
    private static partial Regex QuotedPattern();

    /// <summary>The identity and event positions of a named surface.</summary>
    /// <param name="Id">The surface ID.</param>
    /// <param name="RoleIndex">The role creation position.</param>
    /// <param name="TitleIndex">The title position.</param>
    private sealed record WindowSurface(string Id, int RoleIndex, int TitleIndex);

    /// <summary>A parsed protocol event.</summary>
    /// <param name="Type">The sender interface.</param>
    /// <param name="Id">The sender ID.</param>
    /// <param name="Method">The protocol method or event.</param>
    /// <param name="Objects">The object arguments.</param>
    /// <param name="Value">The first quoted argument, if present.</param>
    private sealed record TraceEvent(string Type, string Id, string Method, List<(string Type, string Id)> Objects, string? Value)
    {
        /// <summary>Checks the argument interface sequence.</summary>
        /// <param name="types">Expected interface names.</param>
        /// <returns>Whether all object arguments match.</returns>
        public bool HasObjects(params string[] types)
        {
            if (Objects.Count != types.Length)
            {
                return false;
            }

            for (var i = 0; i < types.Length; i++)
            {
                if (Objects[i].Type != types[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
