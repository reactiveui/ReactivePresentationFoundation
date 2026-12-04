// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A clipboard format that a data object offers, and the record of the dragged data that renders it.</summary>
/// <param name="Format">The clipboard format id.</param>
/// <param name="Record">The name of the record that holds the data.</param>
/// <param name="Index">The part of the aspect: the index of the file for <c>FileContents</c>, otherwise minus one for all of it.</param>
/// <param name="Media">The storage kinds that the format is rendered in, a combination of the <c>TYMED_</c> values.</param>
internal readonly record struct OfferedFormat(ushort Format, string Record, int Index = -1, uint Media = OleConstants.MediumGlobal);
