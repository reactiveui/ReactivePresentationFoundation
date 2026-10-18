// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Checks diagnostics against frozen canonical XML values, never product-derived expectations.</summary>
public sealed partial class FontFamilyMapTests
{
    /// <summary>The resource base name corresponding to the product helper type.</summary>
    private const string ResourceBaseName = "System.Windows.Media.FontFamilyMapResources";

    /// <summary>The canonical invalid-range diagnostic resource key.</summary>
    private const string InvalidRangeKey = "CompositeFontInvalidUnicodeRange";

    /// <summary>The canonical positive-scale diagnostic resource key.</summary>
    private const string PositiveScaleKey = "PropertyMustBeGreaterThanZero";

    /// <summary>The canonical NaN-scale diagnostic resource key.</summary>
    private const string NaNScaleKey = "PropertyValueCannotBeNaN";

    /// <summary>Every satellite contains exactly three canonical keys and yields exact diagnostics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "SST1523", Justification = "The frozen resource vectors and diagnostics share one culture-restoring scope for the complete satellite contract.")]
    public async Task AllResourceValuesKeysAndPublicDiagnosticsMatchCanonicalXml()
    {
        (string Culture, string InvalidRange, string PositiveScale, string NaNScale)[] rows =
        [
            (string.Empty, "Unicode range is not valid.", "'{0}' property value must be greater than zero.", "'{0}' property value cannot be NaN."),
            ("cs", "Neplatný rozsah Unicode.", "Hodnota vlastnosti {0} musí být větší než nula.", "Hodnota vlastnosti {0} nemůže být NaN."),
            ("de", "Ungültiger Unicodebereich.", "Der Eigenschaftswert \"{0}\" muss größer Null sein.", "Der Eigenschaftswert \"{0}\" darf nicht \"NaN\" sein."),
            ("es", "El intervalo Unicode no es válido.", "El valor de la propiedad '{0}' debe ser mayor que cero.", "El valor de la propiedad '{0}' no puede ser NaN."),
            ("fr", "Plage Unicode non valide.", "La valeur de la propriété '{0}' doit être supérieure à zéro.", "La valeur de la propriété '{0}' ne peut pas être NaN."),
            ("it", "Intervallo Unicode non valido.", "Il valore della proprietà '{0}' deve essere maggiore di zero.", "Il valore della proprietà '{0}' non può essere NaN."),
            ("ja", "Unicode 範囲が無効です。", "'{0}' プロパティ値は、0 より大きい必要があります。", "'{0}' プロパティ値は、NaN にできません。"),
            ("ko", "유니코드 범위가 잘못되었습니다.", "'{0}' 속성 값은 0보다 커야 합니다.", "'{0}' 속성 값은 NaN일 수 없습니다."),
            ("pl", "Nieprawidłowy zakres Unicode.", "Wartość właściwości „{0}” musi być większa od zera.", "Wartość właściwości „{0}” nie może być równa NaN."),
            ("pt-BR", "O intervalo Unicode não é válido.", "O valor da propriedade '{0}' deve ser maior que zero.", "O valor da propriedade '{0}' não pode ser NaN."),
            ("ru", "Недопустимый диапазон Юникода.", "Значение свойства \"{0}\" должно быть больше 0.", "Значение свойства \"{0}\" не может быть равно NaN."),
            ("tr", "Unicode aralığı geçerli değil.", "'{0}' özellik değeri sıfırdan büyük olmalıdır.", "'{0}' özellik değeri NaN olamaz."),
            ("zh-Hans", "Unicode 范围无效。", "“{0}”属性值必须大于零。", "“{0}”属性值不能为 NaN。"),
            ("zh-Hant", "Unicode 範圍無效。", "'{0}' 屬性值必須大於零。", "'{0}' 屬性值不能是 NaN。")
        ];
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        var manager = new ResourceManager(ResourceBaseName, typeof(FontFamilyMap).Assembly);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (var row in rows)
            {
                var culture = CultureInfo.GetCultureInfo(row.Culture);
                CultureInfo.CurrentUICulture = culture;
                var set = manager.GetResourceSet(culture, true, false)!;
                var entries = 0;
                foreach (DictionaryEntry entry in set)
                {
                    await Assert.That(entry.Key is string).IsTrue();
                    await Assert.That(entry.Key is InvalidRangeKey or PositiveScaleKey or NaNScaleKey).IsTrue();
                    ++entries;
                }

                await Assert.That(entries).IsEqualTo(3);
                await Assert.That(set.GetString(InvalidRangeKey)).IsEqualTo(row.InvalidRange);
                await Assert.That(set.GetString(PositiveScaleKey)).IsEqualTo(row.PositiveScale);
                await Assert.That(set.GetString(NaNScaleKey)).IsEqualTo(row.NaNScale);
                var map = new FontFamilyMap { Unicode = SingleUnicode, Scale = 2 };
                var rangeError = Capture(() => map.Unicode = "G");
                var nanError = Capture(() => map.Scale = double.NaN);
                var positiveError = Capture(() => map.Scale = 0);
                await Assert.That(rangeError is FormatException { InnerException: null }).IsTrue();
                await Assert.That(rangeError!.Message).IsEqualTo(row.InvalidRange);
                await Assert.That(nanError is ArgumentException { ParamName: null, InnerException: null }).IsTrue();
                await Assert.That(nanError!.Message).IsEqualTo(string.Format(CultureInfo.CurrentCulture, row.NaNScale, nameof(FontFamilyMap.Scale)));
                await Assert.That(positiveError is ArgumentException { ParamName: null, InnerException: null }).IsTrue();
                await Assert.That(positiveError!.Message).IsEqualTo(string.Format(CultureInfo.CurrentCulture, row.PositiveScale, nameof(FontFamilyMap.Scale)));
                await Assert.That(map.Unicode).IsEqualTo(SingleUnicode);
                await Assert.That(map.Scale).IsEqualTo(2D);
            }

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-AT");
            await Assert.That(Capture(static () => new FontFamilyMap().Unicode = "G")!.Message).IsEqualTo("Ungültiger Unicodebereich.");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("af-ZA");
            await Assert.That(Capture(static () => new FontFamilyMap().Unicode = "G")!.Message).IsEqualTo("Unicode range is not valid.");

            // The public diagnostics pass a property name; a direct helper probe checks numeric culture formatting too.
            var helper = typeof(FontFamilyMap).Assembly.GetType(ResourceBaseName)!;
            var format = helper.GetMethod("Format", BindingFlags.Static | BindingFlags.NonPublic)!;
            await Assert.That((string)format.Invoke(null, ["{0:N1}", new object[] { 1.5D }])!).IsEqualTo("1,5");
        }
        finally
        {
            manager.ReleaseAllResources();
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
