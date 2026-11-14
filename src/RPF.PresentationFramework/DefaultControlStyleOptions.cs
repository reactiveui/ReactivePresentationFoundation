// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes additional theme values with an optional deferred activation policy.</summary>
/// <param name="Setters">Additional setters collected below application style and local values.</param>
/// <param name="DeferValuesUntilInitialized">Whether all theme values wait for the instance's theme initialization boundary.</param>
internal readonly record struct DefaultControlStyleOptions(IReadOnlyList<Setter>? Setters, bool DeferValuesUntilInitialized);
