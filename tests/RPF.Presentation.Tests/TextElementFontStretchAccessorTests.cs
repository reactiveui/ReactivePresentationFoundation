// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native attached font-stretch access independently of a text element's CLR property.</summary>
public sealed class TextElementFontStretchAccessorTests
{
    /// <summary>Gets the arbitrary-target and native font-stretch combinations.</summary>
    /// <returns>The supported target and stretch cases.</returns>
    public static IEnumerable<(string Target, FontStretch Weight)> Stretches()
    {
        foreach (var target in new[] { "object", "run" })
        {
            yield return (target, FontStretches.Condensed);
            yield return (target, FontStretches.Normal);
            yield return (target, FontStretches.Expanded);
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
        await Assert.That(TextElement.GetFontStretch(element)).IsEqualTo(FontStretches.Normal);
        await Assert.That(element.ReadLocalValue(TextElement.FontStretchProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Writes the existing attached dependency property rather than separate accessor state.</summary>
    /// <param name="target">The target kind.</param>
    /// <param name="stretch">The assigned native stretch.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Stretches))]
    public async Task RoundTripsNativeAttachedValue(string target, FontStretch stretch)
    {
        DependencyObject element = target == "run" ? new Run() : new DependencyObject();
        TextElement.SetFontStretch(element, stretch);
        await Assert.That(TextElement.GetFontStretch(element)).IsEqualTo(stretch);
        await Assert.That(element.ReadLocalValue(TextElement.FontStretchProperty)).IsEqualTo((object)stretch);
        if (element is not Run run)
        {
            return;
        }

        await Assert.That(run.FontStretch).IsEqualTo(stretch);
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
            ? static () => _ = TextElement.GetFontStretch(null)
            : static () => TextElement.SetFontStretch(null, FontStretches.Expanded);
        var error = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("element");
    }

    /// <summary>Matches exact native static declarations and oblivious target metadata.</summary>
    /// <param name="name">The attached accessor name.</param>
    /// <param name="count">The declared parameter count.</param>
    /// <param name="returnType">The declared return type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(TextElement.GetFontStretch), 1, typeof(FontStretch))]
    [Arguments(nameof(TextElement.SetFontStretch), 2, typeof(void))]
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
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(FontStretch));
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

    /// <summary>Shares inherited and local font stretch with ordinary inline formatting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharesInheritedFormattingAndLocalPrecedence()
    {
        Span parent = new();
        Run child = new("text");
        parent.Inlines.Add(child);
        TextElement.SetFontStretch(parent, FontStretches.Expanded);
        await Assert.That(TextElement.GetFontStretch(child)).IsEqualTo(FontStretches.Expanded);
        await Assert.That(child.ReadLocalValue(TextElement.FontStretchProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        TextElement.SetFontStretch(child, FontStretches.Condensed);
        TextElement.SetFontStretch(parent, FontStretches.Normal);
        await Assert.That(TextElement.GetFontStretch(child)).IsEqualTo(FontStretches.Condensed);
        child.ClearValue(TextElement.FontStretchProperty);
        await Assert.That(TextElement.GetFontStretch(child)).IsEqualTo(FontStretches.Normal);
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
                    _ = TextElement.GetFontStretch(element);
                }
                else
                {
                    TextElement.SetFontStretch(element, FontStretches.Expanded);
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
