// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>The composition that a dead key starts and that the following character completes.</summary>
internal sealed class DeadCharTextComposition : TextComposition
{
    /// <summary>Initializes a new instance of the <see cref="DeadCharTextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager that owns the composition.</param>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="resultText">The spacing form of the dead character.</param>
    /// <param name="autoComplete">Whether the composition completes automatically.</param>
    /// <param name="inputDevice">The device that produced the composition.</param>
    internal DeadCharTextComposition(InputManager inputManager, IInputElement source, string resultText, TextCompositionAutoComplete autoComplete, InputDevice inputDevice)
        : base(inputManager, source, resultText, autoComplete, inputDevice)
    {
    }

    /// <summary>Gets or sets whether the character that follows the dead key has been combined into the composition.</summary>
    internal bool Composed { get; set; }
}

#nullable restore annotations
