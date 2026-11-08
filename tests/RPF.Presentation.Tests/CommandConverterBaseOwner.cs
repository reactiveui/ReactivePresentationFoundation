// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Provides inherited static commands which WPF command conversion must ignore.</summary>
internal class CommandConverterBaseOwner
{
    /// <summary>The inherited field command.</summary>
    public static readonly ICommand InheritedField = new RoutedCommand(nameof(InheritedField), typeof(CommandConverterBaseOwner));

    /// <summary>Gets an inherited property command.</summary>
    public static ICommand InheritedProperty { get; } = new RoutedCommand(nameof(InheritedProperty), typeof(CommandConverterBaseOwner));

    /// <summary>Gets an instance command that static lookup must ignore.</summary>
    public ICommand InstanceProperty { get; } = ApplicationCommands.Copy;
}
