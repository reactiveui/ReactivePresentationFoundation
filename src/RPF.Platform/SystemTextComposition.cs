// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Platform;

/// <summary>
/// A character typed with Alt held. As in WPF, it is reported as <see cref="TextComposition.SystemText"/> and not as text, so editors do not
/// insert it and the access key manager can match it against the access keys of the window.
/// </summary>
internal sealed class SystemTextComposition : TextComposition
{
    /// <summary>Initializes a new instance of the <see cref="SystemTextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager of the thread.</param>
    /// <param name="source">The element the text goes to.</param>
    /// <param name="systemText">The character typed with Alt.</param>
    public SystemTextComposition(InputManager inputManager, IInputElement source, string systemText)
        : base(inputManager, source, systemText, TextCompositionAutoComplete.Off)
    {
        SystemText = systemText;
        Text = string.Empty;
    }
}
