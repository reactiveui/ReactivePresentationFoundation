// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Schema;

/// <summary>An option of a device feature.</summary>
/// <param name="Name">The name of the option, a standard keyword; null for an option that only its properties identify.</param>
/// <param name="Properties">The properties that identify the option.</param>
internal sealed record PrintDeviceOption(string? Name, IReadOnlyList<PrintDeviceScoredProperty> Properties)
{
    /// <summary>Initializes a new instance of the <see cref="PrintDeviceOption"/> class for an option its name identifies.</summary>
    /// <param name="name">The name of the option.</param>
    internal PrintDeviceOption(string name)
        : this(name, [])
    {
    }
}
