// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>The numeric metadata accompanying a DOM keyboard event.</summary>
/// <param name="Down">Whether the key is pressed.</param>
/// <param name="Modifiers">The modifier mask.</param>
/// <param name="Location">The DOM key location.</param>
/// <param name="Repeat">Whether the key press repeats.</param>
/// <param name="Composing">Whether composition is active.</param>
internal readonly record struct KeyboardInputMetadata(uint Down, uint Modifiers, uint Location, uint Repeat, uint Composing);
