// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native item-presence dependency property and publication state.</summary>
public sealed class ItemsControlHasItemsTests
{
    /// <summary>The populated single-item count.</summary>
    private const int SingleCount = 1;

    /// <summary>The source item used by filtered views.</summary>
    private const string SourceItem = "item";

    /// <summary>The public declaration and read-only metadata match native WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclarationMatchesNative()
    {
        var property = typeof(ItemsControl).GetProperty(nameof(ItemsControl.HasItems))!;
        var metadata = (FrameworkPropertyMetadata)ItemsControl.HasItemsProperty.GetMetadata(typeof(ItemsControl));
        var field = typeof(ItemsControl).GetField(nameof(ItemsControl.HasItemsProperty))!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.SetMethod is null && property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetCustomAttribute<BindableAttribute>()!.Bindable).IsFalse();
        await Assert.That(property.GetCustomAttribute<BrowsableAttribute>()!.Browsable).IsFalse();
        await Assert.That(field.IsStatic && field.IsInitOnly).IsTrue();
        await Assert.That(ItemsControl.HasItemsProperty.ReadOnly).IsTrue();
        await Assert.That((bool)metadata.DefaultValue).IsFalse();
        await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender || metadata.Inherits || metadata.IsNotDataBindable).IsFalse();
    }

    /// <summary>Ordinary writes and binding installation cannot bypass the computed property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPresenceRejectsWritesAndBindings()
    {
        var owner = new ItemsControl();
        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(() => owner.SetValue(ItemsControl.HasItemsProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => owner.SetBinding(ItemsControl.HasItemsProperty, new Binding())).Throws<ArgumentException>();
        await Assert.That(owner.HasItems).IsFalse();
    }

    /// <summary>The protected hook and public item observers see the accepted presence state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalMutationsPublishPresenceBeforeItemHooks()
    {
        var owner = new PresenceProbe();
        var coherent = true;
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => coherent &= owner.HasItems == !owner.Items.IsEmpty;
        _ = owner.Items.Add(SourceItem);
        await Assert.That(owner.HasItems).IsTrue();
        owner.Items.RemoveAt(0);
        await Assert.That(owner.HasItems).IsFalse();
        _ = owner.Items.Add(SourceItem);
        owner.Items.Clear();
        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(coherent && owner.Coherent).IsTrue();
    }

    /// <summary>Child initialization precedes the accepted add notification and presence transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildInitializationObservesPreviousPresence()
    {
        var owner = new ItemsControl();
        var child = new Border();
        var observed = false;
        child.Initialized += (_, _) => observed = !owner.HasItems && owner.Items.Count == SingleCount;
        _ = owner.Items.Add(child);
        await Assert.That(observed && owner.HasItems).IsTrue();
    }

    /// <summary>Source projection and filter resets update item presence from the accepted snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceViewFilteringAndRemovalUpdatePresence()
    {
        var source = new ObservableCollection<string> { SourceItem };
        var view = new ListCollectionView(source) { Filter = static _ => false };
        var owner = new PresenceProbe { ItemsSource = view };
        await Assert.That(owner.HasItems).IsFalse();
        view.Filter = null!;
        await Assert.That(owner.HasItems).IsTrue();
        source.Clear();
        await Assert.That(owner.HasItems).IsFalse();
        source.Add(SourceItem);
        await Assert.That(owner.HasItems).IsTrue();
        owner.ItemsSource = null;
        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(owner.Coherent).IsTrue();
    }

    /// <summary>An explicit local-view refresh publishes the projected presence transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalViewRefreshUpdatesPresence()
    {
        var owner = new PresenceProbe();
        _ = owner.Items.Add(SourceItem);
        owner.Items.Filter = static _ => false;
        owner.Items.Refresh();
        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(owner.Items.IsEmpty).IsTrue();
        owner.Items.Filter = null!;
        await Assert.That(owner.HasItems).IsTrue();
        await Assert.That(owner.Coherent).IsTrue();
    }

    /// <summary>Logical enumeration follows accepted presence while the model parent remains assigned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenceGatesLogicalEnumerationWithoutRemovingModelParent()
    {
        var owner = new ItemsControl();
        var child = new Border();
        var hiddenDuringInitialization = false;
        child.Initialized += (_, _) => hiddenDuringInitialization = FirstLogicalChild(owner) is null;
        _ = owner.Items.Add(child);
        await Assert.That(hiddenDuringInitialization).IsTrue();
        await Assert.That(FirstLogicalChild(owner)).IsSameReferenceAs(child);
        owner.Items.Filter = static _ => false;
        owner.Items.Refresh();
        await Assert.That(FirstLogicalChild(owner) is not null).IsFalse();
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        owner.Items.Filter = null!;
        await Assert.That(FirstLogicalChild(owner)).IsSameReferenceAs(child);
    }

    /// <summary>A presence observer failure preserves the committed item and skips the item hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenceFailurePreservesNativeCommitAndLaterRecovery()
    {
        var owner = new PresenceProbe { ThrowOnPresence = true };
        await Assert.That(() => owner.Items.Add(SourceItem)).Throws<InvalidOperationException>();
        await Assert.That(owner.HasItems).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(SingleCount);
        await Assert.That(owner.ItemHookCalls).IsEqualTo(0);
        owner.Items.Clear();
        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(owner.ItemHookCalls).IsEqualTo(SingleCount);
    }

    /// <summary>Reads the only possible logical slot without allocating a projected sequence.</summary>
    /// <param name="owner">The owner with zero or one direct model child.</param>
    /// <returns>The first logical child, or null.</returns>
    private static object? FirstLogicalChild(ItemsControl owner)
    {
        var cursor = LogicalTreeHelper.GetChildren(owner).GetEnumerator();
        try
        {
            return cursor.MoveNext() ? cursor.Current : null;
        }
        finally
        {
            (cursor as IDisposable)?.Dispose();
        }
    }

    /// <summary>Captures the state observed by the native protected collection hook.</summary>
    private sealed class PresenceProbe : ItemsControl
    {
        /// <summary>The native-style user callback failure.</summary>
        private const string CallbackFailure = "presence callback failed";

        /// <summary>Gets whether every item hook observed the committed item-presence state.</summary>
        internal bool Coherent { get; private set; } = true;

        /// <summary>Gets or sets whether the next presence transition throws.</summary>
        internal bool ThrowOnPresence { get; set; }

        /// <summary>Gets the number of accepted item hook calls.</summary>
        internal int ItemHookCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != HasItemsProperty || !ThrowOnPresence)
            {
                return;
            }

            ThrowOnPresence = false;
            throw new InvalidOperationException(CallbackFailure);
        }

        /// <inheritdoc/>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            ItemHookCalls++;
            Coherent &= HasItems == !Items.IsEmpty;
            base.OnItemsChanged(e);
        }
    }
}
