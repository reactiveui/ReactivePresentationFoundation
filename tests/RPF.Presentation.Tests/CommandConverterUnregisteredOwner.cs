// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>A command owner that no test registers, to show the difference between reflection discovery and registered-only lookup.</summary>
internal static class CommandConverterUnregisteredOwner
{
    /// <summary>Gets a command property.</summary>
    public static ICommand Open { get; } = new RoutedCommand(nameof(Open), typeof(CommandConverterUnregisteredOwner));
}
