// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete WPF 10.0.13 DataFormat carrier contract.</summary>
[NotInParallel]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1000", Justification = "Focused exception and reflection checks favor direct contract expressions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Counts and signed boundaries are pinned contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "Each method covers one cohesive parity concern.")]
public sealed class DataFormatTests
{
    /// <summary>The declared public-member binding scope.</summary>
    private const BindingFlags DeclaredPublic =
        BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;

    /// <summary>The private resource base owned by the candidate assembly.</summary>
    private const string ResourceBaseName = "System.Windows.DataFormatResources";

    /// <summary>Valid names retain identity and signed ID boundaries without normalization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesNameIdentityAndSignedIdBoundaries()
    {
        (string Name, int Id)[] values =
        [
            ("Text", 0),
            (" ", -1),
            ("\tcustom\0format ", int.MinValue),
            (new string('x', 32), int.MaxValue),
        ];

        foreach (var (name, id) in values)
        {
            var value = new DataFormat(name, id);
            await Assert.That(value.Name).IsSameReferenceAs(name);
            await Assert.That(value.Id).IsEqualTo(id);
        }
    }

    /// <summary>A null name fails first with the canonical parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullNameThrowsArgumentNullException()
    {
        var failure = await Assert.That(() => _ = new DataFormat(null!, int.MaxValue)).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("name");
    }

    /// <summary>The neutral and 13 canonical satellites contain one exact diagnostic and normal parent-culture fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyNameUsesEveryCanonicalCulture()
    {
        (string Name, string Value)[] values =
        [
            (string.Empty, "Empty string is not a valid value for parameter 'format'."),
            ("cs", "Prázdný řetězec není platnou hodnotou pro parametr format."),
            ("de", "Leere Zeichenfolge ist kein gültiger Wert für Parameter \"format\"."),
            ("es", "Una cadena vacía no es un valor válido para el parámetro 'format'."),
            ("fr", "Une chaîne vide n'est pas une valeur valide pour le paramètre 'format'."),
            ("it", "Una stringa vuota non rappresenta un valore valido per il parametro 'format'."),
            ("ja", "空の文字列は、パラメーター 'format' の有効な値ではありません。"),
            ("ko", "빈 문자열은 매개 변수 'format'에 대한 잘못된 값입니다."),
            ("pl", "Pusty ciąg jest nieprawidłową wartością dla parametru „format”."),
            ("pt-BR", "A cadeia de caracteres vazia não é um valor válido para o parâmetro 'format'."),
            ("ru", "Пустая строка не является допустимым значением параметра \"format\"."),
            ("tr", "Boş dize 'format' parametresi için geçerli bir değer değildir."),
            ("zh-Hans", "空字符串不是参数“format”的有效值。"),
            ("zh-Hant", "空字串不是參數 'format' 的有效值。"),
        ];
        var previousUi = CultureInfo.CurrentUICulture;
        var resources = new ResourceManager(ResourceBaseName, typeof(DataFormat).Assembly);
        try
        {
            foreach (var (name, expected) in values)
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var resourceSet = resources.GetResourceSet(culture, true, false);
                await Assert.That(resourceSet).IsNotNull();
                var entries = 0;
                foreach (DictionaryEntry entry in resourceSet!)
                {
                    await Assert.That(entry.Key).IsEqualTo("DataObject_EmptyFormatNotAllowed");
                    ++entries;
                }

                await Assert.That(entries).IsEqualTo(1);
                await Assert.That(resourceSet.GetString("DataObject_EmptyFormatNotAllowed")).IsEqualTo(expected);
                var failure = await Assert.That(() => _ = new DataFormat(string.Empty, 0)).Throws<ArgumentException>();
                await Assert.That(failure!.ParamName).IsNull();
                await Assert.That(failure.Message).IsEqualTo(expected);
            }

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var fallback = await Assert.That(() => _ = new DataFormat(string.Empty, 0)).Throws<ArgumentException>();
            await Assert.That(fallback!.Message).IsEqualTo("Une chaîne vide n'est pas une valeur valide pour le paramètre 'format'.");
        }
        finally
        {
            resources.ReleaseAllResources();
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    /// <summary>The candidate matches the exact public REF surface, nullable-oblivious signatures, and deliberate zero-interface shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatchesPinnedPublicShape()
    {
        var type = typeof(DataFormat);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.DataFormat");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetNestedTypes(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetFields(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(DeclaredPublic).Length).IsEqualTo(2);
        await Assert.That(type.GetProperties(DeclaredPublic).Length).IsEqualTo(2);
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);

        var constructors = type.GetConstructors(DeclaredPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var parameters = constructors[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(2);
        await Assert.That(parameters[0].Name).IsEqualTo("name");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(string));
        await Assert.That(parameters[0].IsOptional || parameters[0].HasDefaultValue || parameters[0].IsOut).IsFalse();
        await Assert.That(parameters[1].Name).IsEqualTo("id");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(int));
        await Assert.That(parameters[1].IsOptional || parameters[1].HasDefaultValue || parameters[1].IsOut).IsFalse();
        var nullability = new NullabilityInfoContext();
        await Assert.That(nullability.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);

        var name = type.GetProperty(nameof(DataFormat.Name), DeclaredPublic)!;
        var id = type.GetProperty(nameof(DataFormat.Id), DeclaredPublic)!;
        await Assert.That(name.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(id.PropertyType).IsEqualTo(typeof(int));
        await Assert.That(name.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(id.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(name.GetMethod!.IsPublic && !name.GetMethod.IsVirtual).IsTrue();
        await Assert.That(id.GetMethod!.IsPublic && !id.GetMethod.IsVirtual).IsTrue();
        await Assert.That(name.SetMethod).IsNull();
        await Assert.That(id.SetMethod).IsNull();
        await Assert.That(nullability.Create(name).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
