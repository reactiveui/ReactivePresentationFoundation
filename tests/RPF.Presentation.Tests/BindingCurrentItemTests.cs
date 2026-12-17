// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies property-path separators and collection-view currency ownership.</summary>
public sealed class BindingCurrentItemTests
{
    /// <summary>The first observed text.</summary>
    private const string FirstText = "first";

    /// <summary>The second observed text.</summary>
    private const string SecondText = "second";

    /// <summary>The edited observed text.</summary>
    private const string EditedText = "edited";

    /// <summary>The unavailable-value fallback.</summary>
    private const string MissingText = "missing";

    /// <summary>The startup configuration required by generated registration tests.</summary>
    private const string RegisteredOnlyRequired = "Run with RPF.ReflectionFallbackEnabled disabled at process startup.";

    /// <summary>The initial collection size.</summary>
    private const int InitialCount = 2;

    /// <summary>The collection size after insertion.</summary>
    private const int AddedCount = 3;

    /// <summary>Dynamic collection arguments use the registered runtime type during binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedDynamicCollectionResolvesBinding()
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test(RegisteredOnlyRequired);
            return;
        }

        var target = new ContentControl { DataContext = new DynamicContextItems<dynamic> { FirstText, SecondText } };
        using var binding = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ObservableCollection<>.Count)));
        await Assert.That(target.Content).IsEqualTo(InitialCount);
    }

    /// <summary>Direct element and content-element data contexts receive generated currency metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedDataContextCollectionsResolveBindings()
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test(RegisteredOnlyRequired);
            return;
        }

        var element = new ContentControl { DataContext = new ElementContextItems { FirstText, SecondText } };
        var content = new FrameworkContentElement { DataContext = new ContentContextItems { FirstText, SecondText } };
        var detail = new ContentControl { DataContext = new ElementTextContext { new() { Text = FirstText } } };
        using var elementBinding = element.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ObservableCollection<>.Count)));
        using var contentBinding = content.SetBinding(FrameworkContentElement.TagProperty, new Binding(nameof(ObservableCollection<>.Count)));
        using var detailBinding = detail.SetBinding(ContentControl.ContentProperty, new Binding(nameof(TextBlock.Text)));
        await Assert.That(element.Content).IsEqualTo(InitialCount);
        await Assert.That(content.Tag).IsEqualTo(InitialCount);
        await Assert.That(detail.Content).IsEqualTo(FirstText);
    }

    /// <summary>A directly constructed collection source receives generated currency metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedCollectionSourceResolvesBinding()
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test(RegisteredOnlyRequired);
            return;
        }

        var target = new ContentControl();
        using var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(nameof(ObservableCollection<>.Count))
        {
            Source = new ObservableCollection<string> { FirstText, SecondText },
        });
        await Assert.That(target.Content).IsEqualTo(InitialCount);

        var textTarget = new TextBlock();
        using var current = textTarget.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text))
        {
            Source = new ObservableCollection<TextBlock> { new() { Text = FirstText } },
        });
        await Assert.That(textTarget.Text).IsEqualTo(FirstText);
    }

    /// <summary>Ordinary non-collection binding does not need currency lookup metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task RegisteredOnlyNonCollectionDoesNotRequireCurrencyMetadata()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var source = new PlainSource { Text = FirstText };
        var target = new TextBlock();
        var missingTarget = new TextBlock();
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(PlainSource));
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
        try
        {
            using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(PlainSource.Text)) { Source = source });
            await Assert.That(target.Text).IsEqualTo(FirstText);
            using var missing = missingTarget.SetBinding(TextBlock.TextProperty, new Binding("UnknownMember") { Source = source, FallbackValue = MissingText });
            await Assert.That(missingTarget.Text).IsEqualTo(MissingText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Registered collection CLR properties retain precedence over currency.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task RegisteredCollectionPropertyPrecedesCurrentItem()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var source = new ObservableCollection<TextBlock> { new() { Text = FirstText }, new() { Text = SecondText } };
        var target = new ContentControl();
        var view = new CurrencyView([new TextBlock { Text = FirstText }, new TextBlock { Text = SecondText }]);
        var textTarget = new TextBlock();
        var slashTarget = new TextBlock();
        var previous = AppContext.TryGetSwitch(SwitchName, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ObservableCollection<TextBlock>));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(TextBlock));
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, false);
        try
        {
            using var expression = target.SetBinding(ContentControl.ContentProperty, new Binding("Count") { Source = source });
            await Assert.That(target.Content).IsEqualTo(InitialCount);
            source.Add(new());
            await Assert.That(target.Content).IsEqualTo(AddedCount);
            using var explicitCurrent = slashTarget.SetBinding(TextBlock.TextProperty, new Binding($"/{nameof(TextBlock.Text)}") { Source = view });
            await Assert.That(slashTarget.Text).IsEqualTo(FirstText);
            RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(CurrencyView));
            using var current = textTarget.SetBinding(TextBlock.TextProperty, new Binding("Text") { Source = view });
            await Assert.That(textTarget.Text).IsEqualTo(FirstText);
            _ = view.MoveCurrentToNext();
            await Assert.That(textTarget.Text).IsEqualTo(SecondText);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>An unprefixed first member resolves against the current item when the source lacks that member.</summary>
    /// <param name="path">The implicit or explicit current-item path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Text")]
    [Arguments("/Text")]
    public async Task CurrentItemMemberTracksCurrencyAndPropertyChanges(string path)
    {
        var first = new TextBlock { Text = FirstText };
        var second = new TextBlock { Text = SecondText };
        var view = new CurrencyView([first, second]);
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(path) { Source = view });
        var initial = target.Text;
        _ = view.MoveCurrentToNext();
        first.Text = "stale";
        var moved = target.Text;
        second.Text = EditedText;
        var edited = target.Text;
        var subscriptions = view.CurrencySubscribers;
        expression.Dispose();
        var detachedSubscriptions = view.CurrencySubscribers;
        second.Text = "detached";
        _ = view.MoveCurrentToFirst();
        var detached = target.Text;
        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
        await Assert.That(edited).IsEqualTo(EditedText);
        await Assert.That(subscriptions).IsEqualTo(1);
        await Assert.That(detachedSubscriptions).IsEqualTo(0);
        await Assert.That(detached).IsEqualTo(EditedText);
    }

    /// <summary>Empty and dot paths select the complete source, while slash selects its current item.</summary>
    /// <param name="path">The direct path.</param>
    /// <param name="drillsIn">Whether the path selects currency.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("", false)]
    [Arguments(".", false)]
    [Arguments("/", true)]
    public async Task DirectPathsPreserveSeparatorPolicy(string path, bool drillsIn)
    {
        var first = new object();
        var second = new object();
        var view = new CurrencyView([first, second]);
        var target = new ContentControl();
        using var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(path) { Source = view });
        var initial = target.Content;
        _ = view.MoveCurrentToNext();
        var moved = target.Content;
        await Assert.That(initial).IsSameReferenceAs(drillsIn ? first : view);
        await Assert.That(moved).IsSameReferenceAs(drillsIn ? second : view);
        await Assert.That(view.CurrencySubscribers).IsEqualTo(drillsIn ? 1 : 0);
    }

    /// <summary>An explicit dot prevents implicit current-item fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDotDoesNotDrillIntoCurrentItem()
    {
        var view = new CurrencyView([new TextBlock { Text = "item" }]);
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(".Text") { Source = view, FallbackValue = MissingText });
        var value = target.Text;
        await Assert.That(value).IsEqualTo(MissingText);
        await Assert.That(view.CurrencySubscribers).IsEqualTo(0);
    }

    /// <summary>An existing collection member takes precedence over current-item fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnprefixedMemberPrefersCollectionProperty()
    {
        var source = new ObservableCollection<TextBlock> { new(), new() };
        var target = new ContentControl();
        using var expression = target.SetBinding(ContentControl.ContentProperty, new Binding("Count") { Source = source });
        var initial = target.Content;
        source.Add(new());
        var added = target.Content;
        await Assert.That(initial).IsEqualTo(InitialCount);
        await Assert.That(added).IsEqualTo(AddedCount);
    }

    /// <summary>A slash after a property selects the resulting collection's current item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedSlashUsesDefaultViewAndPreservesTwoWayLeaf()
    {
        var first = new TextBlock { Text = FirstText };
        var second = new TextBlock { Text = SecondText };
        var rows = new ObservableCollection<TextBlock> { first, second };
        var model = new ProjectsModel { Projects = rows };
        var target = new TextBox();
        using var expression = (BindingExpression)target.SetBinding(TextBox.TextProperty, new Binding("Projects/Text")
        {
            Source = model,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        var initial = target.Text;
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToNext();
        var moved = target.Text;
        var resolved = expression.ResolvedSource;
        var name = expression.ResolvedSourcePropertyName;
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        var firstText = first.Text;
        var secondText = second.Text;
        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
        await Assert.That(resolved).IsSameReferenceAs(second);
        await Assert.That(name).IsEqualTo("Text");
        await Assert.That(firstText).IsEqualTo(FirstText);
        await Assert.That(secondText).IsEqualTo(EditedText);
    }

    /// <summary>A dot after a collection property prevents implicit current-item fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDotDoesNotDrillIntoCollection()
    {
        var rows = new ObservableCollection<TextBlock> { new() { Text = "item" } };
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Projects.Text")
        {
            Source = new ProjectsModel { Projects = rows },
            FallbackValue = MissingText,
        });
        var value = target.Text;
        await Assert.That(value).IsEqualTo(MissingText);
    }

    /// <summary>Whitespace around dot and slash separators follows WPF property-path grammar without becoming part of member names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SeparatorWhitespaceIsTrimmedFromMemberNames()
    {
        var rows = new ObservableCollection<TextBlock>
        {
            new() { Text = FirstText },
            new() { Text = SecondText },
        };
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("  Projects  /  Text  ")
        {
            Source = new ProjectsModel { Projects = rows },
        });
        var initial = target.Text;
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToNext();
        var moved = target.Text;

        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
    }

    /// <summary>Consecutive separators attach and report missing paths as observed in WPF.</summary>
    /// <param name="path">The path with consecutive separators.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Projects..Text")]
    [Arguments("Projects//Text")]
    [Arguments("Projects. /Text")]
    [Arguments("/ /Text")]
    public async Task ConsecutiveSeparatorsReportMissingPath(string path)
    {
        var target = new TextBlock();
        var binding = new Binding(path) { Source = new ProjectsModel(), FallbackValue = MissingText };
        using var expression = target.SetBinding(TextBlock.TextProperty, binding);
        await Assert.That(target.Text).IsEqualTo(MissingText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.PathError);
    }

    /// <summary>A direct step followed by a slash selects collection currency, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConsecutiveDotAndSlashSelectCurrentItem()
    {
        var source = new ProjectsModel { Projects = new List<TextBlock> { new() { Text = FirstText } } };
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Projects. /Text") { Source = source });
        await Assert.That(target.Text).IsEqualTo(FirstText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A missing current item retains the view listener and resolves when currency returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingCurrentItemResumesWithoutLosingCurrencySubscription()
    {
        var view = new CurrencyView([new TextBlock { Text = "item" }]);
        _ = view.MoveCurrentToPosition(-1);
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("/Text") { Source = view, FallbackValue = MissingText });
        var missing = target.Text;
        var initialStatus = expression.Status;
        var subscriptions = view.CurrencySubscribers;
        _ = view.MoveCurrentToFirst();
        var resolved = target.Text;
        _ = view.MoveCurrentToPosition(-1);
        var missingAgain = target.Text;
        _ = view.MoveCurrentToFirst();
        var resolvedAgain = target.Text;
        await Assert.That(missing).IsEqualTo(MissingText);
        await Assert.That(initialStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(subscriptions).IsEqualTo(1);
        await Assert.That(resolved).IsEqualTo("item");
        await Assert.That(missingAgain).IsEqualTo(MissingText);
        await Assert.That(resolvedAgain).IsEqualTo("item");
        await Assert.That(view.CurrencySubscribers).IsEqualTo(1);
    }

    /// <summary>Replacing an intermediate view releases its old currency listener and leaf owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingCollectionDetachesOldCurrency()
    {
        var first = new CurrencyView([new TextBlock { Text = FirstText }, new TextBlock { Text = "stale" }]);
        var second = new CurrencyView([new TextBlock { Text = SecondText }]);
        var model = new ProjectsModel { Projects = first };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Projects/Text") { Source = model });
        model.Projects = second;
        _ = first.MoveCurrentToNext();
        var replaced = target.Text;
        var oldSubscriptions = first.CurrencySubscribers;
        var newSubscriptions = second.CurrencySubscribers;
        expression.Dispose();
        await Assert.That(replaced).IsEqualTo(SecondText);
        await Assert.That(oldSubscriptions).IsEqualTo(0);
        await Assert.That(newSubscriptions).IsEqualTo(1);
        await Assert.That(second.CurrencySubscribers).IsEqualTo(0);
    }

    /// <summary>Each slash independently observes currency and releases descendant views when a parent item changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedCurrencyReplacesDescendantViewSubscriptions()
    {
        var firstChildren = new CurrencyView([new TextBlock { Text = "first child" }]);
        var secondChildren = new CurrencyView([new TextBlock { Text = "second child" }]);
        var parents = new CurrencyView([new ProjectsModel { Projects = firstChildren }, new ProjectsModel { Projects = secondChildren }]);
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding("/Projects/Text") { Source = parents });
        var initial = target.Text;
        _ = parents.MoveCurrentToNext();
        var moved = target.Text;
        var oldChildrenSubscriptions = firstChildren.CurrencySubscribers;
        var currentChildrenSubscriptions = secondChildren.CurrencySubscribers;
        var parentSubscriptions = parents.CurrencySubscribers;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo("first child");
        await Assert.That(moved).IsEqualTo("second child");
        await Assert.That(oldChildrenSubscriptions).IsEqualTo(0);
        await Assert.That(currentChildrenSubscriptions).IsEqualTo(1);
        await Assert.That(parentSubscriptions).IsEqualTo(1);
        await Assert.That(secondChildren.CurrencySubscribers).IsEqualTo(0);
        await Assert.That(parents.CurrencySubscribers).IsEqualTo(0);
    }

    /// <summary>Direct slash transfers a missing current item as null and resumes when an added item becomes current.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectSlashPreservesNullCurrencyAndResumesAfterAddition()
    {
        var rows = new ObservableCollection<object>();
        var target = new ContentControl();
        using var expression = target.SetBinding(ContentControl.ContentProperty, new Binding("/") { Source = rows, FallbackValue = MissingText });
        var missing = target.Content;
        var item = new object();
        rows.Add(item);
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToFirst();
        var resolved = target.Content;
        await Assert.That(missing).IsNull();
        await Assert.That(resolved).IsSameReferenceAs(item);
    }

    /// <summary>A normalized CollectionViewSource follows its configured view and source replacements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewSourceNormalizationTracksViewReplacement()
    {
        var first = new CurrencyView([new TextBlock { Text = FirstText }]);
        var second = new CurrencyView([new TextBlock { Text = SecondText }]);
        var source = new CollectionViewSource { Source = new CurrencyViewFactory(first) };
        var proxySubscribers = first.CurrencySubscribers;
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding("/Text") { Source = source });
        var initial = target.Text;
        source.Source = new CurrencyViewFactory(second);
        var replacement = target.Text;
        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(replacement).IsEqualTo(SecondText);
        await Assert.That(first.CurrencySubscribers).IsEqualTo(proxySubscribers);
        await Assert.That(second.CurrencySubscribers).IsEqualTo(proxySubscribers + 1);
    }

    /// <summary>A retained collection-view source removes its inert view observer after the abandoned binding graph is collected and the view next changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task CollectedTargetSelfDetachesCollectionViewSourceObserver()
    {
        var source = new CollectionViewSource { Source = new object[] { FirstText } };
        var references = CreateAbandonedViewSourceBinding(source);
        Collect();

        await Assert.That(references.Target.IsAlive).IsFalse();
        await Assert.That(references.Observer.IsAlive).IsFalse();
        await Assert.That(references.Subscription.IsAlive).IsTrue();

        source.Source = new object[] { SecondText };
        Collect();

        await Assert.That(references.Subscription.IsAlive).IsFalse();
    }

    /// <summary>BindsDirectlyToSource permits explicitly reading the CollectionViewSource itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindsDirectlyToSourceBypassesCollectionViewSourceNormalization()
    {
        var source = new CollectionViewSource { Source = new object[] { "item" } };
        var direct = new ContentControl();
        var normalized = new ContentControl();
        var explicitView = new ContentControl();
        using var directExpression = direct.SetBinding(ContentControl.ContentProperty, new Binding { Source = source, BindsDirectlyToSource = true });
        using var normalizedExpression = normalized.SetBinding(ContentControl.ContentProperty, new Binding { Source = source });
        using var explicitExpression = explicitView.SetBinding(ContentControl.ContentProperty, new Binding("View") { Source = source, BindsDirectlyToSource = true });
        var directValue = direct.Content;
        var normalizedValue = normalized.Content;
        var explicitValue = explicitView.Content;
        await Assert.That(directValue).IsSameReferenceAs(source);
        await Assert.That(normalizedValue).IsSameReferenceAs(source.View);
        await Assert.That(explicitValue).IsSameReferenceAs(source.View);
    }

    /// <summary>Creates a binding graph whose only producer edge is the weak view-source registration.</summary>
    /// <param name="source">The retained collection-view source.</param>
    /// <returns>Weak observations of the target, source observer, and producer subscriber.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Target, WeakReference Observer, WeakReference Subscription) CreateAbandonedViewSourceBinding(CollectionViewSource source)
    {
        var target = new ContentControl();
        var expression = (BindingExpression)target.SetBinding(ContentControl.ContentProperty, new Binding { Source = source });
        var observer = typeof(BindingExpression).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(expression)!;
        var store = typeof(DependencyObject).GetField("_properties", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(source)!;
        var subscribers = (Array)store.GetType().GetField("_subscribers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!;
        var subscriber = subscribers.GetValue(0)!;
        var producerObserver = subscriber.GetType().GetField("_observer", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(subscriber)!;
        return (new(target), new(observer), new(producerObserver));
    }

    /// <summary>Forces completion of weak lifetime observations.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Canonical WPF contract: bounded forced collection proves an abandoned binding cannot remain rooted by its CollectionViewSource subscription.")]
    private static void Collect()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>A collection assigned directly to an element data context.</summary>
    public sealed class ElementContextItems : ObservableCollection<string>;

    /// <summary>A unique generic context type used to verify generated dynamic registrations.</summary>
    /// <typeparam name="T">The collection item type.</typeparam>
    public sealed class DynamicContextItems<T> : ObservableCollection<T>;

    /// <summary>A collection assigned directly to a content-element data context.</summary>
    public sealed class ContentContextItems : ObservableCollection<string>;

    /// <summary>A collection used to resolve a data-context current item.</summary>
    public sealed class ElementTextContext : ObservableCollection<TextBlock>;

    /// <summary>A non-collection binding source without CLR property registration.</summary>
    private sealed class PlainSource
    {
        /// <summary>Gets or sets its text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Provides an observable collection-valued intermediate property.</summary>
    private sealed class ProjectsModel : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the collection or explicit view.</summary>
        public IEnumerable? Projects
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Projects)));
            }
        }
    }

    /// <summary>Supplies a foreign view through a canonically accepted enumerable factory source.</summary>
    /// <param name="view">The factory's view.</param>
    private sealed class CurrencyViewFactory(CurrencyView view) : IEnumerable, ICollectionViewFactory
    {
        /// <inheritdoc/>
        public ICollectionView CreateView() => view;

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => view.GetEnumerator();
    }

    /// <summary>Composes a real view with observable currency event ownership.</summary>
    /// <param name="items">The projected source items.</param>
    private sealed class CurrencyView(object[] items) : ICollectionView
    {
        /// <summary>Stores the real view that implements currency.</summary>
        private readonly CollectionView _view = new(items);

        /// <inheritdoc/>
        event EventHandler ICollectionView.CurrentChanged
        {
            add
            {
                CurrencySubscribers++;
                _view.CurrentChanged += value;
            }

            remove
            {
                CurrencySubscribers--;
                _view.CurrentChanged -= value;
            }
        }

        /// <inheritdoc/>
        event CurrentChangingEventHandler ICollectionView.CurrentChanging
        {
            add => _view.CurrentChanging += value;
            remove => _view.CurrentChanging -= value;
        }

        /// <inheritdoc/>
        event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
        {
            add => ((INotifyCollectionChanged)_view).CollectionChanged += value;
            remove => ((INotifyCollectionChanged)_view).CollectionChanged -= value;
        }

        /// <inheritdoc/>
        public CultureInfo Culture { get => _view.Culture; set => _view.Culture = value; }

        /// <inheritdoc/>
        public IEnumerable SourceCollection => _view.SourceCollection;

        /// <inheritdoc/>
        public Predicate<object>? Filter { get => _view.Filter; set => _view.Filter = value; }

        /// <inheritdoc/>
        public bool CanFilter => _view.CanFilter;

        /// <inheritdoc/>
        public SortDescriptionCollection SortDescriptions => _view.SortDescriptions;

        /// <inheritdoc/>
        public bool CanSort => _view.CanSort;

        /// <inheritdoc/>
        public bool CanGroup => _view.CanGroup;

        /// <inheritdoc/>
        public ObservableCollection<GroupDescription> GroupDescriptions => _view.GroupDescriptions;

        /// <inheritdoc/>
        public ReadOnlyObservableCollection<object>? Groups => _view.Groups;

        /// <inheritdoc/>
        public bool IsEmpty => _view.IsEmpty;

        /// <inheritdoc/>
        public object? CurrentItem => _view.CurrentItem;

        /// <inheritdoc/>
        public int CurrentPosition => _view.CurrentPosition;

        /// <inheritdoc/>
        public bool IsCurrentAfterLast => _view.IsCurrentAfterLast;

        /// <inheritdoc/>
        public bool IsCurrentBeforeFirst => _view.IsCurrentBeforeFirst;

        /// <summary>Gets the number of owned currency listeners.</summary>
        internal int CurrencySubscribers { get; private set; }

        /// <inheritdoc/>
        public bool Contains(object item) => _view.Contains(item);

        /// <inheritdoc/>
        public IDisposable DeferRefresh() => _view.DeferRefresh();

        /// <inheritdoc/>
        public bool MoveCurrentTo(object item) => _view.MoveCurrentTo(item);

        /// <inheritdoc/>
        public bool MoveCurrentToFirst() => _view.MoveCurrentToFirst();

        /// <inheritdoc/>
        public bool MoveCurrentToLast() => _view.MoveCurrentToLast();

        /// <inheritdoc/>
        public bool MoveCurrentToNext() => _view.MoveCurrentToNext();

        /// <inheritdoc/>
        public bool MoveCurrentToPosition(int position) => _view.MoveCurrentToPosition(position);

        /// <inheritdoc/>
        public bool MoveCurrentToPrevious() => _view.MoveCurrentToPrevious();

        /// <inheritdoc/>
        public void Refresh() => _view.Refresh();

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => ((IEnumerable)_view).GetEnumerator();
    }
}
