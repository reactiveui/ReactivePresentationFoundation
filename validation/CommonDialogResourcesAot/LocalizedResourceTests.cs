// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Microsoft.Win32;

namespace RPF.Validation.CommonDialogResourcesAot;

/// <summary>Exercises the dialog's actual resource reader and satellite resources under Native AOT.</summary>
[NotInParallel]
public sealed class LocalizedResourceTests
{
    /// <summary>Loads neutral, translated and parent-culture resources.</summary>
    /// <param name="culture">The caller's UI culture.</param>
    /// <param name="expected">The WPF thread-affinity message.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Cannot show a dialog that was created on a different thread.")]
    [Arguments("fr-FR", "Impossible d'afficher une boîte de dialogue créée au niveau d'un thread différent.")]
    [Arguments("fr-CA", "Impossible d'afficher une boîte de dialogue créée au niveau d'un thread différent.")]
    [Arguments("ja-JP", "異なるスレッドで作成されたダイアログを表示することはできません。")]
    public async Task LookupUsesUiCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = CommonDialogResources.GetString("CantShowOnDifferentThread");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }
}
