// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the icon that is displayed by a message box.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1027", Justification = "Canonical WPF icon aliases use bit patterns without FlagsAttribute.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1069", Justification = "Preserves the canonical WPF message box icon aliases.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1234", Justification = "Preserves the canonical WPF message box icon aliases.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2455", Justification = "Preserves the canonical WPF message box icon aliases.")]
public enum MessageBoxImage
{
    /// <summary>The message box contains no symbols.</summary>
    None = 0,

    /// <summary>The message box contains a symbol consisting of a white X in a circle with a red background.</summary>
    Hand = 16,

    /// <summary>The message box contains a symbol consisting of a question mark in a circle. The question mark message icon is no longer recommended because it does not clearly represent a
    /// specific type of message and because the phrasing of a message as a question could apply to any message type. In addition, users can confuse the question mark symbol with a help
    /// information symbol. Therefore, do not use this question mark symbol in your message boxes. The system continues to support its inclusion only for backward compatibility.</summary>
    Question = 32,

    /// <summary>The message box contains a symbol consisting of an exclamation point in a triangle with a yellow background.</summary>
    Exclamation = 48,

    /// <summary>The message box contains a symbol consisting of a lowercase letter i in a circle.</summary>
    Asterisk = 64,

    /// <summary>The message box contains a symbol consisting of white X in a circle with a red background.</summary>
    Stop = Hand,

    /// <summary>The message box contains a symbol consisting of white X in a circle with a red background.</summary>
    Error = Hand,

    /// <summary>The message box contains a symbol consisting of an exclamation point in a triangle with a yellow background.</summary>
    Warning = Exclamation,

    /// <summary>The message box contains a symbol consisting of a lowercase letter i in a circle.</summary>
    Information = Asterisk,
}
