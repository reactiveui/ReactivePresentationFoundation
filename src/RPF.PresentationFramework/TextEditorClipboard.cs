// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorCopyPaste.cs.
namespace System.Windows.Controls;

/// <summary>Publishes the data of a copy or cut of the text editing controls, with the failure policy of <see cref="FrameworkCompatibilityPreferences"/>.</summary>
internal static class TextEditorClipboard
{
    /// <summary>Puts the data on the clipboard; a clipboard failure is ignored unless the compatibility switch asks for it to be thrown.</summary>
    /// <param name="data">The data to publish.</param>
    /// <returns>Whether the clipboard accepted the data.</returns>
    internal static bool TrySetData(IDataObject data)
    {
        try
        {
            Clipboard.SetDataObject(data, true);
            return true;
        }
        catch (ExternalException) when (!FrameworkCompatibilityPreferences.GetShouldThrowOnCopyOrCutFailure())
        {
            // The clipboard could not be opened, for example because another process owns it, so neither text nor clipboard changes.
            return false;
        }
    }
}
