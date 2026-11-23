// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Tells the text pattern of UI Automation that the text of the block changed.</content>
public partial class TextBlock
{
    /// <summary>Occurs when the text of the block changed.</summary>
    internal event EventHandler? TextContentChanged;

    /// <summary>Raises <see cref="TextContentChanged"/>.</summary>
    private void RaiseTextContentChanged() => TextContentChanged?.Invoke(this, EventArgs.Empty);
}
