// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Adds display text to a routed command.</summary>
[System.ComponentModel.TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
public class RoutedUICommand : RoutedCommand
{
    /// <summary>Initializes a new instance of the <see cref="RoutedUICommand"/> class.</summary>
    public RoutedUICommand()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedUICommand"/> class.</summary>
    /// <param name="text">The display text.</param>
    /// <param name="name">The command name.</param>
    /// <param name="ownerType">The declaring type.</param>
    public RoutedUICommand(string text, string name, Type ownerType)
        : this(text, name, ownerType, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedUICommand"/> class.</summary>
    /// <param name="text">The display text.</param>
    /// <param name="name">The command name.</param>
    /// <param name="ownerType">The declaring type.</param>
    /// <param name="inputGestures">The default gestures.</param>
    public RoutedUICommand(string text, string name, Type ownerType, InputGestureCollection? inputGestures)
        : base(name, ownerType, inputGestures) => Text = text;

    /// <summary>Gets or sets the user-facing command text.</summary>
    public string Text
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = string.Empty;
}
