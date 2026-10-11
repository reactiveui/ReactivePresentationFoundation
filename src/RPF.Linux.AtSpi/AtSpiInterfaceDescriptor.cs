// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text;

namespace RPF.Linux.AtSpi;

/// <summary>Describes one AT-SPI interface: its flag, its names and the handler that answers its methods.</summary>
[DebuggerDisplay("AtSpiInterfaceDescriptor: {Name}")]
internal sealed class AtSpiInterfaceDescriptor
{
    /// <summary>Initializes a new instance of the <see cref="AtSpiInterfaceDescriptor"/> class.</summary>
    /// <param name="flag">The flag that stands for the interface in a node's interface set.</param>
    /// <param name="name">The interface name.</param>
    /// <param name="handler">The handler that answers the interface's methods.</param>
    internal AtSpiInterfaceDescriptor(AtSpiInterfaces flag, string name, AtSpiMethodHandler handler)
    {
        Flag = flag;
        Name = name;
        Utf8Name = Encoding.UTF8.GetBytes(name);
        Handler = handler;
    }

    /// <summary>Gets the flag that stands for the interface in a node's interface set.</summary>
    internal AtSpiInterfaces Flag { get; }

    /// <summary>Gets the interface name.</summary>
    internal string Name { get; }

    /// <summary>Gets the interface name as UTF-8, which is what a request carries.</summary>
    internal byte[] Utf8Name { get; }

    /// <summary>Gets the handler that answers the interface's methods.</summary>
    internal AtSpiMethodHandler Handler { get; }
}
