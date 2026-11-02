// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the process-wide compatibility switches that change how some framework behaviour works.</summary>
/// <remarks>The switch defaults are this platform's choices. They are not verified against the WPF defaults.</remarks>
public static class FrameworkCompatibilityPreferences
{
    /// <summary>Gets or sets whether the inactive selection highlight brush keys are supported.</summary>
    public static bool AreInactiveSelectionHighlightBrushKeysSupported { get; set; } = true;

    /// <summary>Gets or sets whether a text box keeps its display synchronized with its text property.</summary>
    public static bool KeepTextBoxDisplaySynchronizedWithTextProperty { get; set; }

    /// <summary>Gets or sets whether a failed copy or cut operation throws an exception.</summary>
    public static bool ShouldThrowOnCopyOrCutFailure { get; set; }
}
