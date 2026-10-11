// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using System.Xaml.Schema;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks public schema construction semantics independently of native metadata rooting.</summary>
public sealed class TextBlockNativeXamlConstructionTests
{
    /// <summary>The text passed to constructors that accept an argument.</summary>
    private const string ConstructorText = "constructor argument";

    /// <summary>Creates fresh exact framework instances for both representations of no arguments.</summary>
    /// <param name="type">The exact framework runtime type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlock))]
    [Arguments(typeof(FlowDocument))]
    [Arguments(typeof(Paragraph))]
    [Arguments(typeof(Run))]
    public async Task CachedInvokerConstructsFreshInstancesForNullAndEmptyArguments(Type type)
    {
        XamlType descriptor = WpfXamlReader.GetWpfSchemaContext().GetXamlType(type);
        XamlTypeInvoker invoker = descriptor.Invoker;
        object first = invoker.CreateInstance(null!);
        object second = invoker.CreateInstance([]);
        object third = invoker.CreateInstance(null!);

        await Assert.That(first.GetType()).IsEqualTo(type);
        await Assert.That(second.GetType()).IsEqualTo(type);
        await Assert.That(third.GetType()).IsEqualTo(type);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, third)).IsFalse();
        await Assert.That(ReferenceEquals(second, third)).IsFalse();
        await Assert.That(descriptor.Invoker).IsSameReferenceAs(invoker);
    }

    /// <summary>Preserves each framework constructor that consumes a nonempty argument list.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NonzeroArgumentConstructorsRetainTheirInputs()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        Run textBlockInline = new(ConstructorText);
        Run paragraphInline = new(ConstructorText);
        Paragraph documentBlock = new();

        var textBlock = (TextBlock)schema.GetXamlType(typeof(TextBlock)).Invoker.CreateInstance([textBlockInline]);
        var paragraph = (Paragraph)schema.GetXamlType(typeof(Paragraph)).Invoker.CreateInstance([paragraphInline]);
        var document = (FlowDocument)schema.GetXamlType(typeof(FlowDocument)).Invoker.CreateInstance([documentBlock]);
        var run = (Run)schema.GetXamlType(typeof(Run)).Invoker.CreateInstance([ConstructorText]);

        await Assert.That(textBlock.Inlines[0]).IsSameReferenceAs(textBlockInline);
        await Assert.That(textBlock.Text).IsEqualTo(string.Empty);
        await Assert.That(textBlockInline.Text).IsEqualTo(ConstructorText);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(paragraphInline);
        await Assert.That(document.Blocks[0]).IsSameReferenceAs(documentBlock);
        await Assert.That(run.Text).IsEqualTo(ConstructorText);
    }

    /// <summary>Does not discard unsupported nonempty arguments to use a framework default factory.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnsupportedNonzeroArgumentsStillFailConstructorResolution()
    {
        XamlTypeInvoker invoker = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlock)).Invoker;

        await Assert.That(() => invoker.CreateInstance([new object()])).Throws<MissingMethodException>();
    }

    /// <summary>Constructs a custom derived type through its own parameterless constructor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomDerivedDefaultConstructorIsNotReplacedByFrameworkFactory()
    {
        XamlTypeInvoker invoker = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(CustomDefaultTextBlock)).Invoker;
        object first = invoker.CreateInstance(null!);
        object second = invoker.CreateInstance([]);

        await Assert.That(first).IsTypeOf<CustomDefaultTextBlock>();
        await Assert.That(second).IsTypeOf<CustomDefaultTextBlock>();
        await Assert.That(((CustomDefaultTextBlock)first).Text).IsEqualTo(CustomDefaultTextBlock.InitialText);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    /// <summary>Keeps a custom argument-only constructor and rejects a missing default constructor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomArgumentOnlyTypeRetainsConstructorFailuresAndArguments()
    {
        XamlTypeInvoker invoker = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(CustomArgumentTextBlock)).Invoker;

        await Assert.That(() => invoker.CreateInstance(null!)).Throws<MissingMethodException>();
        await Assert.That(() => invoker.CreateInstance([])).Throws<MissingMethodException>();
        object loaded = invoker.CreateInstance([ConstructorText]);
        await Assert.That(loaded).IsTypeOf<CustomArgumentTextBlock>();
        await Assert.That(((CustomArgumentTextBlock)loaded).Text).IsEqualTo(ConstructorText);
    }

    /// <summary>A derived text block with observable custom default construction.</summary>
    public sealed class CustomDefaultTextBlock : TextBlock
    {
        /// <summary>The value assigned by the custom constructor.</summary>
        internal const string InitialText = "custom default constructor";

        /// <summary>Initializes a new instance of the <see cref="CustomDefaultTextBlock"/> class.</summary>
        public CustomDefaultTextBlock() => Text = InitialText;
    }

    /// <summary>A derived text block that deliberately has no parameterless constructor.</summary>
    public sealed class CustomArgumentTextBlock : TextBlock
    {
        /// <summary>Initializes a new instance of the <see cref="CustomArgumentTextBlock"/> class.</summary>
        /// <param name="text">The text supplied to the custom constructor.</param>
        public CustomArgumentTextBlock(string text) => Text = text;
    }
}
