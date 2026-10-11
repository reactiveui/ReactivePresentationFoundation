// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native attached text-alignment access independently of a text element's CLR property.</summary>
public sealed class BlockTextAlignmentAccessorTests
{
    /// <summary>Names the paragraph target case.</summary>
    private const string ParagraphTarget = "paragraph";

    /// <summary>Gets the arbitrary-target and native text-alignment combinations.</summary>
    /// <returns>The supported target and alignment cases.</returns>
    public static IEnumerable<(string Target, TextAlignment Alignment)> Alignments()
    {
        foreach (var target in new[] { "object", ParagraphTarget })
        {
            yield return (target, TextAlignment.Center);
            yield return (target, TextAlignment.Left);
            yield return (target, TextAlignment.Right);
            yield return (target, TextAlignment.Justify);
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
        await Assert.That(Block.GetTextAlignment(element)).IsEqualTo(TextAlignment.Left);
        await Assert.That(element.ReadLocalValue(Block.TextAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Writes the existing attached dependency property rather than separate accessor state.</summary>
    /// <param name="target">The target kind.</param>
    /// <param name="alignment">The assigned native alignment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Alignments))]
    public async Task RoundTripsNativeAttachedValue(string target, TextAlignment alignment)
    {
        DependencyObject element = target == ParagraphTarget ? new Paragraph() : new DependencyObject();
        Block.SetTextAlignment(element, alignment);
        await Assert.That(Block.GetTextAlignment(element)).IsEqualTo(alignment);
        await Assert.That(element.ReadLocalValue(Block.TextAlignmentProperty)).IsEqualTo((object)alignment);
        if (element is not Paragraph run)
        {
            return;
        }

        await Assert.That(run.TextAlignment).IsEqualTo(alignment);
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
            ? static () => _ = Block.GetTextAlignment(null)
            : static () => Block.SetTextAlignment(null, TextAlignment.Right);
        var error = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("element");
    }

    /// <summary>Matches exact native static declarations and oblivious target metadata.</summary>
    /// <param name="name">The attached accessor name.</param>
    /// <param name="count">The declared parameter count.</param>
    /// <param name="returnType">The declared return type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(Block.GetTextAlignment), 1, typeof(TextAlignment))]
    [Arguments(nameof(Block.SetTextAlignment), 2, typeof(void))]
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
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(TextAlignment));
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

    /// <summary>Shares inherited and local text alignment with ordinary block formatting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharesInheritedFormattingAndLocalPrecedence()
    {
        Section parent = new();
        Paragraph child = new();
        parent.Blocks.Add(child);
        Block.SetTextAlignment(parent, TextAlignment.Right);
        await Assert.That(Block.GetTextAlignment(child)).IsEqualTo(TextAlignment.Right);
        await Assert.That(child.ReadLocalValue(Block.TextAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        Block.SetTextAlignment(child, TextAlignment.Center);
        Block.SetTextAlignment(parent, TextAlignment.Left);
        await Assert.That(Block.GetTextAlignment(child)).IsEqualTo(TextAlignment.Center);
        child.ClearValue(Block.TextAlignmentProperty);
        await Assert.That(Block.GetTextAlignment(child)).IsEqualTo(TextAlignment.Left);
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
                    _ = Block.GetTextAlignment(element);
                }
                else
                {
                    Block.SetTextAlignment(element, TextAlignment.Right);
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

    /// <summary>Rejects undefined alignment without changing any existing value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsUndefinedAlignment()
    {
        Paragraph element = new();
        Block.SetTextAlignment(element, TextAlignment.Justify);
        var error = await Assert.That(() => Block.SetTextAlignment(element, (TextAlignment)(-1))).Throws<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(element.TextAlignment).IsEqualTo(TextAlignment.Justify);
        error = await Assert.That(() => element.TextAlignment = (TextAlignment)(-1)).Throws<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(element.TextAlignment).IsEqualTo(TextAlignment.Justify);
    }

    /// <summary>Matches the inherited native layout metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UsesNativeFrameworkMetadata()
    {
        var metadata = (FrameworkPropertyMetadata)Block.TextAlignmentProperty.GetMetadata(typeof(Paragraph));
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)TextAlignment.Left);
        await Assert.That(metadata.Inherits).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsTrue();
    }
}
