// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks TextOptions nullable metadata and its canonical null argument contract.</summary>
public sealed class TextOptionsContractTests
{
    /// <summary>Public dependency-property fields and element parameters remain nullable-oblivious like WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicReferenceAnnotationsMatchWpf()
    {
        var context = new NullabilityInfoContext();
        var type = typeof(TextOptions);
        await Assert.That(context.Create(type.GetField(nameof(TextOptions.TextFormattingModeProperty))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetField(nameof(TextOptions.TextHintingModeProperty))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetField(nameof(TextOptions.TextRenderingModeProperty))!).ReadState).IsEqualTo(NullabilityState.Unknown);

        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.GetTextFormattingMode));
        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.GetTextHintingMode));
        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.GetTextRenderingMode));
        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.SetTextFormattingMode));
        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.SetTextHintingMode));
        await AssertElementParameterIsUnknown(context, type, nameof(TextOptions.SetTextRenderingMode));
    }

    /// <summary>All six attached-property accessors reject a null element with the parameter name element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullElementUsesCanonicalParameterNameForEveryAccessor()
    {
        await AssertNullElementFailure(static () => TextOptions.GetTextFormattingMode(null!));
        await AssertNullElementFailure(static () => TextOptions.GetTextHintingMode(null!));
        await AssertNullElementFailure(static () => TextOptions.GetTextRenderingMode(null!));
        await AssertNullElementFailure(static () => TextOptions.SetTextFormattingMode(null!, TextFormattingMode.Ideal));
        await AssertNullElementFailure(static () => TextOptions.SetTextHintingMode(null!, TextHintingMode.Auto));
        await AssertNullElementFailure(static () => TextOptions.SetTextRenderingMode(null!, TextRenderingMode.Auto));
    }

    /// <summary>Asserts that the named one-parameter method has an oblivious element parameter.</summary>
    /// <param name="context">The reflection nullability reader.</param>
    /// <param name="type">The TextOptions type.</param>
    /// <param name="methodName">The public accessor name.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertElementParameterIsUnknown(NullabilityInfoContext context, Type type, string methodName)
    {
        var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var parameters = method.GetParameters();
        await Assert.That(parameters.Length > 0 && parameters[0].Name == "element").IsTrue();
        await Assert.That(context.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Captures a null failure and verifies its canonical exception and parameter name.</summary>
    /// <param name="action">An attached-property accessor called with a null element.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task AssertNullElementFailure(Action action)
    {
        ArgumentNullException? failure = null;
        try
        {
            action();
        }
        catch (ArgumentNullException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.ParamName).IsEqualTo("element");
    }
}
