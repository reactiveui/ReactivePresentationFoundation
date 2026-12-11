// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace GtkSidebarOrdering;

/// <summary>Explicit row ownership independent of label and location.</summary>
/// <param name="Id">Opaque row identity.</param>
/// <param name="Section">Native section.</param>
/// <param name="IsApplication">Whether this row is owned by the application.</param>
/// <param name="InsertionIndex">Application registration sequence.</param>
/// <param name="ConnectToServer">Whether the native row is globally last.</param>
internal sealed record Row(string Id, Section Section, bool IsApplication, long InsertionIndex, bool ConnectToServer = false);
