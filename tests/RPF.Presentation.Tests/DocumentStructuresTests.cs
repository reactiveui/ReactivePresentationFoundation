// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Markup;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public XPS document-structure API and its markup behavior.</summary>
public class DocumentStructuresTests
{
    /// <summary>The XPS semantic document-structure namespace.</summary>
    private const string XpsNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The internal child-list property used by semantic structures.</summary>
    private const string BlockChildrenProperty = "BlockElementList";

    /// <summary>Checks the child types accepted by each structure container.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StructureContainersAcceptOnlyTheirWpfChildKinds()
    {
        var named = new NamedElement();
        var paragraph = new ParagraphStructure { named };
        ((IAddChild)new FigureStructure()).AddChild(named);

        var list = new ListStructure { new() };
        var table = new TableStructure { new() };
        ((IAddChild)new SectionStructure()).AddChild(paragraph);
        ((IAddChild)new SectionStructure()).AddChild(new FigureStructure());
        ((IAddChild)new SectionStructure()).AddChild(list);
        ((IAddChild)new SectionStructure()).AddChild(table);

        _ = new ListItemStructure { paragraph, table, list, new FigureStructure() };

        var row = new TableRowStructure { new() };
        await Assert.That(() => ((IAddChild)new TableStructure()).AddChild(row)).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new SectionStructure()).AddChild(new StoryBreak())).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new ParagraphStructure()).AddChild(new StoryBreak())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)new FigureStructure()).AddChild(paragraph)).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new ListStructure()).AddChild(new TableRowGroupStructure())).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new ListItemStructure()).AddChild(new StoryBreak())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)new TableRowStructure()).AddChild(paragraph)).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new TableRowGroupStructure()).AddChild(new TableCellStructure())).Throws<ArgumentException>();
        await Assert.That(static () => ((IAddChild)new TableCellStructure()).AddChild(new StoryBreak())).Throws<ArgumentException>();
    }

    /// <summary>Checks the child types accepted by story-fragment containers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StoryFragmentContainersAcceptOnlyTheirWpfChildKinds()
    {
        var fragments = new StoryFragments();
        var fragment = new StoryFragment();
        fragments.Add(fragment);
        fragment.Add(new SectionStructure());
        fragment.Add(new ParagraphStructure());
        fragment.Add(new FigureStructure());
        fragment.Add(new ListStructure());
        fragment.Add(new TableStructure());
        fragment.Add(new StoryBreak());

        await Assert.That(() => ((IAddChild)fragments).AddChild(new NamedElement())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)fragment).AddChild(new ListItemStructure())).Throws<ArgumentException>();
        ((IAddChild)fragments).AddText("ignored markup text");
        ((IAddChild)fragment).AddText("ignored markup text");
    }

    /// <summary>Checks null validation and the unvalidated span values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicAddMethodsRejectNullAndSpanValuesRemainUnvalidated()
    {
        await Assert.That(static () => new SectionStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ParagraphStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new FigureStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ListStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ListItemStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TableStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TableRowGroupStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TableRowStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TableCellStructure().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new StoryFragments().Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new StoryFragment().Add(null!)).Throws<ArgumentNullException>();

        var cell = new TableCellStructure();
        await Assert.That(cell.RowSpan).IsEqualTo(1);
        await Assert.That(cell.ColumnSpan).IsEqualTo(1);
        cell.RowSpan = 0;
        const int negativeSpan = -3;
        cell.ColumnSpan = negativeSpan;
        await Assert.That(cell.RowSpan).IsEqualTo(0);
        await Assert.That(cell.ColumnSpan).IsEqualTo(negativeSpan);
    }

    /// <summary>Checks WPF enumeration behavior and markup content metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumerationAndMarkupContentMetadataMatchWpfBehavior()
    {
        var section = new SectionStructure();
        await Assert.That(() => ((IEnumerable<BlockElement>)section).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(() => ((IEnumerable)section).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<NamedElement>)new ParagraphStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<NamedElement>)new FigureStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<ListItemStructure>)new ListStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<BlockElement>)new ListItemStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<TableRowGroupStructure>)new TableStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<TableRowStructure>)new TableRowGroupStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<TableCellStructure>)new TableRowStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<BlockElement>)new TableCellStructure()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<StoryFragment>)new StoryFragments()).GetEnumerator()).Throws<NotSupportedException>();
        await Assert.That(static () => ((IEnumerable<BlockElement>)new StoryFragment()).GetEnumerator()).Throws<NotSupportedException>();

        var fragmentsContent = typeof(StoryFragments).GetCustomAttribute<ContentPropertyAttribute>();
        var fragmentContent = typeof(StoryFragment).GetCustomAttribute<ContentPropertyAttribute>();
        await Assert.That(fragmentsContent).IsNotNull();
        await Assert.That(fragmentContent).IsNotNull();
        await Assert.That(fragmentsContent!.Name).IsEqualTo("StoryFragmentList");
        await Assert.That(fragmentContent!.Name).IsEqualTo(BlockChildrenProperty);
    }

    /// <summary>Checks public type shape, add signatures, and the XPS namespace mapping.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicConstructorsMatchWpf()
    {
        Type[] publicTypes =
        [
            typeof(BlockElement),
            typeof(StoryBreak),
            typeof(NamedElement),
            typeof(SectionStructure),
            typeof(ParagraphStructure),
            typeof(FigureStructure),
            typeof(ListStructure),
            typeof(ListItemStructure),
            typeof(TableStructure),
            typeof(TableRowGroupStructure),
            typeof(TableRowStructure),
            typeof(TableCellStructure),
            typeof(StoryFragments),
            typeof(StoryFragment),
        ];

        foreach (var type in publicTypes)
        {
            await Assert.That(type.IsPublic).IsTrue();
            await Assert.That(type.IsSealed).IsFalse();
            await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNotNull();
        }

        await Assert.That(typeof(SemanticBasicElement).IsPublic).IsTrue();
        await Assert.That(typeof(SemanticBasicElement).IsSealed).IsFalse();

        var baseConstructor = typeof(SemanticBasicElement).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);
        await Assert.That(baseConstructor).IsNotNull();
        await Assert.That(baseConstructor!.IsAssembly).IsTrue();
        await Assert.That(typeof(SemanticBasicElement).GetConstructor(Type.EmptyTypes)).IsNull();
    }

    /// <summary>Checks the exact typed Add signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicAddSignaturesMatchWpf()
    {
        (Type Type, Type ParameterType)[] addMethods =
        [
            (typeof(SectionStructure), typeof(BlockElement)),
            (typeof(ParagraphStructure), typeof(NamedElement)),
            (typeof(FigureStructure), typeof(NamedElement)),
            (typeof(ListStructure), typeof(ListItemStructure)),
            (typeof(ListItemStructure), typeof(BlockElement)),
            (typeof(TableStructure), typeof(TableRowGroupStructure)),
            (typeof(TableRowGroupStructure), typeof(TableRowStructure)),
            (typeof(TableRowStructure), typeof(TableCellStructure)),
            (typeof(TableCellStructure), typeof(BlockElement)),
            (typeof(StoryFragments), typeof(StoryFragment)),
            (typeof(StoryFragment), typeof(BlockElement)),
        ];

        foreach (var (type, parameterType) in addMethods)
        {
            var add = type.GetMethod(nameof(SectionStructure.Add), [parameterType]);
            await Assert.That(add).IsNotNull();
            await Assert.That(add!.ReturnType).IsEqualTo(typeof(void));
        }
    }

    /// <summary>Checks the assembly exports the XPS namespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XpsNamespaceMappingMatchesWpf()
    {
        var mappings = typeof(BlockElement).Assembly.GetCustomAttributes<XmlnsDefinitionAttribute>();
        var foundXpsMapping = false;
        foreach (XmlnsDefinitionAttribute mapping in mappings)
        {
            if (mapping.XmlNamespace == XpsNamespace && mapping.ClrNamespace == "System.Windows.Documents.DocumentStructures")
            {
                foundXpsMapping = true;
                break;
            }
        }

        await Assert.That(foundXpsMapping).IsTrue();
    }

    /// <summary>Checks accepted children are retained in insertion order by the source-backed storage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptedChildrenAreStoredInInsertionOrder()
    {
        const int expectedChildCount = 2;
        var section = new SectionStructure();
        var paragraph = new ParagraphStructure();
        var figure = new FigureStructure();
        ((IAddChild)section).AddChild(paragraph);
        ((IAddChild)section).AddChild(figure);
        var sectionChildren = GetStoredChildren(section, BlockChildrenProperty);
        await Assert.That(sectionChildren.Count).IsEqualTo(expectedChildCount);
        await Assert.That(sectionChildren[0]).IsSameReferenceAs(paragraph);
        await Assert.That(sectionChildren[1]).IsSameReferenceAs(figure);

        var paragraphChild = new NamedElement { NameReference = "target" };
        ((IAddChild)paragraph).AddChild(paragraphChild);
        var paragraphChildren = GetStoredChildren(paragraph, BlockChildrenProperty);
        await Assert.That(paragraphChildren.Count).IsEqualTo(1);
        await Assert.That(paragraphChildren[0]).IsSameReferenceAs(paragraphChild);

        var fragments = new StoryFragments();
        var firstFragment = new StoryFragment { StoryName = "first" };
        var secondFragment = new StoryFragment { StoryName = "second" };
        ((IAddChild)fragments).AddChild(firstFragment);
        ((IAddChild)fragments).AddChild(secondFragment);
        var storedFragments = GetStoredChildren(fragments, "StoryFragmentList");
        await Assert.That(storedFragments.Count).IsEqualTo(expectedChildCount);
        await Assert.That(storedFragments[0]).IsSameReferenceAs(firstFragment);
        await Assert.That(storedFragments[1]).IsSameReferenceAs(secondFragment);

        var storyFragment = new StoryFragment();
        var storyParagraph = new ParagraphStructure();
        var storyBreak = new StoryBreak();
        ((IAddChild)storyFragment).AddChild(storyParagraph);
        ((IAddChild)storyFragment).AddChild(storyBreak);
        var storyChildren = GetStoredChildren(storyFragment, BlockChildrenProperty);
        await Assert.That(storyChildren.Count).IsEqualTo(expectedChildCount);
        await Assert.That(storyChildren[0]).IsSameReferenceAs(storyParagraph);
        await Assert.That(storyChildren[1]).IsSameReferenceAs(storyBreak);
    }

    /// <summary>Loads a paragraph and named child from the XPS XML namespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XpsNamespaceMarkupLoadsAndStoresNamedChildren()
    {
        const string markup = $"<ParagraphStructure xmlns=\"{XpsNamespace}\"><NamedElement NameReference=\"target\" /></ParagraphStructure>";
        using var reader = new XamlXmlReader(new StringReader(markup), WpfXamlReader.GetWpfSchemaContext());

        object loaded = WpfXamlReader.Load(reader);

        await Assert.That(loaded).IsTypeOf<ParagraphStructure>();
        var paragraph = (ParagraphStructure)loaded;
        var children = GetStoredChildren(paragraph, BlockChildrenProperty);
        await Assert.That(children.Count).IsEqualTo(1);
        await Assert.That(children[0]).IsTypeOf<NamedElement>();
        await Assert.That(((NamedElement)children[0]!).NameReference).IsEqualTo("target");
    }

    /// <summary>Reads a source-backed child list for compatibility assertions.</summary>
    /// <param name="instance">The structure whose child storage is inspected.</param>
    /// <param name="propertyName">The internal storage property name.</param>
    /// <returns>The stored child list.</returns>
    private static IList GetStoredChildren(object instance, string propertyName)
    {
        Type declaringType = instance switch
        {
            StoryFragments => typeof(StoryFragments),
            StoryFragment => typeof(StoryFragment),
            _ => typeof(SemanticBasicElement),
        };
        PropertyInfo property = declaringType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (IList)(property.GetValue(instance) ?? throw new InvalidOperationException($"Storage property '{propertyName}' returned null."));
    }
}
