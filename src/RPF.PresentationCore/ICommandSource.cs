// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Exposes a command, its parameter, and its optional input target.</summary>
public interface ICommandSource
{
    /// <summary>Gets the command invoked by the source.</summary>
    ICommand? Command { get; }

    /// <summary>Gets the value passed to command evaluation and execution.</summary>
    object? CommandParameter { get; }

    /// <summary>Gets the optional target used by commands supporting input routing.</summary>
    IInputElement? CommandTarget { get; }
}
