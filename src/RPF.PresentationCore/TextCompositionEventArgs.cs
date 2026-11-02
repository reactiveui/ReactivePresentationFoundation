// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes text input produced by a text composition.</summary>
public class TextCompositionEventArgs : InputEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="TextCompositionEventArgs"/> class for committed text.</summary>
    /// <param name="text">The committed text.</param>
    public TextCompositionEventArgs(string text)
        : this(Keyboard.PrimaryDevice, CreateComposition(text))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextCompositionEventArgs"/> class.</summary>
    /// <param name="inputDevice">The device that produced the text.</param>
    /// <param name="composition">The composition that produced the text.</param>
    public TextCompositionEventArgs(InputDevice inputDevice, TextComposition composition)
        : base(inputDevice, Environment.TickCount)
    {
        ArgumentNullException.ThrowIfNull(composition);
        TextComposition = composition;
    }

    /// <summary>Gets the committed text.</summary>
    public string Text => TextComposition.Text;

    /// <summary>Gets the text that the control produces.</summary>
    public string ControlText => TextComposition.ControlText;

    /// <summary>Gets the text that the system produces.</summary>
    public string SystemText => TextComposition.SystemText;

    /// <summary>Gets the composition that produced the text.</summary>
    public TextComposition TextComposition { get; }

    /// <summary>Invokes a <see cref="TextCompositionEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be a <see cref="TextCompositionEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (TextCompositionEventHandler)genericHandler;
        handler(genericTarget, this);
    }

    /// <summary>Creates a composition for committed text.</summary>
    /// <param name="text">The committed text.</param>
    /// <returns>The composition.</returns>
    private static TextComposition CreateComposition(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new(InputManager.Current, null, text);
    }
}
