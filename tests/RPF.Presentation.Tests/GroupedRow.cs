// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>An item of a grouped list: its index and the keys of its group and of its subgroup.</summary>
/// <param name="Index">The index of the item.</param>
/// <param name="Key">The key of the group of the item.</param>
/// <param name="SubKey">The key of the subgroup of the item.</param>
internal sealed record GroupedRow(int Index, int Key, int SubKey);
