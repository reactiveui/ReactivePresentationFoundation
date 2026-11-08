// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Provides public static command members for converter lookup.</summary>
internal static class CommandConverterOwner
{
    /// <summary>The field-backed command.</summary>
    public static readonly ICommand Field = new RoutedCommand(nameof(Field), typeof(CommandConverterOwner));

    /// <summary>Gets the property-backed command.</summary>
    public static ICommand Property { get; } = new RoutedCommand(nameof(Property), typeof(CommandConverterOwner));

    /// <summary>Gets a value which cannot be converted to a command.</summary>
    public static object WrongType => new();

    /// <summary>Gets a missing command value.</summary>
    public static ICommand? NullCommand => null;

    /// <summary>Gets a command whose getter fails.</summary>
    public static ICommand Throwing => throw new InvalidOperationException("Command getter failed.");
}
