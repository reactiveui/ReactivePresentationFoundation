// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using RPF.Accessibility.Mirror;
using RPF.Linux.AtSpi.Interfaces;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi;

/// <summary>
/// Receives every request to a node, under <c>/org/a11y/atspi/accessible</c>, finds the node from the object path and hands the request to the
/// interface that answers it. Interface and member names are compared as UTF-8 straight from the message, so routing allocates nothing.
/// </summary>
[DebuggerDisplay("AtSpiRequestHandler: {Path}")]
internal sealed class AtSpiRequestHandler : IPathMethodHandler
{
    /// <summary>The mirror the requests are for.</summary>
    private readonly TreeMirror _mirror;

    /// <summary>Initializes a new instance of the <see cref="AtSpiRequestHandler"/> class.</summary>
    /// <param name="mirror">The mirror the requests are for.</param>
    internal AtSpiRequestHandler(TreeMirror mirror) => _mirror = mirror;

    /// <inheritdoc/>
    public string Path => AtSpiNames.ObjectPrefix;

    /// <inheritdoc/>
    public bool HandlesChildPaths => true;

    /// <inheritdoc/>
    public ValueTask HandleMethodAsync(MethodContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        try
        {
            Handle(context);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // One request that goes wrong must not close the connection, which would silence the application for every screen reader.
            if (!context.ReplySent)
            {
                context.ReplyError("org.freedesktop.DBus.Error.Failed", ex.Message);
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>Describes the interfaces of the node a request is for.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyIntrospection(in AtSpiCall call)
    {
        var offered = AccessibleMethods.Read(in call, static (ref NodeData node) => AtSpiInterfaceTable.OfNode(ref node));
        var described = new List<ReadOnlyMemory<byte>>(AtSpiInterfaceTable.All.Length + 1);
        for (var index = 0; index < AtSpiInterfaceTable.All.Length; index++)
        {
            if ((offered & AtSpiInterfaceTable.All[index].Flag) != 0)
            {
                described.Add(AtSpiIntrospection.Of(index));
            }
        }

        described.Add(AtSpiIntrospection.Properties);
        call.Context.ReplyIntrospectXml(described.ToArray(), default(ReadOnlySpan<string>));
    }

    /// <summary>Routes a request.</summary>
    /// <param name="context">The request.</param>
    private void Handle(MethodContext context)
    {
        var request = context.Request;
        if (!TryResolve(request.Path, out var slot))
        {
            context.ReplyError(AtSpiCall.UnknownObjectError, "There is no such element.");
            return;
        }

        var call = new AtSpiCall(_mirror, slot, context);
        var interfaceName = request.Interface;
        var member = request.Member;
        if (member.SequenceEqual("Introspect"u8) && interfaceName.SequenceEqual("org.freedesktop.DBus.Introspectable"u8))
        {
            ReplyIntrospection(in call);
            return;
        }

        var reader = request.GetBodyReader();
        if (interfaceName.SequenceEqual("org.freedesktop.DBus.Properties"u8))
        {
            AtSpiProperties.Handle(in call, member, ref reader);
            return;
        }

        var descriptor = AtSpiInterfaceTable.Find(interfaceName);
        if (descriptor is null || !call.Offers(descriptor.Flag))
        {
            call.ReplyUnknownMethod();
            return;
        }

        descriptor.Handler(in call, member, ref reader);
    }

    /// <summary>Finds the node a path names.</summary>
    /// <param name="path">The path as UTF-8.</param>
    /// <param name="slot">The node's slot.</param>
    /// <returns>Whether the path names a live node.</returns>
    private bool TryResolve(ReadOnlySpan<byte> path, out int slot)
    {
        slot = -1;
        if (!AtSpiPaths.TryParse(path, out var isRoot, out var id))
        {
            return false;
        }

        if (isRoot)
        {
            slot = NodeStore.RootSlot;
            return true;
        }

        lock (_mirror.Store.Gate)
        {
            return _mirror.Store.TryResolve(id, out slot);
        }
    }
}
