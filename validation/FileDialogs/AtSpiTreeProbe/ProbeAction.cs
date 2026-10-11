// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation.AtSpiTreeProbe;

/// <summary>Actions supported by the probe on a matching accessible object.</summary>
internal enum ProbeAction
{
    /// <summary>Only check for the object.</summary>
    None,
    /// <summary>Find a text entry with the requested name.</summary>
    FindText,
    /// <summary>Find an AT-SPI entry exposed by RPF.</summary>
    FindEntry,
    /// <summary>Set the contents of a named text entry.</summary>
    EditText,
    /// <summary>Edit and activate a named text entry.</summary>
    EditAndActivate,
    /// <summary>Edit, activate and retry a named text entry after a test signal.</summary>
    EditAndRetry,
    /// <summary>Expand the row.</summary>
    Expand,
    /// <summary>Select the row.</summary>
    Select,
}
