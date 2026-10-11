// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Linux;

/// <summary>One item of the <c>com.canonical.dbusmenu</c> menu that the launcher shows as its quicklist.</summary>
/// <param name="Id">The identifier of the item, which is 1 or more; the root of the menu is 0.</param>
/// <param name="Label">The text of the item. It is empty for a separator.</param>
/// <param name="IsSeparator">Whether the item is a line between groups.</param>
/// <param name="IsEnabled">Whether the user can choose the item.</param>
/// <param name="Activate">What happens when the user chooses the item, or null for an item that does nothing.</param>
internal sealed record DbusMenuEntry(int Id, string Label, bool IsSeparator, bool IsEnabled, Action? Activate);
