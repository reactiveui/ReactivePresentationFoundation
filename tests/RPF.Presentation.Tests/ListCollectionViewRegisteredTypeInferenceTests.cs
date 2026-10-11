// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks opt-in collection-view type and constructor metadata.</summary>
[NotInParallel]
public sealed class ListCollectionViewRegisteredTypeInferenceTests
{
    /// <summary>The opt-in reflection fallback switch.</summary>
    private const string ReflectionSwitch = "RPF.CollectionViewReflectionFallbackEnabled";

    /// <summary>A directly constructed typed source uses generated metadata after a late switch change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedEmptyTypedSourceCanAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var view = new ListCollectionView(new List<GeneratedItem>());
            await Assert.That(view.CanAddNew).IsTrue();
            await Assert.That(view.AddNew()).IsTypeOf<GeneratedItem>();
            view.CommitNew();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Default views and source properties use generated metadata for directly constructed lists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedDefaultViewsCanAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var direct = (ListCollectionView)CollectionViewSource.GetDefaultView(new List<GeneratedDefaultItem>());
            var source = new CollectionViewSource { Source = new List<GeneratedSourceItem>() };
            var control = new ItemsControl { ItemsSource = new List<GeneratedControlItem>() };
            await Assert.That(direct.CanAddNew).IsTrue();
            await Assert.That(direct.AddNew()).IsTypeOf<GeneratedDefaultItem>();
            direct.CommitNew();
            var configured = (ListCollectionView)source.View;
            await Assert.That(configured.CanAddNew).IsTrue();
            await Assert.That(configured.AddNew()).IsTypeOf<GeneratedSourceItem>();
            configured.CommitNew();
            var items = (IEditableCollectionView)control.Items;
            await Assert.That(items.CanAddNew).IsTrue();
            await Assert.That(items.AddNew()).IsTypeOf<GeneratedControlItem>();
            items.CommitNew();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Direct list bindings and data contexts register their eventual default-view metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedBindingSourcesCanAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var binding = new Binding { Source = new List<GeneratedBindingItem>() };
            var element = new FrameworkElement { DataContext = new List<GeneratedContextItem>() };
            var content = new FrameworkContentElement { DataContext = new List<GeneratedContentContextItem>() };
            var bindingView = (ListCollectionView)CollectionViewSource.GetDefaultView(binding.Source);
            var contextView = (ListCollectionView)CollectionViewSource.GetDefaultView(element.DataContext);
            var contentView = (ListCollectionView)CollectionViewSource.GetDefaultView(content.DataContext);
            await Assert.That(bindingView.CanAddNew).IsTrue();
            await Assert.That(bindingView.AddNew()).IsTypeOf<GeneratedBindingItem>();
            bindingView.CommitNew();
            await Assert.That(contextView.CanAddNew).IsTrue();
            await Assert.That(contextView.AddNew()).IsTypeOf<GeneratedContextItem>();
            contextView.CommitNew();
            await Assert.That(contentView.CanAddNew).IsTrue();
            await Assert.That(contentView.AddNew()).IsTypeOf<GeneratedContentContextItem>();
            contentView.CommitNew();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A stable local and alias preserve their source metadata in registered-only mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedStableLocalSourceCanAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var source = new List<GeneratedLocalItem>();
            var alias = source;
            var view = new ListCollectionView(alias);
            await Assert.That(view.CanAddNew).IsTrue();
            var added = view.AddNew();
            await Assert.That(added).IsTypeOf<GeneratedLocalItem>();
            view.CommitNew();
            await Assert.That(source.Count).IsEqualTo(1);
            await Assert.That(source[0]).IsSameReferenceAs(added);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Generated metadata follows boxing and numeric conversions for representative items.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedUntypedSourcesHandleConvertedRepresentatives()
    {
        const int Marker = 5;
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var boxed = new ListCollectionView(new ArrayList { new int?(Marker) });
            var converted = new ListCollectionView(new GeneratedLongList { new int?(Marker) });
            await Assert.That(boxed.CanAddNew).IsFalse();
            await Assert.That(converted.CanAddNew).IsFalse();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An empty typed source can infer and construct a registered item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredEmptyTypedSourceCanAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<ConstructibleItem>));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ConstructibleItem));
            var source = new List<ConstructibleItem>();
            var view = new ListCollectionView(source);
            await Assert.That(view.CanAddNew).IsTrue();
            var item = view.AddNew();
            await Assert.That(item).IsTypeOf<ConstructibleItem>();
            view.CommitNew();
            await Assert.That(source.Count).IsEqualTo(1);
            await Assert.That(source[0]).IsSameReferenceAs(item);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An initially unknown item type is retried after a source item arrives.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredUntypedSourceRetriesUnknownItemType()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(ArrayList));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ConstructibleItem));
            var source = new ArrayList();
            var view = new ListCollectionView(source);
            await Assert.That(view.CanAddNew).IsFalse();
            _ = source.Add(new ConstructibleItem());
            await Assert.That(view.CanAddNew).IsTrue();
            await Assert.That(view.AddNew()).IsTypeOf<ConstructibleItem>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Missing and throwing constructors retain reflection's native results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredConstructorRetainsFailures()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<NoDefaultConstructor>));
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<ThrowingItem>));
            CollectionViewTypeRegistry.RegisterItemType(typeof(NoDefaultConstructor));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ThrowingItem));
            var missing = new ListCollectionView(new List<NoDefaultConstructor>());
            var throwing = new ListCollectionView(new List<ThrowingItem>());
            await Assert.That(missing.CanAddNew).IsFalse();
            await Assert.That(throwing.CanAddNew).IsTrue();
            await Assert.That(() => throwing.AddNew()).Throws<TargetInvocationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Custom-type providers select their declared registered constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredCustomTypeProviderSelectsConstructor()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(ArrayList));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ConstructibleItem));
            var view = new ListCollectionView(new ArrayList { new CustomItem() });
            await Assert.That(view.CanAddNew).IsTrue();
            await Assert.That(view.AddNew()).IsTypeOf<ConstructibleItem>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Custom Type objects must be registered by their exact identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTypeRegistrationUsesExactIdentity()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(ArrayList));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ConstructibleItem));
            var customType = new TypeDelegator(typeof(ConstructibleItem));
            var view = new ListCollectionView(new ArrayList { new DelegatedItem(customType) });
            await Assert.That(() => view.CanAddNew).Throws<InvalidOperationException>();
            CollectionViewTypeRegistry.RegisterItemType(customType);
            await Assert.That(view.CanAddNew).IsTrue();
            await Assert.That(view.AddNew()).IsTypeOf<ConstructibleItem>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Known missing constructor results stay cached after the representative changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredMissingConstructorResultIsCached()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(ArrayList));
            CollectionViewTypeRegistry.RegisterItemType(typeof(NoDefaultConstructor));
            CollectionViewTypeRegistry.RegisterItemType(typeof(ConstructibleItem));
            var source = new ArrayList { new NoDefaultConstructor(1) };
            var view = new ListCollectionView(source);
            await Assert.That(view.CanAddNew).IsFalse();
            source[0] = new ConstructibleItem();
            await Assert.That(view.CanAddNew).IsFalse();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Collection and item metadata can be registered independently and retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationsCanBeAddedAndRetried()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var source = CreateLateSource();
            var view = new ListCollectionView(source);
            await Assert.That(() => view.CanAddNew).Throws<InvalidOperationException>();
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<LateItem>));
            await Assert.That(() => view.CanAddNew).Throws<InvalidOperationException>();
            CollectionViewTypeRegistry.RegisterItemType(typeof(LateItem));
            await Assert.That(view.CanAddNew).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>ITypedList metadata is used without requiring collection type registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypedListMetadataTakesPrecedence()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var view = new ListCollectionView(new MetadataList());
            await Assert.That(view.ItemProperties).IsNotNull();
            await Assert.That(view.ItemProperties!.Count).IsEqualTo(0);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A registered empty typed source exposes its item's property metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredEmptyTypedSourceExposesItemProperties()
    {
        const string PropertyReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        var previousPropertyReflection = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        ReflectionFallbackCacheIsolation.SetSwitch(PropertyReflectionSwitch, false);
        try
        {
            CollectionViewTypeRegistry.RegisterCollectionType(typeof(List<MetadataItem>));
            RuntimeTypeRegistration<MetadataItem>.RegisterConverter();
            var view = new ListCollectionView(new List<MetadataItem>());
            await Assert.That(view.ItemProperties).IsNotNull();
            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(MetadataItem.Name));
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(PropertyReflectionSwitch, previousPropertyReflection);
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A fixed-size source is rejected without requiring item-type registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedSizeSourceDoesNotRequireRegistrationForAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var view = new ListCollectionView(Array.Empty<FixedSizeItem>());
            await Assert.That(view.CanAddNew).IsFalse();
            var error = await Assert.That(() => view.AddNew()).Throws<InvalidOperationException>();
            await Assert.That(error!.Message).IsEqualTo("'AddNew' is not allowed for this view.");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An unknown custom item type is queried once per failed AddNew attempt.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownCustomItemTypeIsNotQueriedTwiceByAddNew()
    {
        var previous = CollectionViewTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var item = new UnknownCustomItem();
            var view = new ListCollectionView(new ArrayList { item });
            await Assert.That(() => view.AddNew()).Throws<InvalidOperationException>();
            await Assert.That(item.Calls).IsEqualTo(1);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Creates a source whose runtime type is not discovered at the view call site.</summary>
    /// <returns>An unregistered list.</returns>
    private static List<LateItem> CreateLateSource() => new();

    /// <summary>An item discovered through a stable local source.</summary>
    public sealed class GeneratedLocalItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item registered by the generated collection-view source.</summary>
    public sealed class GeneratedItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered through the default-view call.</summary>
    public sealed class GeneratedDefaultItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered through the view source property.</summary>
    public sealed class GeneratedSourceItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered through an items control.</summary>
    public sealed class GeneratedControlItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a binding source.</summary>
    public sealed class GeneratedBindingItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from an element data context.</summary>
    public sealed class GeneratedContextItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item discovered from a content-element data context.</summary>
    public sealed class GeneratedContentContextItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>Stores numeric initializer values after conversion to long.</summary>
    public sealed class GeneratedLongList : ArrayList
    {
        /// <summary>Adds a converted value.</summary>
        /// <param name="value">The stored value.</param>
        public void Add(long? value) => _ = base.Add(value);
    }

    /// <summary>A unique fixed-size collection item.</summary>
    public sealed class FixedSizeItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>A constructible item.</summary>
    public sealed class ConstructibleItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>A type used to verify late registration.</summary>
    public sealed class LateItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item with metadata used before any instance exists.</summary>
    public sealed class MetadataItem
    {
        /// <summary>Gets a marker property.</summary>
        public string Name => string.Empty;
    }

    /// <summary>An item without a public parameterless constructor.</summary>
    public sealed class NoDefaultConstructor
    {
        /// <summary>Initializes a new instance of the <see cref="NoDefaultConstructor"/> class.</summary>
        /// <param name="value">The required argument.</param>
        public NoDefaultConstructor(int value) => _ = value;
    }

    /// <summary>An item whose public constructor throws.</summary>
    public sealed class ThrowingItem
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingItem"/> class.</summary>
        public ThrowingItem() => throw new InvalidOperationException("constructor failure");
    }

    /// <summary>Redirects representative inference to a registered item type.</summary>
    private sealed class CustomItem : ICustomTypeProvider
    {
        /// <inheritdoc/>
        public Type GetCustomType() => typeof(ConstructibleItem);
    }

    /// <summary>A custom item that does not supply an item type.</summary>
    private sealed class UnknownCustomItem : ICustomTypeProvider
    {
        /// <summary>Gets the number of type queries.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        public Type GetCustomType()
        {
            Calls++;
            return null!;
        }
    }

    /// <summary>Returns the exact supplied custom type object.</summary>
    /// <param name="type">The custom type to expose.</param>
    private sealed class DelegatedItem(Type type) : ICustomTypeProvider
    {
        /// <inheritdoc/>
        public Type GetCustomType() => type;
    }

    /// <summary>A source with explicit descriptor metadata.</summary>
    private sealed class MetadataList : ArrayList, ITypedList
    {
        /// <inheritdoc/>
        public PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[]? listAccessors) => PropertyDescriptorCollection.Empty;

        /// <inheritdoc/>
        public string GetListName(PropertyDescriptor[]? listAccessors) => string.Empty;
    }
}
