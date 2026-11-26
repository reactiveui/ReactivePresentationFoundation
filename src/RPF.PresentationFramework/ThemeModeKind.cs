// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>
/// The four values of <see cref="ThemeMode"/> that the framework defines. The framework works with this value inside, so that only the
/// experimental properties that WPF declares mention the experimental <see cref="ThemeMode"/> type.
/// </summary>
internal enum ThemeModeKind
{
    /// <summary>No Fluent theme.</summary>
    None,

    /// <summary>The Fluent theme with the light colors.</summary>
    Light,

    /// <summary>The Fluent theme with the dark colors.</summary>
    Dark,

    /// <summary>The Fluent theme with the colors of the system.</summary>
    System,
}
