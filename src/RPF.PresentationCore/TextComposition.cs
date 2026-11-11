// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes a text composition that the input system produces, such as typed or converted text.</summary>
public class TextComposition : Threading.DispatcherObject
{
    /// <summary>Initializes a new instance of the <see cref="TextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The text that the composition produces.</param>
    public TextComposition(InputManager inputManager, IInputElement source, string resultText)
        : this(inputManager, source, resultText, TextCompositionAutoComplete.Off)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The text that the composition produces.</param>
    /// <param name="autoComplete">Whether the composition completes automatically.</param>
    public TextComposition(InputManager inputManager, IInputElement source, string resultText, TextCompositionAutoComplete autoComplete)
    {
        ArgumentNullException.ThrowIfNull(inputManager);
        InputManager = inputManager;
        Source = source;
        AutoComplete = autoComplete;
        Text = resultText;
        ControlText = resultText;
        SystemText = resultText;
    }

    /// <summary>Gets whether the composition completes automatically.</summary>
    public TextCompositionAutoComplete AutoComplete { get; }

    /// <summary>Gets the text of the composition in progress.</summary>
    public string CompositionText { get; protected set; }

    /// <summary>Gets the text that the control produces.</summary>
    public string ControlText { get; protected set; }

    /// <summary>Gets the text of the composition in progress as the system reports it.</summary>
    public string SystemCompositionText { get; protected set; }

    /// <summary>Gets the text that the system produces.</summary>
    public string SystemText { get; protected set; }

    /// <summary>Gets the text that the composition produces.</summary>
    public string Text { get; protected set; }

    /// <summary>Gets the input manager that owns the composition.</summary>
    internal InputManager InputManager { get; }

    /// <summary>Gets the element that receives the composition.</summary>
    internal IInputElement Source { get; }

    /// <summary>Completes the composition and raises its text input events.</summary>
    public virtual void Complete() => TextCompositionManager.CompleteComposition(this);
}

#nullable restore annotations
