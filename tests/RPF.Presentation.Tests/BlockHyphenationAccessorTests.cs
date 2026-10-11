// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native attached hyphenation access independently of a text element's CLR property.</summary>
public sealed class BlockHyphenationAccessorTests
{
    /// <summary>Names the paragraph target case.</summary>
    private const string ParagraphTarget = "paragraph";

    /// <summary>Gets the arbitrary-target and native hyphenation combinations.</summary>
    /// <returns>The supported target and preference cases.</returns>
    public static IEnumerable<(string Target, bool Enabled)> Preferences()
    {
        foreach (var target in new[] { "object", ParagraphTarget })
        {
            yield return (target, false);
            yield return (target, true);
        }
    }

    /// <summary>Reads the native default from ordinary dependency objects and paragraphs.</summary>
    /// <param name="target">The target kind.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("object")]
    [Arguments(ParagraphTarget)]
    public async Task ReadsNativeDefault(string target)
    {
        DependencyObject element = target == ParagraphTarget ? new Paragraph() : new DependencyObject();
        await Assert.That(Block.GetIsHyphenationEnabled(element)).IsFalse();
        await Assert.That(element.ReadLocalValue(Block.IsHyphenationEnabledProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Writes the existing attached dependency property rather than separate accessor state.</summary>
    /// <param name="target">The target kind.</param>
    /// <param name="enabled">The automatic hyphenation preference.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Preferences))]
    public async Task RoundTripsNativeAttachedValue(string target, bool enabled)
    {
        DependencyObject element = target == ParagraphTarget ? new Paragraph() : new DependencyObject();
        Block.SetIsHyphenationEnabled(element, enabled);
        await Assert.That(Block.GetIsHyphenationEnabled(element)).IsEqualTo(enabled);
        await Assert.That(element.ReadLocalValue(Block.IsHyphenationEnabledProperty)).IsEqualTo((object)enabled);
        if (element is not Paragraph run)
        {
            return;
        }

        await Assert.That(run.IsHyphenationEnabled).IsEqualTo(enabled);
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
            ? static () => _ = Block.GetIsHyphenationEnabled(null)
            : static () => Block.SetIsHyphenationEnabled(null, true);
        var error = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("element");
    }

    /// <summary>Matches exact native static declarations and oblivious target metadata.</summary>
    /// <param name="name">The attached accessor name.</param>
    /// <param name="count">The declared parameter count.</param>
    /// <param name="returnType">The declared return type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(Block.GetIsHyphenationEnabled), 1, typeof(bool))]
    [Arguments(nameof(Block.SetIsHyphenationEnabled), 2, typeof(void))]
    public async Task DeclaresNativeStaticAccessor(string name, int count, Type returnType)
    {
        var method = typeof(Block).GetMethod(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var parameters = method.GetParameters();
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(parameters.Length).IsEqualTo(count);
        await Assert.That(parameters[0].Name).IsEqualTo("element");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        if (count > 1)
        {
            await Assert.That(parameters[1].Name).IsEqualTo("value");
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(bool));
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

    /// <summary>Shares inherited and local hyphenation with ordinary block formatting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharesInheritedFormattingAndLocalPrecedence()
    {
        Section parent = new();
        Paragraph child = new();
        parent.Blocks.Add(child);
        Block.SetIsHyphenationEnabled(parent, true);
        await Assert.That(Block.GetIsHyphenationEnabled(child)).IsTrue();
        await Assert.That(child.ReadLocalValue(Block.IsHyphenationEnabledProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        Block.SetIsHyphenationEnabled(child, true);
        Block.SetIsHyphenationEnabled(parent, false);
        await Assert.That(Block.GetIsHyphenationEnabled(child)).IsTrue();
        child.ClearValue(Block.IsHyphenationEnabledProperty);
        await Assert.That(Block.GetIsHyphenationEnabled(child)).IsFalse();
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
                    _ = Block.GetIsHyphenationEnabled(element);
                }
                else
                {
                    Block.SetIsHyphenationEnabled(element, true);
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

    /// <summary>Matches the inherited native layout metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UsesNativeFrameworkMetadata()
    {
        var metadata = (FrameworkPropertyMetadata)Block.IsHyphenationEnabledProperty.GetMetadata(typeof(Paragraph));
        await Assert.That((bool)metadata.DefaultValue!).IsFalse();
        await Assert.That(Block.IsHyphenationEnabledProperty.ValidateValueCallback).IsNull();
        await Assert.That(Block.IsHyphenationEnabledProperty.ReadOnly).IsFalse();
        await Assert.That(metadata.Inherits).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsTrue();
    }
}
