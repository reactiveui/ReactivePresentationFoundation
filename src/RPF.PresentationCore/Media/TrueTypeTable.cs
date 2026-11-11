// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Names a table and its complete contents.</summary>
/// <param name="Tag">The four-byte table tag.</param>
/// <param name="Data">The table data.</param>
internal readonly record struct TrueTypeTable(uint Tag, byte[] Data);
