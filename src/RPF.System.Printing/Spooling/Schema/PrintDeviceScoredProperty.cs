// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Schema;

/// <summary>A property that identifies an option of a device feature, such as the width of a media size.</summary>
/// <param name="Name">The name of the property, a standard keyword.</param>
/// <param name="Type">The type of the value, such as xsd:integer.</param>
/// <param name="Value">The value, as it is written in markup.</param>
internal readonly record struct PrintDeviceScoredProperty(string Name, string Type, string Value);
