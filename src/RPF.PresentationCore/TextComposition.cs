// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextComposition.cs.
using System.ComponentModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Contains the result text of a text input and the state of the composition text while the text is being composed.</summary>
public class TextComposition : Threading.DispatcherObject
{
    /// <summary>Stores the input device that produced the composition.</summary>
    private readonly InputDevice _inputDevice;

    /// <summary>Stores the input manager that processes the composition events.</summary>
    private readonly InputManager _inputManager;

    /// <summary>Stores the element that receives the composition events.</summary>
    private readonly IInputElement _source;

    /// <summary>Initializes a new instance of the <see cref="TextComposition"/> class that completes automatically.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The text that the composition produces.</param>
    public TextComposition(InputManager inputManager, IInputElement source, string resultText)
        : this(inputManager, source, resultText, TextCompositionAutoComplete.On)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The text that the composition produces.</param>
    /// <param name="autoComplete">Whether the composition completes automatically.</param>
    public TextComposition(InputManager inputManager, IInputElement source, string resultText, TextCompositionAutoComplete autoComplete)
        : this(inputManager, source, resultText, ValidateAutoComplete(autoComplete), InputManager.Current.PrimaryKeyboardDevice)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextComposition"/> class for a specific input device.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The text that the composition produces.</param>
    /// <param name="autoComplete">Whether the composition completes automatically.</param>
    /// <param name="inputDevice">The device that produced the composition.</param>
    internal TextComposition(InputManager inputManager, IInputElement source, string resultText, TextCompositionAutoComplete autoComplete, InputDevice inputDevice)
    {
        _inputManager = inputManager;
        _inputDevice = inputDevice;
        Text = resultText ?? throw new ArgumentException("Result text cannot be null.", nameof(resultText));
        CompositionText = string.Empty;
        SystemText = string.Empty;
        SystemCompositionText = string.Empty;
        ControlText = string.Empty;
        AutoComplete = autoComplete;
        Stage = TextCompositionStage.None;
        _source = source;
    }

    /// <summary>Gets whether the composition completes automatically.</summary>
    public TextCompositionAutoComplete AutoComplete { get; }

    /// <summary>Gets the text of the composition in progress.</summary>
    public string CompositionText { get; protected set; }

    /// <summary>Gets the control character that the composition produces.</summary>
    public string ControlText { get; protected set; }

    /// <summary>Gets the text of the composition in progress as the system reports it.</summary>
    public string SystemCompositionText { get; protected set; }

    /// <summary>Gets the text that the system produces.</summary>
    public string SystemText { get; protected set; }

    /// <summary>Gets the text that the composition produces.</summary>
    public string Text { get; protected set; }

    /// <summary>Gets the input device that produced the composition.</summary>
    internal InputDevice InputDevice => _inputDevice;

    /// <summary>Gets the input manager that owns the composition.</summary>
    internal InputManager InputManager => _inputManager;

    /// <summary>Gets the element that receives the composition.</summary>
    internal IInputElement Source => _source;

    /// <summary>Gets or sets the stage of the composition.</summary>
    internal TextCompositionStage Stage { get; set; }

    /// <summary>Completes the composition and raises its text input events.</summary>
    public virtual void Complete() => _ = TextCompositionManager.CompleteComposition(this);

    /// <summary>Sets the result text.</summary>
    /// <param name="resultText">The result text.</param>
    internal void SetText(string resultText) => Text = resultText;

    /// <summary>Sets the composition text.</summary>
    /// <param name="compositionText">The composition text.</param>
    internal void SetCompositionText(string compositionText) => CompositionText = compositionText;

    /// <summary>Converts the composition to a system composition.</summary>
    internal void MakeSystem()
    {
        SystemText = Text;
        SystemCompositionText = CompositionText;
        Text = string.Empty;
        CompositionText = string.Empty;
        ControlText = string.Empty;
    }

    /// <summary>Converts the composition to a control character composition.</summary>
    internal void MakeControl()
    {
        ControlText = Text;
        Text = string.Empty;
        SystemText = string.Empty;
        CompositionText = string.Empty;
        SystemCompositionText = string.Empty;
    }

    /// <summary>Clears every text of the composition.</summary>
    internal void ClearTexts()
    {
        Text = string.Empty;
        CompositionText = string.Empty;
        SystemText = string.Empty;
        SystemCompositionText = string.Empty;
        ControlText = string.Empty;
    }

    /// <summary>Checks that the automatic completion switch has a defined value.</summary>
    /// <param name="autoComplete">The switch to check.</param>
    /// <returns>The switch.</returns>
    private static TextCompositionAutoComplete ValidateAutoComplete(TextCompositionAutoComplete autoComplete) =>
        autoComplete is TextCompositionAutoComplete.Off or TextCompositionAutoComplete.On
            ? autoComplete
            : throw new InvalidEnumArgumentException(nameof(autoComplete), (int)autoComplete, typeof(TextCompositionAutoComplete));
}

#nullable restore annotations
