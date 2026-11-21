// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks the shared folder-dialog translations.</summary>
public sealed class FolderDialogTextTests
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
            await Assert.That(FolderDialogText.Warning(typeof(FileDialogCustomPlace).Assembly)).IsEqualTo(expected);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>The Cocoa folder-name label follows UI culture and parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="expected">The translated label.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Folder name:")]
    [Arguments("nl-NL", "Folder name:")]
    [Arguments("cs-CZ", "Název složky:")]
    [Arguments("de-DE", "Ordnername:")]
    [Arguments("es-ES", "Nombre de carpeta:")]
    [Arguments("fr-FR", "Nom du dossier :")]
    [Arguments("fr-CA", "Nom du dossier :")]
    [Arguments("it-IT", "Nome cartella:")]
    [Arguments("ja-JP", "フォルダー名:")]
    [Arguments("ko-KR", "폴더 이름:")]
    [Arguments("pl-PL", "Nazwa folderu:")]
    [Arguments("pt-BR", "Nome da pasta:")]
    [Arguments("ru-RU", "Имя папки:")]
    [Arguments("tr-TR", "Klasör adı:")]
    [Arguments("zh-CN", "文件夹名称:")]
    [Arguments("zh-TW", "資料夾名稱:")]
    public async Task NameLabelUsesDialogResourceCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            await Assert.That(FolderDialogText.NameLabel(typeof(FileDialogCustomPlace).Assembly)).IsEqualTo(expected);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>The Cocoa custom-places heading follows UI culture and fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="expected">The translated heading.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Places")]
    [Arguments("nl-NL", "Places")]
    [Arguments("cs-CZ", "Místa")]
    [Arguments("de-DE", "Orte")]
    [Arguments("es-ES", "Lugares")]
    [Arguments("fr-FR", "Emplacements")]
    [Arguments("fr-CA", "Emplacements")]
    [Arguments("it-IT", "Posizioni")]
    [Arguments("ja-JP", "場所")]
    [Arguments("ko-KR", "위치")]
    [Arguments("pl-PL", "Miejsca")]
    [Arguments("pt-BR", "Locais")]
    [Arguments("ru-RU", "Места")]
    [Arguments("tr-TR", "Konumlar")]
    [Arguments("zh-CN", "位置")]
    [Arguments("zh-TW", "位置")]
    public async Task PlacesLabelUsesDialogResourceCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            await Assert.That(FolderDialogText.PlacesLabel(typeof(FileDialogCustomPlace).Assembly)).IsEqualTo(expected);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
