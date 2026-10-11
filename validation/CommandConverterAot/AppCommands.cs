// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace CommandConverterAot;

/// <summary>A public static class of the application with a command field and a command property; nothing in the application registers it.</summary>
public static class AppCommands
{
    /// <summary>A command field.</summary>
    public static readonly RoutedUICommand Save = new(nameof(Save), nameof(Save), typeof(AppCommands));

    /// <summary>Gets a command property.</summary>
    public static RoutedUICommand Export { get; } = new(nameof(Export), nameof(Export), typeof(AppCommands));
}
