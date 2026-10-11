// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Whether each of the window commands of the system menu is enabled.</summary>
/// <param name="Restore">Whether <c>SC_RESTORE</c> is enabled.</param>
/// <param name="Move">Whether <c>SC_MOVE</c> is enabled.</param>
/// <param name="Size">Whether <c>SC_SIZE</c> is enabled.</param>
/// <param name="Minimize">Whether <c>SC_MINIMIZE</c> is enabled.</param>
/// <param name="Maximize">Whether <c>SC_MAXIMIZE</c> is enabled.</param>
internal readonly record struct SystemMenuItems(bool Restore, bool Move, bool Size, bool Minimize, bool Maximize);
