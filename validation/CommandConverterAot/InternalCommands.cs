// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace CommandConverterAot;

/// <summary>An internal static class with a command property typed as the command interface.</summary>
internal static class InternalCommands
{
    /// <summary>Gets a command property.</summary>
    public static ICommand Run { get; } = new RoutedCommand(nameof(Run), typeof(InternalCommands));
}
