// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the localization attribute's reference shape, defaults and rejected mutations.</summary>
public sealed class LocalizabilityAttributeContractTests
{
    /// <summary>The reference constructor parameter name.</summary>
    private const string CategoryParameter = "category";

    /// <summary>The attribute exposes the canonical constructor, accessors and application targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicShapeAndAttributeUsageMatchReference()
    {
        var type = typeof(LocalizabilityAttribute);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(Attribute));
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        var parameters = type.GetConstructors()[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        var parameter = parameters[0];
        await Assert.That(parameter.Name).IsEqualTo(CategoryParameter);
        await Assert.That(parameter.ParameterType).IsEqualTo(typeof(LocalizationCategory));
        await Assert.That(parameter.IsOptional).IsFalse();
        await Assert.That(type.GetProperty(nameof(LocalizabilityAttribute.Category))!.CanWrite).IsFalse();
        await Assert.That(type.GetProperty(nameof(LocalizabilityAttribute.Readability))!.SetMethod!.IsPublic).IsTrue();
        await Assert.That(type.GetProperty(nameof(LocalizabilityAttribute.Modifiability))!.SetMethod!.IsPublic).IsTrue();
        await Assert.That(usage.ValidOn).IsEqualTo(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Field | AttributeTargets.Property);
        await Assert.That(usage.AllowMultiple).IsFalse();
        await Assert.That(usage.Inherited).IsTrue();
    }

    /// <summary>Every defined category starts readable and modifiable, including the special categories.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllCategoriesRetainTheirValueAndUseReferenceDefaults()
    {
        foreach (var category in Enum.GetValues<LocalizationCategory>())
        {
            var attribute = new LocalizabilityAttribute(category);
            await Assert.That(attribute.Category).IsEqualTo(category);
            await Assert.That(attribute.Readability).IsEqualTo(Readability.Readable);
            await Assert.That(attribute.Modifiability).IsEqualTo(Modifiability.Modifiable);
        }
    }

    /// <summary>The constructor rejects values on both sides of its inclusive enum range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndefinedCategoriesUseCanonicalEnumArgumentDiagnostic()
    {
        foreach (var value in new[] { int.MinValue, -1, (int)LocalizationCategory.NeverLocalize + 1, int.MaxValue })
        {
            var failure = await Assert.That(() => new LocalizabilityAttribute((LocalizationCategory)value)).Throws<InvalidEnumArgumentException>();
            await Assert.That(failure!.ParamName).IsEqualTo(CategoryParameter);
            await Assert.That(failure.Message).IsEqualTo(new InvalidEnumArgumentException(CategoryParameter, value, typeof(LocalizationCategory)).Message);
        }
    }

    /// <summary>Each named setting is accepted independently, and invalid assignments preserve both values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SettersValidateBeforeMutatingAndAllowExplicitInheritance()
    {
        var attribute = new LocalizabilityAttribute(LocalizationCategory.Text);
        foreach (var readability in Enum.GetValues<Readability>())
        {
            foreach (var modifiability in Enum.GetValues<Modifiability>())
            {
                attribute.Readability = readability;
                attribute.Modifiability = modifiability;
                await AssertRejectedSetterValues(attribute, readability, modifiability);
            }
        }
    }

    /// <summary>Checks invalid assignments against a previously accepted pair of settings.</summary>
    /// <param name="attribute">The configured attribute.</param>
    /// <param name="readability">The readability that must survive rejected assignments.</param>
    /// <param name="modifiability">The modifiability that must survive rejected assignments.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRejectedSetterValues(LocalizabilityAttribute attribute, Readability readability, Modifiability modifiability)
    {
        foreach (var value in new[] { int.MinValue, -1, (int)Readability.Inherit + 1, int.MaxValue })
        {
            var readFailure = await Assert.That(() => attribute.Readability = (Readability)value).Throws<InvalidEnumArgumentException>();
            var modifyFailure = await Assert.That(() => attribute.Modifiability = (Modifiability)value).Throws<InvalidEnumArgumentException>();
            await Assert.That(readFailure!.ParamName).IsEqualTo("Readability");
            await Assert.That(modifyFailure!.ParamName).IsEqualTo("Modifiability");
            await Assert.That(readFailure.Message).IsEqualTo(new InvalidEnumArgumentException(nameof(Readability), value, typeof(Readability)).Message);
            await Assert.That(modifyFailure.Message).IsEqualTo(new InvalidEnumArgumentException(nameof(Modifiability), value, typeof(Modifiability)).Message);
            await Assert.That(attribute.Readability).IsEqualTo(readability);
            await Assert.That(attribute.Modifiability).IsEqualTo(modifiability);
            await Assert.That(attribute.Category).IsEqualTo(LocalizationCategory.Text);
        }
    }
}
