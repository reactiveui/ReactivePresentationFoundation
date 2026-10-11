// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native attached font-weight access independently of a text element's CLR property.</summary>
public sealed class TextElementFontWeightAccessorTests
{
    /// <summary>Gets the arbitrary-target and native font-weight combinations.</summary>
    /// <returns>The supported target and weight cases.</returns>
    public static IEnumerable<(string Target, FontWeight Weight)> Weights()
    {
        foreach (var target in new[] { "object", "run" })
        {
            yield return (target, FontWeights.Light);
            yield return (target, FontWeights.Normal);
            yield return (target, FontWeights.Bold);
        }
    }

    /// <summary>Reads the native default from ordinary dependency objects and text runs.</summary>
    /// <param name="target">The target kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("object")]
    [Arguments("run")]
    public async Task ReadsNativeDefault(string target)
    {
        DependencyObject element = target == "run" ? new Run() : new DependencyObject();
        await Assert.That(TextElement.GetFontWeight(element)).IsEqualTo(FontWeights.Normal);
        await Assert.That(element.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Writes the existing attached dependency property rather than separate accessor state.</summary>
    /// <param name="target">The target kind.</param>
    /// <param name="weight">The assigned native weight.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Weights))]
    public async Task RoundTripsNativeAttachedValue(string target, FontWeight weight)
    {
        DependencyObject element = target == "run" ? new Run() : new DependencyObject();
        TextElement.SetFontWeight(element, weight);
        await Assert.That(TextElement.GetFontWeight(element)).IsEqualTo(weight);
        await Assert.That(element.ReadLocalValue(TextElement.FontWeightProperty)).IsEqualTo((object)weight);
        if (element is not Run run)
        {
            return;
        }

        await Assert.That(run.FontWeight).IsEqualTo(weight);
    }

    /// <summary>Matches native null-target exception type and parameter.</summary>
    /// <param name="operation">The getter or setter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("get")]
    [Arguments("set")]
    public async Task RejectsNullElement(string operation)
    {
        Action action = operation == "get"
            ? static () => _ = TextElement.GetFontWeight(null)
            : static () => TextElement.SetFontWeight(null, FontWeights.Bold);
        var error = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("element");
    }

    /// <summary>Matches exact native static declarations and oblivious target metadata.</summary>
    /// <param name="name">The attached accessor name.</param>
    /// <param name="count">The declared parameter count.</param>
    /// <param name="returnType">The declared return type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(TextElement.GetFontWeight), 1, typeof(FontWeight))]
    [Arguments(nameof(TextElement.SetFontWeight), 2, typeof(void))]
    public async Task DeclaresNativeStaticAccessor(string name, int count, Type returnType)
    {
        var method = typeof(TextElement).GetMethod(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var parameters = method.GetParameters();
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(parameters.Length).IsEqualTo(count);
        await Assert.That(parameters[0].Name).IsEqualTo("element");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        if (count > 1)
        {
            await Assert.That(parameters[1].Name).IsEqualTo("value");
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(FontWeight));
        }

        var attributeCount = 0;
        foreach (var attribute in method.GetCustomAttributesData())
        {
            if (attribute.AttributeType.Namespace != "System.Runtime.CompilerServices")
            {
                attributeCount++;
            }
        }

        await Assert.That(attributeCount).IsEqualTo(0);
    }

    /// <summary>Shares inherited and local font weight with ordinary inline formatting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharesInheritedFormattingAndLocalPrecedence()
    {
        Span parent = new();
        Run child = new("text");
        parent.Inlines.Add(child);
        TextElement.SetFontWeight(parent, FontWeights.Bold);
        await Assert.That(TextElement.GetFontWeight(child)).IsEqualTo(FontWeights.Bold);
        await Assert.That(child.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        TextElement.SetFontWeight(child, FontWeights.Light);
        TextElement.SetFontWeight(parent, FontWeights.Normal);
        await Assert.That(TextElement.GetFontWeight(child)).IsEqualTo(FontWeights.Light);
        child.ClearValue(TextElement.FontWeightProperty);
        await Assert.That(TextElement.GetFontWeight(child)).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>Preserves native dependency-object thread affinity for both accessors.</summary>
    /// <param name="operation">The getter or setter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("get")]
    [Arguments("set")]
    public async Task PreservesTargetThreadAffinity(string operation)
    {
        DependencyObject element = new();
        TaskCompletionSource<Exception?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Thread worker = new(() =>
        {
            try
            {
                if (operation == "get")
                {
                    _ = TextElement.GetFontWeight(element);
                }
                else
                {
                    TextElement.SetFontWeight(element, FontWeights.Bold);
                }

                completion.SetResult(null);
            }
            catch (Exception exception)
            {
                completion.SetResult(exception);
            }
        })
        {
            IsBackground = true,
        };
        worker.Start();
        var error = await completion.Task;
        await Assert.That(error?.GetType()).IsEqualTo(typeof(InvalidOperationException));
    }
}
