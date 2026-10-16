// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks markup extension return and legacy expression metadata.</summary>
public sealed class MarkupExtensionReturnTypeAttributeTests
{
    /// <summary>Identifies the legacy expression property without invoking obsolete APIs in source.</summary>
    private const string ExpressionPropertyName = "ExpressionType";

    /// <summary>Matches the reference constructor diagnostic.</summary>
    private const string ConstructorMessage = "The expressionType argument is not used by the XAML parser. "
        + "To specify the expected return type, use MarkupExtensionReturnTypeAttribute(Type). "
        + "To specify custom handling for expression types, use XamlSetMarkupExtensionAttribute.";

    /// <summary>Matches the reference expression property diagnostic.</summary>
    private const string ExpressionMessage = "This is not used by the XAML parser. Please look at XamlSetMarkupExtensionAttribute.";

    /// <summary>Unspecified and explicitly null return metadata remain null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorsPreserveUnspecifiedAndNullTypes()
    {
        var unspecified = new System.Windows.Markup.MarkupExtensionReturnTypeAttribute();
        var explicitNull = new System.Windows.Markup.MarkupExtensionReturnTypeAttribute(null);
        var legacyNull = CreateLegacy(null, null);
        await Assert.That(unspecified.ReturnType).IsNull();
        await Assert.That(explicitNull.ReturnType).IsNull();
        await Assert.That(legacyNull.ReturnType).IsNull();
        await Assert.That(ExpressionProperty().GetValue(unspecified)).IsNull();
        await Assert.That(ExpressionProperty().GetValue(explicitNull)).IsNull();
        await Assert.That(ExpressionProperty().GetValue(legacyNull)).IsNull();
    }

    /// <summary>Typed constructors retain independent return and expression values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorsPreserveProvidedTypeMetadata()
    {
        var typed = new System.Windows.Markup.MarkupExtensionReturnTypeAttribute(typeof(string));
        var legacy = CreateLegacy(typeof(string), typeof(int));
        var nullReturn = CreateLegacy(null, typeof(int));
        var nullExpression = CreateLegacy(typeof(string), null);
        await Assert.That(typed.ReturnType).IsEqualTo(typeof(string));
        await Assert.That(ExpressionProperty().GetValue(typed)).IsNull();
        await Assert.That(legacy.ReturnType).IsEqualTo(typeof(string));
        await Assert.That(ExpressionProperty().GetValue(legacy)).IsEqualTo(typeof(int));
        await Assert.That(nullReturn.ReturnType).IsNull();
        await Assert.That(ExpressionProperty().GetValue(nullReturn)).IsEqualTo(typeof(int));
        await Assert.That(nullExpression.ReturnType).IsEqualTo(typeof(string));
        await Assert.That(ExpressionProperty().GetValue(nullExpression)).IsNull();
    }

    /// <summary>Class usage and obsolete diagnostics match the public compatibility contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttributeMetadataMatchesUsageAndObsoleteMessages()
    {
        var type = typeof(System.Windows.Markup.MarkupExtensionReturnTypeAttribute);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>() ?? throw new InvalidOperationException("Attribute usage is missing.");
        var constructorObsolete = LegacyConstructor().GetCustomAttribute<ObsoleteAttribute>() ?? throw new InvalidOperationException("Constructor obsoletion is missing.");
        var expressionObsolete = ExpressionProperty().GetCustomAttribute<ObsoleteAttribute>() ?? throw new InvalidOperationException("Expression obsoletion is missing.");
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(usage.ValidOn).IsEqualTo(AttributeTargets.Class);
        await Assert.That(usage.AllowMultiple).IsFalse();
        await Assert.That(usage.Inherited).IsTrue();
        await Assert.That(constructorObsolete.Message).IsEqualTo(ConstructorMessage);
        await Assert.That(constructorObsolete.IsError).IsFalse();
        await Assert.That(expressionObsolete.Message).IsEqualTo(ExpressionMessage);
        await Assert.That(expressionObsolete.IsError).IsFalse();
    }

    /// <summary>Invokes the legacy constructor through its public metadata.</summary>
    /// <param name="returnType">The return metadata to retain.</param>
    /// <param name="expressionType">The expression metadata to retain.</param>
    /// <returns>The constructed attribute.</returns>
    private static System.Windows.Markup.MarkupExtensionReturnTypeAttribute CreateLegacy(Type? returnType, Type? expressionType) =>
        (System.Windows.Markup.MarkupExtensionReturnTypeAttribute)LegacyConstructor().Invoke([returnType, expressionType]);

    /// <summary>Finds the public constructor accepting two type arguments.</summary>
    /// <returns>The legacy constructor metadata.</returns>
    private static ConstructorInfo LegacyConstructor() => typeof(System.Windows.Markup.MarkupExtensionReturnTypeAttribute).GetConstructor([typeof(Type), typeof(Type)])
        ?? throw new InvalidOperationException("Legacy constructor is missing.");

    /// <summary>Finds the public legacy expression metadata accessor.</summary>
    /// <returns>The expression property metadata.</returns>
    private static PropertyInfo ExpressionProperty() => typeof(System.Windows.Markup.MarkupExtensionReturnTypeAttribute).GetProperty(ExpressionPropertyName)
        ?? throw new InvalidOperationException("Expression property is missing.");
}
