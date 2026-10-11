// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF markup-child contract of items controls.</summary>
public sealed class ItemsControlAddChildTests
{
    /// <summary>The number of test values in the mixed item sequence.</summary>
    private const int MixedItemCount = 5;

    /// <summary>The number of items in the two-child cases.</summary>
    private const int PairCount = 2;

    /// <summary>ItemsControl advertises its items as markup content and implements IAddChild.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaresMarkupContentContract()
    {
        await Assert.That(typeof(IAddChild).IsAssignableFrom(typeof(ItemsControl))).IsTrue();
        var attribute = typeof(ItemsControl).GetCustomAttribute<ContentPropertyAttribute>();
        await Assert.That(attribute?.Name).IsEqualTo(nameof(ItemsControl.Items));
        await Assert.That(typeof(HeaderedItemsControl).GetCustomAttribute<ContentPropertyAttribute>()?.Name).IsEqualTo(nameof(ItemsControl.Items));
    }

    /// <summary>Both entry points add values, including null and whitespace, in order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddsObjectAndTextValuesVerbatim()
    {
        var owner = new ItemsControl();
        var child = new Border();
        var receiver = (IAddChild)owner;
        receiver.AddChild(child);
        receiver.AddChild(null!);
        receiver.AddText(string.Empty);
        receiver.AddText("  ");
        receiver.AddText(null!);
        await Assert.That(owner.Items.Count).IsEqualTo(MixedItemCount);
        await Assert.That(ReferenceEquals(owner.Items[0], child)).IsTrue();
        await Assert.That(owner.Items[1]).IsNull();
        await Assert.That(owner.Items[2]).IsEqualTo(string.Empty);
        await Assert.That(owner.Items[3]).IsEqualTo("  ");
        await Assert.That(owner.Items[4]).IsNull();
        await Assert.That(owner.HasItems).IsTrue();
        await Assert.That(ReferenceEquals(LogicalTreeHelper.GetParent(child), owner)).IsTrue();
    }

    /// <summary>The interface dispatches each protected virtual method independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatchesIndependentOverrides()
    {
        var owner = new RecordingItemsControl();
        var receiver = (IAddChild)owner;
        receiver.AddText("text");
        receiver.AddChild("object");
        await Assert.That(owner.TextCalls).IsEqualTo(1);
        await Assert.That(owner.ChildCalls).IsEqualTo(1);
        await Assert.That(owner.Items[0]).IsEqualTo("text");
        await Assert.That(owner.Items[1]).IsEqualTo("object");
    }

    /// <summary>The existing item collection enforces source mode and logical ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnforcesCollectionMutationRules()
    {
        var owner = new ItemsControl { ItemsSource = new[] { "source" } };
        var receiver = (IAddChild)owner;
        await Assert.That(() => receiver.AddChild("new")).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => receiver.AddText("new")).ThrowsExactly<InvalidOperationException>();

        var other = new ItemsControl();
        var child = new Border();
        ((IAddChild)other).AddChild(child);
        var local = new ItemsControl();
        await Assert.That(() => ((IAddChild)local).AddChild(child)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(local.Items.Count).IsEqualTo(0);
    }

    /// <summary>Runtime XAML uses the inherited Items content property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuntimeXamlAddsImplicitItems()
    {
        const string markup = """
            <ListBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <ListBoxItem /><ListBoxItem />
            </ListBox>
            """;
        var owner = (ListBox)XamlReader.Parse(markup);
        await Assert.That(owner.Items.Count).IsEqualTo(PairCount);
        await Assert.That(owner.Items[0]).IsTypeOf<ListBoxItem>();
        await Assert.That(owner.Items[1]).IsTypeOf<ListBoxItem>();
    }

    /// <summary>Runtime XAML adds textual items through the content contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuntimeXamlAddsTextItem()
    {
        const string markup = "<ItemsControl xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>hello</ItemsControl>";
        var owner = (ItemsControl)XamlReader.Parse(markup);
        await Assert.That(owner.Items.Count).IsEqualTo(1);
        await Assert.That(owner.Items[0]).IsEqualTo("hello");
    }

    /// <summary>Template factory children use the same IAddChild route.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateFactoryAddsItems()
    {
        var root = new FrameworkElementFactory(typeof(ItemsControl));
        root.AppendChild(new(typeof(Border)));
        root.AppendChild(new("text"));
        var template = new DataTemplate { VisualTree = root };
        template.Seal();
        var owner = (ItemsControl)template.LoadContent();
        await Assert.That(owner.Items.Count).IsEqualTo(PairCount);
        await Assert.That(owner.Items[0]).IsTypeOf<Border>();
        await Assert.That(owner.Items[1]).IsEqualTo("text");
    }

    /// <summary>Records the two virtual dispatch paths.</summary>
    private sealed class RecordingItemsControl : ItemsControl
    {
        /// <summary>Gets the number of object calls.</summary>
        internal int ChildCalls { get; private set; }

        /// <summary>Gets the number of text calls.</summary>
        internal int TextCalls { get; private set; }

        /// <inheritdoc/>
        protected override void AddChild(object value)
        {
            ChildCalls++;
            base.AddChild(value);
        }

        /// <inheritdoc/>
        protected override void AddText(string text)
        {
            TextCalls++;
            base.AddText(text);
        }
    }
}
