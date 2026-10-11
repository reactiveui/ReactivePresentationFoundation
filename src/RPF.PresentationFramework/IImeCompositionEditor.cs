// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ImmComposition.cs.
using System.Windows.Documents;

namespace RPF.Presentation;

/// <summary>Implemented by text editors that show the composition of a native input method inside their text, as the editor of WPF does with <c>ImmComposition</c>.</summary>
internal interface IImeCompositionEditor
{
    /// <summary>Gets whether the editor accepts a composition now, which it does not when it is read-only or disabled.</summary>
    bool CanCompose { get; }

    /// <summary>Records the range of the text that the composition covers before the events of a step are raised, so that handlers see it.</summary>
    /// <param name="composition">The composition that the events describe.</param>
    /// <param name="step">The step that is about to be raised.</param>
    void PrepareComposition(FrameworkTextComposition composition, ImeCompositionStep step);

    /// <summary>Shows the composition text in the editor after the events of a step were raised and no handler stopped them.</summary>
    /// <param name="composition">The composition that the events describe.</param>
    /// <param name="step">The step that was raised.</param>
    /// <returns>Whether a handler changed the text or the selection, which ends the composition.</returns>
    bool ApplyComposition(FrameworkTextComposition composition, ImeCompositionStep step);

    /// <summary>Leaves the composition text in the editor as plain text and forgets the composition.</summary>
    void EndComposition();
}
