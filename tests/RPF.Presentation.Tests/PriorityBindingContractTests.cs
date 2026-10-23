// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical priority definition, content and collection mutation contracts.</summary>
public sealed class PriorityBindingContractTests
{
    /// <summary>The number of directly declared public methods.</summary>
    private const int CanonicalMethodCount = 2;

    /// <summary>The replace mutation selector.</summary>
    private const int ReplaceOperation = 2;

    /// <summary>The remove-item mutation selector.</summary>
    private const int RemoveOperation = 3;

    /// <summary>The remove-index mutation selector.</summary>
    private const int RemoveAtOperation = 4;

    /// <summary>The flags selecting only directly declared public instance members.</summary>
    private const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>Checks the definition exposes only the canonical directly declared public members.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefinitionHasCanonicalPublicShape()
    {
        var type = typeof(PriorityBinding);
        var property = type.GetProperty(nameof(PriorityBinding.Bindings))!;
        var method = type.GetMethod(nameof(PriorityBinding.ShouldSerializeBindings))!;
        await Assert.That(type.BaseType).IsEqualTo(typeof(BindingBase));
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.GetConstructors(DeclaredPublic).Length).IsEqualTo(1);
        await Assert.That(type.GetProperties(DeclaredPublic).Length).IsEqualTo(1);
        await Assert.That(type.GetMethods(DeclaredPublic).Length).IsEqualTo(CanonicalMethodCount);
        await Assert.That(type.GetFields(DeclaredPublic).Length).IsEqualTo(0);
        await Assert.That(typeof(IAddChild).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetCustomAttribute<ContentPropertyAttribute>(inherit: false)!.Name).IsEqualTo(nameof(PriorityBinding.Bindings));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Collection<BindingBase>));
        await Assert.That(property.CanWrite).IsFalse();
        await Assert.That(property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()!.Visibility).IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()!.State).IsEqualTo(EditorBrowsableState.Never);
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks new instances own distinct stable collections and inherited defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAndSerializationTrackCollectionContents()
    {
        var definition = new PriorityBinding();
        var collection = definition.Bindings;
        await Assert.That(definition.Bindings).IsSameReferenceAs(collection);
        await Assert.That(ReferenceEquals(collection, new PriorityBinding().Bindings)).IsFalse();
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(definition.ShouldSerializeBindings()).IsFalse();
        await Assert.That(definition.FallbackValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(definition.TargetNullValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(definition.StringFormat).IsNull();
        await Assert.That(definition.BindingGroupName).IsEqualTo(string.Empty);
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsFalse();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsFalse();
        collection.Add(new Binding());
        await Assert.That(definition.ShouldSerializeBindings()).IsTrue();
        collection.Clear();
        await Assert.That(definition.ShouldSerializeBindings()).IsFalse();
    }

    /// <summary>Checks every supported mutation works before attachment and is rejected afterwards.</summary>
    /// <param name="operation">The mutation to exercise.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task CollectionMutationsRespectAttachment(int operation)
    {
        var mutable = CreateDefinition();
        var mutableAction = CreateMutation(mutable.Bindings, operation);
        mutableAction();
        var attached = CreateDefinition();
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, attached);
        var attachedAction = CreateMutation(attached.Bindings, operation);
        await Assert.That(attachedAction).Throws<InvalidOperationException>();
        await Assert.That(attached.Bindings.Count).IsEqualTo(1);
    }

    /// <summary>Checks null and child-type validation win over sealing for valid insert and set indices.</summary>
    /// <param name="sealedCollection">Whether the definition has been attached.</param>
    /// <param name="operation">The insertion or replacement operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(true, 0)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    public async Task CollectionValidatesItemsBeforeSealing(bool sealedCollection, int operation)
    {
        var definition = CreateDefinition();
        if (sealedCollection)
        {
            _ = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        }

        await Assert.That(CreateAssignment(definition.Bindings, operation, null!)).Throws<ArgumentNullException>();
        await Assert.That(CreateAssignment(definition.Bindings, operation, new MultiBinding())).Throws<NotSupportedException>();
        await Assert.That(CreateAssignment(definition.Bindings, operation, new PriorityBinding())).Throws<NotSupportedException>();
        await Assert.That(definition.Bindings.Count).IsEqualTo(1);
    }

    /// <summary>Checks collection index checks and removal of absent children retain Collection behavior.</summary>
    /// <param name="sealedCollection">Whether the definition has been attached.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CollectionIndexValidationPrecedesOverrides(bool sealedCollection)
    {
        var definition = CreateDefinition();
        if (sealedCollection)
        {
            _ = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        }

        await Assert.That(() => definition.Bindings.Insert(-1, null!)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => definition.Bindings[-1] = null!).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => definition.Bindings.RemoveAt(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(definition.Bindings.Remove(new Binding())).IsFalse();
        await Assert.That(definition.Bindings.Count).IsEqualTo(1);
    }

    /// <summary>Checks explicit markup child insertion preserves canonical null and invalid-type exceptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupChildrenFollowCanonicalValidation()
    {
        var definition = new PriorityBinding();
        var content = (IAddChild)definition;
        var child = new Binding();
        content.AddChild(child);
        await Assert.That(definition.Bindings[0]).IsSameReferenceAs(child);
        await Assert.That(() => content.AddChild(null!)).Throws<NullReferenceException>();
        await Assert.That(() => content.AddChild(new())).Throws<ArgumentException>();
        await Assert.That(() => content.AddChild(new MultiBinding())).Throws<NotSupportedException>();
        await Assert.That(() => content.AddChild(new PriorityBinding())).Throws<NotSupportedException>();
        _ = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(() => content.AddChild(new Binding())).Throws<InvalidOperationException>();
        await Assert.That(() => content.AddChild(new MultiBinding())).Throws<NotSupportedException>();
        await Assert.That(() => content.AddChild(null!)).Throws<NullReferenceException>();
    }

    /// <summary>Checks null and Unicode whitespace content is accepted before and after attachment.</summary>
    /// <param name="sealedCollection">Whether the definition has been attached.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MarkupTextAcceptsOnlyNullAndWhitespace(bool sealedCollection)
    {
        var definition = new PriorityBinding();
        if (sealedCollection)
        {
            _ = new TextBlock().SetBinding(TextBlock.TextProperty, definition);
        }

        var content = (IAddChild)definition;
        content.AddText(null!);
        content.AddText(string.Empty);
        content.AddText(" \t\r\n\u2003");
        await Assert.That(() => content.AddText(" text ")).Throws<ArgumentException>();
        await Assert.That(definition.Bindings.Count).IsEqualTo(0);
    }

    /// <summary>Checks an empty definition can attach, reuse its snapshot, and reject collection changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyDefinitionCanAttachAndRemainReusable()
    {
        var definition = new PriorityBinding();
        var first = new TextBlock();
        var second = new TextBlock();
        var firstExpression = first.SetBinding(TextBlock.TextProperty, definition);
        var secondExpression = second.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(firstExpression).IsTypeOf<PriorityBindingExpression>();
        await Assert.That(secondExpression).IsTypeOf<PriorityBindingExpression>();
        await Assert.That(ReferenceEquals(firstExpression, secondExpression)).IsFalse();
        await Assert.That(definition.ShouldSerializeBindings()).IsFalse();
        await Assert.That(() => definition.Bindings.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => definition.Bindings.Add(new Binding())).Throws<InvalidOperationException>();
        await Assert.That(() => definition.Bindings.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => definition.Bindings.Add(new MultiBinding())).Throws<NotSupportedException>();
    }

    /// <summary>Creates an unattached definition with one valid single-source child.</summary>
    /// <returns>The populated definition.</returns>
    private static PriorityBinding CreateDefinition() => new() { Bindings = { new Binding() } };

    /// <summary>Creates a collection mutation without invoking it.</summary>
    /// <param name="bindings">The collection to mutate.</param>
    /// <param name="operation">The selected operation.</param>
    /// <returns>The deferred mutation.</returns>
    private static Action CreateMutation(Collection<BindingBase> bindings, int operation) => operation switch
    {
        0 => () => bindings.Add(new Binding()),
        1 => () => bindings.Insert(0, new Binding()),
        ReplaceOperation => () => bindings[0] = new Binding(),
        RemoveOperation => () => bindings.Remove(bindings[0]),
        RemoveAtOperation => () => bindings.RemoveAt(0),
        _ => bindings.Clear,
    };

    /// <summary>Creates an insertion or replacement using an intentionally invalid item.</summary>
    /// <param name="bindings">The collection to mutate.</param>
    /// <param name="operation">The selected operation.</param>
    /// <param name="item">The item whose validation is under test.</param>
    /// <returns>The deferred assignment.</returns>
    private static Action CreateAssignment(Collection<BindingBase> bindings, int operation, BindingBase item) => operation switch
    {
        0 => () => bindings.Add(item),
        1 => () => bindings.Insert(0, item),
        _ => () => bindings[0] = item,
    };
}
