// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Linux.AtSpi.Interfaces;

namespace RPF.Linux.AtSpi;

/// <summary>
/// The AT-SPI interfaces the server offers, in one table that routes requests, lists a node's interfaces and drives introspection. The most
/// frequently asked interfaces come first, because a lookup walks the table comparing UTF-8 names straight from the message.
/// </summary>
internal static class AtSpiInterfaceTable
{
    /// <summary>The interfaces, in the order they are searched and listed to clients.</summary>
    internal static readonly ImmutableArray<AtSpiInterfaceDescriptor> All =
    [
        new(AtSpiInterfaces.Accessible, AtSpiNames.AccessibleInterface, AccessibleMethods.Handle),
        new(AtSpiInterfaces.Component, AtSpiNames.ComponentInterface, ComponentMethods.Handle),
        new(AtSpiInterfaces.Text, AtSpiNames.TextInterface, TextMethods.Handle),
        new(AtSpiInterfaces.Action, AtSpiNames.ActionInterface, ActionMethods.Handle),
        new(AtSpiInterfaces.Value, AtSpiNames.ValueInterface, NoMethods),
        new(AtSpiInterfaces.Selection, AtSpiNames.SelectionInterface, SelectionMethods.Handle),
        new(AtSpiInterfaces.EditableText, AtSpiNames.EditableTextInterface, EditableTextMethods.Handle),
        new(AtSpiInterfaces.Application, AtSpiNames.ApplicationInterface, ApplicationMethods.Handle),
    ];

    /// <summary>Finds the interface a request names.</summary>
    /// <param name="name">The interface name as UTF-8.</param>
    /// <returns>The interface, or null for a name the server does not serve.</returns>
    internal static AtSpiInterfaceDescriptor? Find(ReadOnlySpan<byte> name)
    {
        foreach (var descriptor in All)
        {
            if (name.SequenceEqual(descriptor.Utf8Name))
            {
                return descriptor;
            }
        }

        return null;
    }

    /// <summary>Works out which interfaces a node offers from what the mirror knows about it.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The interfaces.</returns>
    internal static AtSpiInterfaces OfNode(ref NodeData node)
    {
        var offered = AtSpiInterfaces.Accessible | AtSpiInterfaces.Component;
        offered |= (node.Flags & AccessibleNodeFlags.Application) != 0 ? AtSpiInterfaces.Application : AtSpiInterfaces.None;
        offered |= (node.Capabilities & AccessibleCapabilities.Actions) != 0 ? AtSpiInterfaces.Action : AtSpiInterfaces.None;
        offered |= (node.Capabilities & AccessibleCapabilities.Text) != 0 ? AtSpiInterfaces.Text : AtSpiInterfaces.None;
        offered |= (node.Capabilities & AccessibleCapabilities.EditableText) != 0 ? AtSpiInterfaces.EditableText : AtSpiInterfaces.None;
        offered |= (node.Capabilities & AccessibleCapabilities.RangeValue) != 0 ? AtSpiInterfaces.Value : AtSpiInterfaces.None;
        offered |= (node.Capabilities & AccessibleCapabilities.Selection) != 0 ? AtSpiInterfaces.Selection : AtSpiInterfaces.None;
        return offered;
    }

    /// <summary>Finds the interface flag a request names.</summary>
    /// <param name="name">The interface name as UTF-8.</param>
    /// <returns>The flag, or <see cref="AtSpiInterfaces.None"/> for a name the server does not serve.</returns>
    internal static AtSpiInterfaces Parse(ReadOnlySpan<byte> name) => Find(name)?.Flag ?? AtSpiInterfaces.None;

    /// <summary>Answers a method on an interface that has properties only, which the properties interface answers.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    private static void NoMethods(in AtSpiCall call, ReadOnlySpan<byte> member, ref Tmds.DBus.Protocol.Reader reader) => call.ReplyUnknownMethod();
}
