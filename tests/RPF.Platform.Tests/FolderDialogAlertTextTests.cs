// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks the shared folder validation alert translations.</summary>
public sealed class FolderDialogAlertTextTests
{
    /// <summary>The alert follows the UI culture and its parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="expected">The translated warning.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Folder cannot be opened or does not exist.")]
    [Arguments("fr-CA", "Le dossier ne peut pas être ouvert ou n'existe pas.")]
    [Arguments("ja-JP", "フォルダーを開けないか、フォルダーが存在しません。")]
    public async Task UsesDialogResourceCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            await Assert.That(FolderDialogAlertText.Get(typeof(FileDialogCustomPlace).Assembly)).IsEqualTo(expected);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
