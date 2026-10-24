// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks insertion constructor metadata against the audited .NET 10 WPF reference assembly.</summary>
public sealed class TextBlockInlineInsertionMetadataTests
{
    /// <summary>Insertion constructors retain exact argument names, types and nullable-oblivious contracts.</summary>
    /// <param name="ownerType">The type declaring the overload.</param>
    /// <param name="contentType">The first parameter type.</param>
    /// <param name="contentName">The first parameter name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), typeof(Inline), "childInline")]
    [Arguments(typeof(Bold), typeof(Inline), "childInline")]
    [Arguments(typeof(Italic), typeof(Inline), "childInline")]
    [Arguments(typeof(Underline), typeof(Inline), "childInline")]
    [Arguments(typeof(Run), typeof(string), "text")]
    public async Task InsertionOverloadMatchesWpfMetadata(Type ownerType, Type contentType, string contentName)
    {
        var constructor = ownerType.GetConstructor([contentType, typeof(TextPointer)]);
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsPublic).IsTrue();
        await Assert.That(constructor.IsStatic).IsFalse();
        await Assert.That(constructor.DeclaringType).IsEqualTo(ownerType);
        var parameters = constructor.GetParameters();
        const int ParameterCount = 2;
        await Assert.That(parameters.Length).IsEqualTo(ParameterCount);
        await CheckParameter(parameters[0], contentType, contentName, 0);
        await CheckParameter(parameters[1], typeof(TextPointer), "insertionPosition", 1);
    }

    /// <summary>The LineBreak insertion overload accepts one required but nullable-oblivious pointer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LineBreakInsertionOverloadMatchesWpfMetadata()
    {
        var constructor = typeof(LineBreak).GetConstructor([typeof(TextPointer)]);
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsPublic).IsTrue();
        await Assert.That(constructor.IsStatic).IsFalse();
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        await CheckParameter(parameters[0], typeof(TextPointer), "insertionPosition", 0);
    }

    /// <summary>The existing one-argument constructors keep the same public metadata after delegation.</summary>
    /// <param name="ownerType">The type declaring the overload.</param>
    /// <param name="contentType">The parameter type.</param>
    /// <param name="contentName">The parameter name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), typeof(Inline), "childInline")]
    [Arguments(typeof(Run), typeof(string), "text")]
    public async Task ExistingDelegatingOverloadRetainsWpfMetadata(Type ownerType, Type contentType, string contentName)
    {
        var constructor = ownerType.GetConstructor([contentType]);
        await Assert.That(constructor).IsNotNull();
        var parameters = constructor!.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        await CheckParameter(parameters[0], contentType, contentName, 0);
    }

    /// <summary>Null text is accepted by the existing Run constructor without publishing a local text value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExistingRunConstructorRetainsNullTextDefault()
    {
        var run = new Run(null);
        await Assert.That(run.Text).IsEqualTo(string.Empty);
        await Assert.That(run.ReadLocalValue(Run.TextProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Checks a reference parameter's exact signature and nullability metadata.</summary>
    /// <param name="parameter">The reflected parameter.</param>
    /// <param name="parameterType">The expected parameter type.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="position">The expected zero-based position.</param>
    /// <returns>The assertions.</returns>
    private static async Task CheckParameter(ParameterInfo parameter, Type parameterType, string name, int position)
    {
        await Assert.That(parameter.Name).IsEqualTo(name);
        await Assert.That(parameter.ParameterType).IsEqualTo(parameterType);
        await Assert.That(parameter.Position).IsEqualTo(position);
        await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameter.IsOptional).IsFalse();
        await Assert.That(parameter.HasDefaultValue).IsFalse();
        var nullability = new NullabilityInfoContext().Create(parameter);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }
}
