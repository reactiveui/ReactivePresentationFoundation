// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.DBus;

/// <summary>Describes a name ownership change reported by the D-Bus daemon.</summary>
/// <param name="Name">The changed bus name.</param>
/// <param name="PreviousOwner">The previous unique owner, or an empty string when the name was unowned.</param>
/// <param name="NewOwner">The new unique owner, or an empty string when the name became unowned.</param>
public readonly record struct DBusNameOwnerChange(string Name, string PreviousOwner, string NewOwner);
