// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

#nullable disable annotations

/// <summary>Preserves the framework's distinct designer category attribute identity.</summary>
internal sealed class CustomCategoryAttribute : CategoryAttribute
{
    /// <summary>The neutral content selector and category.</summary>
    private const string ContentName = "Content";

    /// <summary>The neutral navigation category.</summary>
    private const string NavigationName = "Navigation";

    /// <summary>Initializes a new instance of the <see cref="CustomCategoryAttribute"/> class.</summary>
    /// <param name="name">The framework category resource selector.</param>
    internal CustomCategoryAttribute(string name)
        : base(name)
    {
    }

    /// <inheritdoc/>
    protected override string GetLocalizedString(string value)
    {
        var culture = Globalization.CultureInfo.CurrentUICulture;
        while (culture.Name.Length > 0)
        {
            var names = culture.Name switch
            {
                "cs" => ("Obsah", "Navigace"),
                "de" => ("Inhalt", NavigationName),
                "es" => ("Contenido", "Exploración"),
                "fr" => ("Contenu", NavigationName),
                "it" => ("Contenuto", "Spostamento"),
                "ja" => ("コンテンツ", "ナビゲーション"),
                "ko" => ("내용", "탐색"),
                "pl" => ("Zawartość", "Nawigacja"),
                "pt-BR" => ("Conteúdo", "Navegação"),
                "ru" => ("Объект", "Навигация"),
                "tr" => ("İçerik", "Gezinme"),
                "zh-Hans" => ("内容", "导航"),
                "zh-Hant" => ("內容", "導覽"),
                _ => default,
            };
            if (names.Item1 is not null)
            {
                return value == ContentName ? names.Item1 : names.Item2;
            }

            culture = culture.Parent;
        }

        return value == ContentName ? ContentName : NavigationName;
    }
}
