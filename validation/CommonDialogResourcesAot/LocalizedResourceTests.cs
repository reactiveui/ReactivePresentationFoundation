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
    /// <summary>The GTK folder-name mnemonic follows UI culture and parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="expected">The translated mnemonic label.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Folder _name:")]
    [Arguments("nl-NL", "Folder _name:")]
    [Arguments("cs-CZ", "_Název složky:")]
    [Arguments("de-DE", "Ordner_name:")]
    [Arguments("es-ES", "_Nombre de carpeta:")]
    [Arguments("fr-FR", "Nom du _dossier :")]
    [Arguments("fr-CA", "Nom du _dossier :")]
    [Arguments("it-IT", "_Nome cartella:")]
    [Arguments("ja-JP", "フォルダー名(_N):")]
    [Arguments("ko-KR", "폴더 이름(_N):")]
    [Arguments("pl-PL", "_Nazwa folderu:")]
    [Arguments("pt-BR", "_Nome da pasta:")]
    [Arguments("ru-RU", "Имя _папки:")]
    [Arguments("tr-TR", "Klasör _adı:")]
    [Arguments("zh-CN", "文件夹名称(_N):")]
    [Arguments("zh-TW", "資料夾名稱(_N):")]
    public async Task GtkFolderNameUsesUiCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = CommonDialogResources.GetString("GtkFolderNameLabel");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>The GTK invalid-folder warning follows UI culture and parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="expected">The expected warning.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Folder cannot be opened or does not exist.")]
    [Arguments("nl-NL", "Folder cannot be opened or does not exist.")]
    [Arguments("cs-CZ", "Složku nelze otevřít nebo neexistuje.")]
    [Arguments("de-DE", "Der Ordner kann nicht geöffnet werden oder ist nicht vorhanden.")]
    [Arguments("es-ES", "No se puede abrir la carpeta o no existe.")]
    [Arguments("fr-FR", "Le dossier ne peut pas être ouvert ou n'existe pas.")]
    [Arguments("fr-CA", "Le dossier ne peut pas être ouvert ou n'existe pas.")]
    [Arguments("it-IT", "Impossibile aprire la cartella o la cartella non esiste.")]
    [Arguments("ja-JP", "フォルダーを開けないか、フォルダーが存在しません。")]
    [Arguments("ko-KR", "폴더를 열 수 없거나 폴더가 존재하지 않습니다.")]
    [Arguments("pl-PL", "Nie można otworzyć folderu lub folder nie istnieje.")]
    [Arguments("pt-BR", "Não é possível abrir a pasta ou ela não existe.")]
    [Arguments("ru-RU", "Не удается открыть папку или она не существует.")]
    [Arguments("tr-TR", "Klasör açılamıyor veya mevcut değil.")]
    [Arguments("zh-CN", "无法打开文件夹，或文件夹不存在。")]
    [Arguments("zh-TW", "無法開啟資料夾，或資料夾不存在。")]
    public async Task GtkFolderWarningUsesUiCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = CommonDialogResources.GetString("GtkFolderInvalidSelection");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>The GTK prompt buttons follow UI culture and parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="no">The negative label.</param>
    /// <param name="yes">The affirmative label.</param>
    /// <param name="okay">The acknowledgement label.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "_No", "_Yes", "_OK")]
    [Arguments("nl-NL", "_No", "_Yes", "_OK")]
    [Arguments("cs-CZ", "_Ne", "_Ano", "_OK")]
    [Arguments("de-DE", "_Nein", "_Ja", "_OK")]
    [Arguments("es-ES", "_No", "_Sí", "_Aceptar")]
    [Arguments("fr-FR", "_Non", "_Oui", "_OK")]
    [Arguments("fr-CA", "_Non", "_Oui", "_OK")]
    [Arguments("it-IT", "_No", "_Sì", "_OK")]
    [Arguments("ja-JP", "いいえ(_N)", "はい(_Y)", "OK(_O)")]
    [Arguments("ko-KR", "아니요(_N)", "예(_Y)", "확인(_O)")]
    [Arguments("pl-PL", "_Nie", "_Tak", "_OK")]
    [Arguments("pt-BR", "_Não", "_Sim", "_OK")]
    [Arguments("ru-RU", "_Нет", "_Да", "_ОК")]
    [Arguments("tr-TR", "_Hayır", "_Evet", "_Tamam")]
    [Arguments("zh-CN", "否(_N)", "是(_Y)", "确定(_O)")]
    [Arguments("zh-TW", "否(_N)", "是(_Y)", "確定(_O)")]
    public async Task GtkPromptButtonsUseUiCulture(string culture, string no, string yes, string okay)
    {
        var previous = CultureInfo.CurrentUICulture;
        string[] actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = [CommonDialogResources.GetString("GtkDialogNo"), CommonDialogResources.GetString("GtkDialogYes"), CommonDialogResources.GetString("GtkDialogOkay")];
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual[0]).IsEqualTo(no);
        await Assert.That(actual[1]).IsEqualTo(yes);
        await Assert.That(actual[2]).IsEqualTo(okay);
    }

    /// <summary>The GTK chooser buttons follow UI culture and parent fallback.</summary>
    /// <param name="culture">The requested UI culture.</param>
    /// <param name="cancel">The cancel label.</param>
    /// <param name="select">The folder-select label.</param>
    /// <param name="open">The open label.</param>
    /// <param name="save">The save label.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "_Cancel", "_Select", "_Open", "_Save")]
    [Arguments("nl-NL", "_Cancel", "_Select", "_Open", "_Save")]
    [Arguments("cs-CZ", "_Zrušit", "_Vybrat", "_Otevřít", "_Uložit")]
    [Arguments("de-DE", "_Abbrechen", "_Auswählen", "_Öffnen", "_Speichern")]
    [Arguments("es-ES", "_Cancelar", "_Seleccionar", "_Abrir", "_Guardar")]
    [Arguments("fr-FR", "A_nnuler", "_Sélectionner", "_Ouvrir", "_Enregistrer")]
    [Arguments("fr-CA", "A_nnuler", "_Sélectionner", "_Ouvrir", "_Enregistrer")]
    [Arguments("it-IT", "A_nnulla", "_Seleziona", "_Apri", "_Salva")]
    [Arguments("ja-JP", "キャンセル(_C)", "選択(_S)", "開く(_O)", "保存(_S)")]
    [Arguments("ko-KR", "취소(_C)", "선택(_S)", "열기(_O)", "저장(_S)")]
    [Arguments("pl-PL", "_Anuluj", "_Wybierz", "_Otwórz", "_Zapisz")]
    [Arguments("pt-BR", "_Cancelar", "_Selecionar", "_Abrir", "_Salvar")]
    [Arguments("ru-RU", "_Отмена", "_Выбрать", "_Открыть", "_Сохранить")]
    [Arguments("tr-TR", "_İptal", "_Seç", "_Aç", "_Kaydet")]
    [Arguments("zh-CN", "取消(_C)", "选择(_S)", "打开(_O)", "保存(_S)")]
    [Arguments("zh-TW", "取消(_C)", "選取(_S)", "開啟(_O)", "儲存(_S)")]
    public async Task GtkButtonsUseUiCulture(string culture, string cancel, string select, string open, string save)
    {
        var previous = CultureInfo.CurrentUICulture;
        string[] actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = [CommonDialogResources.GetString("GtkDialogCancel"), CommonDialogResources.GetString("GtkDialogSelect"),
                CommonDialogResources.GetString("GtkDialogOpen"), CommonDialogResources.GetString("GtkDialogSave")];
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual[0]).IsEqualTo(cancel);
        await Assert.That(actual[1]).IsEqualTo(select);
        await Assert.That(actual[2]).IsEqualTo(open);
        await Assert.That(actual[3]).IsEqualTo(save);
    }

    /// <summary>The supplemental tree name follows the UI culture and parent fallback.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="expected">The accessible name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Folder navigation")]
    [Arguments("nl-NL", "Folder navigation")]
    [Arguments("cs-CZ", "Navigace složkami")]
    [Arguments("de-DE", "Ordnernavigation")]
    [Arguments("es-ES", "Navegación de carpetas")]
    [Arguments("fr-FR", "Navigation dans les dossiers")]
    [Arguments("fr-CA", "Navigation dans les dossiers")]
    [Arguments("it-IT", "Navigazione cartelle")]
    [Arguments("ja-JP", "フォルダー ナビゲーション")]
    [Arguments("ko-KR", "폴더 탐색")]
    [Arguments("pl-PL", "Nawigacja po folderach")]
    [Arguments("pt-BR", "Navegação de pastas")]
    [Arguments("ru-RU", "Навигация по папкам")]
    [Arguments("tr-TR", "Klasör gezintisi")]
    [Arguments("zh-CN", "文件夹导航")]
    [Arguments("zh-TW", "資料夾導覽")]
    public async Task FolderNavigationUsesUiCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = CommonDialogResources.GetString("FolderNavigationAccessibleName");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }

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

    /// <summary>File-dialog diagnostics use the matching WPF satellite resources.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="fileMessage">The expected empty-file-name message.</param>
    /// <param name="indexMessage">The expected invalid-filter-index message.</param>
    /// <param name="filterPrefix">The beginning of the invalid-filter message.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "Cannot access file because file name is null or empty.", "Filter index is not valid.", "Provided filter string is not valid.")]
    [Arguments("fr-FR", "Impossible d'accéder au fichier parce que le nom de fichier est vide ou a la valeur null.", "Index de filtre non valide.", "La chaîne de filtre fournie est non valide.")]
    [Arguments("fr-CA", "Impossible d'accéder au fichier parce que le nom de fichier est vide ou a la valeur null.", "Index de filtre non valide.", "La chaîne de filtre fournie est non valide.")]
    [Arguments("ja-JP", "ファイル名が NULL または空のため、ファイルにアクセスできません。", "フィルター インデックスが無効です。", "指定されたフィルター文字列は無効です。")]
    public async Task FileDialogDiagnosticsUseUiCulture(string culture, string fileMessage, string indexMessage, string filterPrefix)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actualFile;
        string actualIndex;
        string actualFilter;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actualFile = CommonDialogResources.GetString("FileNameMustNotBeNull");
            actualIndex = CommonDialogResources.GetString("FileDialogInvalidFilterIndex");
            actualFilter = CommonDialogResources.GetString("FileDialogInvalidFilter");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actualFile).IsEqualTo(fileMessage);
        await Assert.That(actualIndex).IsEqualTo(indexMessage);
        await Assert.That(actualFilter.StartsWith(filterPrefix, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Save prompts preserve WPF's translated text and path placeholder.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="createTemplate">The creation confirmation template.</param>
    /// <param name="overwriteTemplate">The overwrite confirmation template.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "'{0}' does not exist.\nDo you want to create it?", "'{0}' already exists.\nDo you want to replace it?")]
    [Arguments("fr-FR", "'{0}' n'existe pas.\nVoulez-vous le créer\u00A0?", "'{0}' existe déjà.\nVoulez-vous le remplacer\u00A0?")]
    [Arguments("fr-CA", "'{0}' n'existe pas.\nVoulez-vous le créer\u00A0?", "'{0}' existe déjà.\nVoulez-vous le remplacer\u00A0?")]
    [Arguments("ja-JP", "'{0}' は存在しません。\n作成しますか?", "'{0}' は既に存在します。\n置き換えますか?")]
    public async Task SavePromptsUseUiCulture(string culture, string createTemplate, string overwriteTemplate)
    {
        var previous = CultureInfo.CurrentUICulture;
        string create;
        string overwrite;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            create = CommonDialogResources.GetString("FileDialogCreatePrompt");
            overwrite = CommonDialogResources.GetString("FileDialogOverwritePrompt");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(create).IsEqualTo(createTemplate);
        await Assert.That(overwrite).IsEqualTo(overwriteTemplate);
    }

    /// <summary>The missing-file warning uses the WPF resource for the requested culture.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="expected">The missing-file warning template.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("en-US", "'{0}' does not exist.\nVerify that the file name is correct.")]
    [Arguments("fr-FR", "'{0}' n'existe pas.\nVérifiez que le nom de fichier est correct.")]
    [Arguments("fr-CA", "'{0}' n'existe pas.\nVérifiez que le nom de fichier est correct.")]
    [Arguments("ja-JP", "'{0}' は存在しません。\nファイル名が正しいことを確認してください。")]
    public async Task MissingFileWarningUsesUiCulture(string culture, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        string actual;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            actual = CommonDialogResources.GetString("FileDialogFileNotFound");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }
}
