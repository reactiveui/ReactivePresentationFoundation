// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Schema;

/// <summary>A feature of a print device with the options the device offers; the first option is the default.</summary>
/// <param name="Name">The name of the feature, a standard keyword.</param>
/// <param name="Options">The options, the default first.</param>
internal sealed record PrintDeviceFeature(string Name, IReadOnlyList<PrintDeviceOption> Options);
