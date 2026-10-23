// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies collection-view source bindings use their resource definition's data context.</summary>
[NotInParallel]
public sealed class CollectionViewSourceResourceBindingTests
{
    /// <summary>Names a replacement source item used across lifecycle cases.</summary>
    private const string ReplacementText = "replacement";

    /// <summary>Names a detached-owner source item used across lifecycle cases.</summary>
    private const string DetachedText = "detached";

    /// <summary>Names the first resource alias used by shared-value ownership cases.</summary>
    private const string FirstResourceKey = "first";

    /// <summary>Names the second resource alias used by shared-value ownership cases.</summary>
    private const string SecondResourceKey = "second";

    /// <summary>Declarative sources resolve after their resource owner receives a data context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ParseResourceSourceBindingResolvesOwnerDataContext()
    {
        const string markup = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Border.Resources>
                <CollectionViewSource x:Key="view" Source="{Binding Items}" />
              </Border.Resources>
            </Border>
            """;
        var owner = (Border)XamlServices.Parse(markup);
        var context = new CollectionContext();
        owner.DataContext = context;
        var source = (CollectionViewSource)owner.Resources["view"];

        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        await Assert.That(source.View.SourceCollection).IsSameReferenceAs(context.Items);
        await Assert.That(BindingOperations.IsDataBound(source, CollectionViewSource.SourceProperty)).IsTrue();
        await Assert.That(typeof(CollectionViewSource).BaseType).IsEqualTo(typeof(DependencyObject));
    }

    /// <summary>A source bound before insertion starts observing the definition owner when inserted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddBoundSourceObservesOwnerAndSourceReplacements()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var source = CreateBoundSource();
        owner.Resources.Add("view", source);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);

        context.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        await Assert.That(source.View.SourceCollection).IsSameReferenceAs(context.Items);

        var replacementContext = new CollectionContext();
        owner.DataContext = replacementContext;
        await Assert.That(source.Source).IsSameReferenceAs(replacementContext.Items);
    }

    /// <summary>Using a resource under a different data context preserves its definition context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindResourceConsumerDataContextPreservesDefinitionContext()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var consumer = new Border { DataContext = new CollectionContext() };
        owner.Child = consumer;
        var source = CreateBoundSource();
        owner.Resources.Add("view", source);
        consumer.Resources.Add("shared", consumer.FindResource("view"));

        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        owner.DataContext = new CollectionContext();
        await Assert.That(source.Source).IsSameReferenceAs(((CollectionContext)owner.DataContext).Items);
    }

    /// <summary>A removed merged resource retains its last mentor until another owner supplies a context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MergedDictionariesRemovalRetainsMentorUntilReattachment()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var source = CreateBoundSource();
        var merged = new ResourceDictionary { { "view", source } };
        owner.Resources.MergedDictionaries.Add(merged);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);

        owner.Resources.MergedDictionaries.Clear();
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);

        var nextContext = new CollectionContext();
        var nextOwner = new Border { DataContext = nextContext };
        nextOwner.Resources.MergedDictionaries.Add(merged);
        await Assert.That(source.Source).IsSameReferenceAs(nextContext.Items);
        context.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(nextContext.Items);
        nextContext.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(nextContext.Items);
    }

    /// <summary>A shared merged dictionary promotes its next live owner when the first owner departs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedMergedDictionaryPromotesRemainingOwner()
    {
        var firstContext = new CollectionContext();
        var secondContext = new CollectionContext();
        var firstOwner = new Border { DataContext = firstContext };
        var secondOwner = new Border { DataContext = secondContext };
        var source = CreateBoundSource();
        var shared = new ResourceDictionary { { "view", source } };
        firstOwner.Resources.MergedDictionaries.Add(shared);
        secondOwner.Resources.MergedDictionaries.Add(shared);
        await Assert.That(source.Source).IsSameReferenceAs(firstContext.Items);

        firstOwner.Resources.MergedDictionaries.Clear();
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
        firstContext.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
        secondContext.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);

        secondOwner.Resources.MergedDictionaries.Clear();
        secondContext.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
    }

    /// <summary>A directly aliased value promotes the remaining definition owner and retains it after final removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DirectAliasPromotesRemainingOwnerAndRetainsFinalMentor()
    {
        var firstContext = new CollectionContext();
        var secondContext = new CollectionContext();
        var firstOwner = new Border { DataContext = firstContext };
        var secondOwner = new Border { DataContext = secondContext };
        var source = CreateBoundSource();
        firstOwner.Resources.Add(FirstResourceKey, source);
        secondOwner.Resources.Add(SecondResourceKey, source);
        await Assert.That(source.Source).IsSameReferenceAs(firstContext.Items);

        firstOwner.Resources.Remove(FirstResourceKey);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
        firstContext.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
        secondContext.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);

        secondOwner.Resources.Remove(SecondResourceKey);
        secondContext.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(source.Source).IsSameReferenceAs(secondContext.Items);
    }

    /// <summary>A content resource keeps observing its last owner while disconnected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResourcesContentOwnerReplacementRetainsDisconnectedMentor()
    {
        var context = new CollectionContext();
        var source = CreateBoundSource();
        var dictionary = new ResourceDictionary();
        dictionary.MergedDictionaries.Add(new ResourceDictionary { { "view", source } });
        var owner = new FrameworkContentElement { DataContext = context, Resources = dictionary };
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);

        owner.Resources = [];
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        var replacementContext = new CollectionContext();
        owner.DataContext = replacementContext;
        await Assert.That(source.Source).IsSameReferenceAs(replacementContext.Items);
    }

    /// <summary>Aliases preserve one mentor and final removal retains that disconnected mentor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemoveAliasedResourceRetainsMentorAfterFinalEntry()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var source = CreateBoundSource();
        owner.Resources.Add(FirstResourceKey, source);
        owner.Resources.Add(SecondResourceKey, source);
        owner.Resources.Remove(FirstResourceKey);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);

        context.Items = new ObservableCollection<string>(["remaining-alias"]);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        owner.Resources.Remove(SecondResourceKey);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(source.Source).IsSameReferenceAs(context.Items);
    }

    /// <summary>Replaced and cleared resources continue observing their last definition mentor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IndexerReplaceAndClearRetainDisconnectedMentors()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var first = CreateBoundSource();
        var second = CreateBoundSource();
        owner.Resources.Add("view", first);
        owner.Resources["view"] = second;
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);

        context.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
        owner.Resources.Clear();
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
    }

    /// <summary>Source reload retains old mentors while mentoring every replacement resource.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceReloadPreservesDisconnectedMentors()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var first = CreateBoundSource();
        var second = CreateBoundSource();
        owner.Resources.Add("view", first);
        var uri = new Uri("CollectionViewSourceResourceBindingTests.xaml", UriKind.Relative);
        ResourceDictionary.RegisterSource(uri, () => new ResourceDictionary { { "view", second } });
        owner.Resources.Source = uri;

        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([ReplacementText]);
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
        owner.Resources.Clear();
        owner.Resources.MergedDictionaries.Clear();
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
        context.Items = new ObservableCollection<string>([DetachedText]);
        await Assert.That(first.Source).IsSameReferenceAs(context.Items);
        await Assert.That(second.Source).IsSameReferenceAs(context.Items);
    }

    /// <summary>Clearing a binding releases observation while the resource remains in its owner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClearBindingResourceSourceStopsDataContextObservation()
    {
        var context = new CollectionContext();
        var owner = new Border { DataContext = context };
        var source = CreateBoundSource();
        owner.Resources.Add("view", source);
        BindingOperations.ClearBinding(source, CollectionViewSource.SourceProperty);
        owner.DataContext = new CollectionContext();

        await Assert.That(source.Source).IsNull();
        await Assert.That(BindingOperations.IsDataBound(source, CollectionViewSource.SourceProperty)).IsFalse();
    }

    /// <summary>Creates a source whose binding waits for a resource definition context.</summary>
    /// <returns>The bound source.</returns>
    private static CollectionViewSource CreateBoundSource()
    {
        var source = new CollectionViewSource();
        _ = BindingOperations.SetBinding(source, CollectionViewSource.SourceProperty, new Binding(nameof(CollectionContext.Items)));
        return source;
    }

    /// <summary>Provides a replaceable collection for observing source-property changes.</summary>
    public sealed class CollectionContext : INotifyPropertyChanged
    {
        /// <summary>Notifies bindings when the collection instance changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound collection.</summary>
        public IEnumerable Items
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Items)));
            }
        } = new ObservableCollection<string>(["initial"]);
    }
}
