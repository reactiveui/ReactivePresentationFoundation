// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises relative binding sources through actual property and tree producers.</summary>
[NotInParallel]
public sealed class RelativeSourceTests
{
    /// <summary>The second matching ancestor level.</summary>
    private const int SecondAncestorLevel = 2;

    /// <summary>The third source occurrence index.</summary>
    private const int ThirdIndex = 2;

    /// <summary>An enum value outside the canonical range.</summary>
    private const int InvalidModeValue = 4;

    /// <summary>The foreign-thread timeout in seconds.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>The bounded collection retry count.</summary>
    private const int CollectionAttempts = 3;

    /// <summary>The ordinary layout extent.</summary>
    private const double LayoutExtent = 200;

    /// <summary>The missing-source fallback width.</summary>
    private const double MissingWidth = 7;

    /// <summary>The detached-owner width.</summary>
    private const double OwnerWidth = 13;

    /// <summary>The first self-bound width.</summary>
    private const double InitialWidth = 17;

    /// <summary>The replacement self-bound width.</summary>
    private const double ChangedWidth = 23;

    /// <summary>The logical-only owner width.</summary>
    private const double LogicalWidth = 29;

    /// <summary>The outer ancestor width.</summary>
    private const double AncestorWidth = 41;

    /// <summary>The replacement logical owner width.</summary>
    private const double NewLogicalWidth = 43;

    /// <summary>The visual-only owner width.</summary>
    private const double VisualWidth = 47;

    /// <summary>The replacement ancestor width.</summary>
    private const double NewAncestorWidth = 53;

    /// <summary>The current ancestor width.</summary>
    private const double CurrentWidth = 67;

    /// <summary>The stale ancestor width.</summary>
    private const double StaleWidth = 79;

    /// <summary>An independent object-valued binding target.</summary>
    private static readonly DependencyProperty PreviousProperty = DependencyProperty.RegisterAttached("RelativePreviousItem", typeof(object), typeof(RelativeSourceTests));

    /// <summary>Checks public declaration values, initialization and shared markup identities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalInitializationAndMarkupIdentity()
    {
        var source = new RelativeSource();
        ((ISupportInitialize)source).BeginInit();
        source.AncestorType = typeof(Border);
        source.AncestorLevel = SecondAncestorLevel;
        ((ISupportInitialize)source).EndInit();
        MarkupExtension extension = source;
        await Assert.That(source.Mode).IsEqualTo(RelativeSourceMode.FindAncestor);
        await Assert.That(extension.ProvideValue(null)).IsSameReferenceAs(source);
        await Assert.That(source.ShouldSerializeAncestorType()).IsTrue();
        await Assert.That(source.ShouldSerializeAncestorLevel()).IsTrue();
        await Assert.That(new RelativeSource(RelativeSourceMode.Self).ProvideValue(null)).IsSameReferenceAs(RelativeSource.Self);
        await Assert.That(new RelativeSource(RelativeSourceMode.TemplatedParent).ProvideValue(null)).IsSameReferenceAs(RelativeSource.TemplatedParent);
        await Assert.That(new RelativeSource(RelativeSourceMode.PreviousData).ProvideValue(null)).IsSameReferenceAs(RelativeSource.PreviousData);
    }

    /// <summary>Checks invalid mode and initialization transitions fail before use.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsInvalidInitializationAndImmutableModeChanges()
    {
        await Assert.That(static () => new RelativeSource((RelativeSourceMode)InvalidModeValue)).Throws<ArgumentException>();
        await Assert.That(static () => ((ISupportInitialize)new RelativeSource()).EndInit()).Throws<InvalidOperationException>();
        var incomplete = new RelativeSource();
        await Assert.That(incomplete.ProvideValue(null)).IsSameReferenceAs(incomplete);
        await Assert.That(static () => new RelativeSource { AncestorLevel = 0 }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new RelativeSource(RelativeSourceMode.Self) { AncestorType = typeof(Border) }).Throws<InvalidOperationException>();
        await Assert.That(static () => RelativeSource.Self.Mode = RelativeSourceMode.FindAncestor).Throws<InvalidOperationException>();
        var source = new RelativeSource { Mode = RelativeSourceMode.Self };
        source.Mode = RelativeSourceMode.Self;
        await Assert.That(source.Mode).IsEqualTo(RelativeSourceMode.Self);
    }

    /// <summary>Checks Self selects the target and tracks real dependency-property changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelfTracksTargetAndReleasesPropertyObserver()
    {
        var target = new Border { Width = InitialWidth };
        _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = RelativeSource.Self });
        var initial = target.Height;
        target.Width = ChangedWidth;
        var changed = target.Height;
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        target.Width = AncestorWidth;
        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(changed).IsEqualTo(ChangedWidth);
        await Assert.That(target.GetBindingExpression(FrameworkElement.HeightProperty)).IsNull();
        await Assert.That(double.IsNaN(target.Height)).IsTrue();
    }

    /// <summary>Checks matching levels, subclasses, disappearance and reparenting above the direct parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorTracksReparentingOfAnIntermediateOwner()
    {
        var target = new Border();
        var inner = new Border { Child = target };
        var outer = new DerivedBorder { Width = AncestorWidth, Child = inner };
        var definition = new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), SecondAncestorLevel), FallbackValue = MissingWidth };
        var expression = target.SetBinding(FrameworkElement.HeightProperty, definition);
        var initial = target.Height;
        outer.Child = null;
        var missing = target.Height;
        var replacement = new Border { Width = NewAncestorWidth, Child = inner };
        var replaced = target.Height;
        replacement.Width = CurrentWidth;
        var changed = target.Height;
        outer.Width = StaleWidth;
        var unchanged = target.Height;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo(AncestorWidth);
        await Assert.That(missing).IsEqualTo(MissingWidth);
        await Assert.That(replaced).IsEqualTo(NewAncestorWidth);
        await Assert.That(changed).IsEqualTo(CurrentWidth);
        await Assert.That(unchanged).IsEqualTo(CurrentWidth);
        await Assert.That(((Binding)expression.ParentBindingBase).RelativeSource).IsSameReferenceAs(definition.RelativeSource);
    }

    /// <summary>Checks logical-only parents participate without requiring visual membership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorUsesLogicalParentWhenNoVisualParentExists()
    {
        var target = new Border();
        var first = new LogicalHost { Width = LogicalWidth };
        first.Attach(target);
        var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(LogicalHost), 1), FallbackValue = MissingWidth,
        });
        var initial = target.Height;
        first.Detach(target);
        var missing = target.Height;
        var second = new LogicalHost { Width = NewLogicalWidth };
        second.Attach(target);
        var changed = target.Height;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo(LogicalWidth);
        await Assert.That(missing).IsEqualTo(MissingWidth);
        await Assert.That(changed).IsEqualTo(NewLogicalWidth);
    }

    /// <summary>Checks visual ancestry takes precedence over an independent logical owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorPrefersVisualParentAndFallsBackAfterVisualRemoval()
    {
        var target = new Border();
        var logical = new LogicalHost { Width = LogicalWidth };
        logical.Attach(target);
        var visual = new VisualHost { Width = VisualWidth };
        visual.Attach(target);
        var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(FrameworkElement), 1),
        });
        var initial = target.Height;
        visual.Detach(target);
        var fallback = target.Height;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo(VisualWidth);
        await Assert.That(fallback).IsEqualTo(LogicalWidth);
    }

    /// <summary>Checks a converter's reparenting cannot publish its captured former ancestor value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorConverterReparentingKeepsTheLatestOwnerValue()
    {
        var target = new Border();
        var first = new Border { Width = InitialWidth, Child = target };
        var second = new Border { Width = AncestorWidth };
        var converter = new ReenteringConverter();
        var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), 1), Converter = converter,
        });
        converter.Callback = () =>
        {
            converter.Callback = null;
            first.Child = null;
            second.Child = target;
        };
        first.Width = ChangedWidth;
        var value = target.Height;
        var previousObservers = CountParentObservers(first);
        expression.Dispose();
        await Assert.That(value).IsEqualTo(AncestorWidth);
        await Assert.That(previousObservers).IsEqualTo(0);
        await Assert.That(CountParentObservers(second)).IsEqualTo(0);
    }

    /// <summary>Checks previous item lookup follows source occurrences, including duplicates and pending moves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousDataTracksDuplicateOccurrencesAndMovesBeforeLayout()
    {
        var repeated = new object();
        var other = new object();
        var source = new ObservableCollection<object?> { repeated, other, repeated };
        var targets = new List<Border>();
        var owner = CreateItems(source, targets);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var first = targets[0];
        var middle = targets[1];
        var last = targets[2];
        var initialFirst = first.GetValue(PreviousProperty);
        var initialMiddle = middle.GetValue(PreviousProperty);
        var initialLast = last.GetValue(PreviousProperty);
        source.Move(ThirdIndex, 0);
        var movedLast = last.GetValue(PreviousProperty);
        var movedFirst = first.GetValue(PreviousProperty);
        var movedMiddle = middle.GetValue(PreviousProperty);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var settledLast = last.GetValue(PreviousProperty);
        foreach (var target in targets)
        {
            BindingOperations.ClearBinding(target, PreviousProperty);
        }

        await Assert.That(initialFirst).IsNull();
        await Assert.That(initialMiddle).IsSameReferenceAs(repeated);
        await Assert.That(initialLast).IsSameReferenceAs(other);
        await Assert.That(movedLast).IsNull();
        await Assert.That(movedFirst).IsSameReferenceAs(repeated);
        await Assert.That(movedMiddle).IsSameReferenceAs(repeated);
        await Assert.That(settledLast).IsNull();
        await Assert.That(CountItemObservers(owner)).IsEqualTo(0);
    }

    /// <summary>Checks a genuine preceding null item transfers null instead of invoking fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousNullDataIsAResolvedValue()
    {
        var targets = new List<Border>();
        var owner = CreateItems(new ObservableCollection<object?> { null, new object() }, targets);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var missing = new object();
        foreach (var target in targets)
        {
            _ = target.SetBinding(PreviousProperty, new Binding { RelativeSource = RelativeSource.PreviousData, FallbackValue = missing });
        }

        var first = targets[0].GetValue(PreviousProperty);
        var second = targets[1].GetValue(PreviousProperty);
        foreach (var target in targets)
        {
            BindingOperations.ClearBinding(target, PreviousProperty);
        }

        await Assert.That(first).IsSameReferenceAs(missing);
        await Assert.That(second).IsNull();
    }

    /// <summary>Checks reset, replacement, and removal refresh the previous occurrence before another layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousDataTracksResetReplacementAndRemoval()
    {
        var firstItem = new object();
        var secondItem = new object();
        var thirdItem = new object();
        var source = new ResetSource { firstItem, secondItem, thirdItem };
        var targets = new List<Border>();
        var owner = CreateItems(source, targets);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var retained = targets[2];
        source.Reset([secondItem, firstItem, thirdItem]);
        var reset = retained.GetValue(PreviousProperty);
        var replacement = new object();
        source[1] = replacement;
        var replaced = retained.GetValue(PreviousProperty);
        source.RemoveAt(1);
        var removed = retained.GetValue(PreviousProperty);
        source.Clear();
        var cleared = retained.GetValue(PreviousProperty);
        foreach (var target in targets)
        {
            BindingOperations.ClearBinding(target, PreviousProperty);
        }

        await Assert.That(reset).IsSameReferenceAs(firstItem);
        await Assert.That(replaced).IsSameReferenceAs(replacement);
        await Assert.That(removed).IsSameReferenceAs(secondItem);
        await Assert.That(cleared).IsNull();
        await Assert.That(CountItemObservers(owner)).IsEqualTo(0);
    }

    /// <summary>Checks the tab control's independent header host resolves preceding source data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousDataUsesTabControlOccurrenceHost()
    {
        var saved = TextServices.Measurer;
        object? initial;
        object? changed;
        var first = new object();
        var second = new object();
        var source = new ObservableCollection<object> { first, second };
        var owner = new TabControl { ItemsSource = source };
        try
        {
            TextServices.Measurer = new RelativeTextMeasurer();
            owner.Measure(new(LayoutExtent, LayoutExtent));
            var tab = (TabItem)owner.VisualChildren[0].VisualChildren[1];
            _ = tab.SetBinding(PreviousProperty, new Binding { RelativeSource = RelativeSource.PreviousData });
            initial = tab.GetValue(PreviousProperty);
            source.Move(1, 0);
            changed = tab.GetValue(PreviousProperty);
            BindingOperations.ClearBinding(tab, PreviousProperty);
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(saved);
        }

        await Assert.That(initial).IsSameReferenceAs(first);
        await Assert.That(changed).IsNull();
        await Assert.That(CountItemObservers(owner)).IsEqualTo(0);
    }

    /// <summary>Checks source collection replacement during conversion retains the current preceding occurrence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousDataConverterCollectionReplacementKeepsLatestValue()
    {
        var first = new ObservableItem { Value = "initial" };
        var replacement = new ObservableItem { Value = "current" };
        var source = new ObservableCollection<object?> { first, new object() };
        var targets = new List<Border>();
        var owner = CreateItems(source, targets);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var converter = new ReenteringConverter();
        _ = targets[1].SetBinding(PreviousProperty, new Binding(nameof(ObservableItem.Value))
        {
            RelativeSource = RelativeSource.PreviousData, Converter = converter,
        });
        converter.Callback = () =>
        {
            converter.Callback = null;
            source[0] = replacement;
        };
        first.Value = "stale";
        var value = targets[1].GetValue(PreviousProperty);
        foreach (var target in targets)
        {
            BindingOperations.ClearBinding(target, PreviousProperty);
        }

        await Assert.That(value).IsEqualTo("current");
        await Assert.That(CountItemObservers(owner)).IsEqualTo(0);
    }

    /// <summary>Checks clearing a relative binding retires every real ancestor event subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingAncestorBindingDetachesAllParentObservers()
    {
        var target = new Border();
        var owner = new Border { Width = OwnerWidth, Child = target };
        var before = CountParentObservers(owner);
        _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), 1) });
        var attached = CountParentObservers(owner);
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        await Assert.That(attached).IsEqualTo(before + 1);
        await Assert.That(CountParentObservers(owner)).IsEqualTo(before);
    }

    /// <summary>Checks an observed owner cannot retain a removed relative-binding target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "Collection is required to verify that a surviving owner cannot retain the removed binding target.")]
    public async Task RemovedRelativeTargetCanBeCollectedWhileOwnerLives()
    {
        var owner = new Border { Width = OwnerWidth };
        var target = CreateRemovedTarget(owner);
        for (var attempt = 0; attempt < CollectionAttempts && target.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        GC.KeepAlive(owner);
        await Assert.That(target.IsAlive).IsFalse();
        await Assert.That(CountParentObservers(owner)).IsEqualTo(0);
    }

    /// <summary>Checks relative property transfer retains the target dispatcher ownership rule.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeBindingRejectsForeignThreadAttachment()
    {
        var target = new Border();
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = RelativeSource.Self });
            }
            catch (Exception caught)
            {
                error = caught;
            }
        });
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        await Assert.That(completed).IsTrue();
        await Assert.That(error is InvalidOperationException).IsTrue();
    }

    /// <summary>Creates actual generated item visuals with relative bindings installed before attachment.</summary>
    /// <param name="source">The observed source collection.</param>
    /// <param name="targets">The actual produced item visuals.</param>
    /// <returns>The item control using the template.</returns>
    private static ItemsControl CreateItems(ObservableCollection<object?> source, List<Border> targets) => new()
    {
        ItemsSource = source,
        ItemTemplate = new()
        {
            Factory = item =>
            {
                var target = new Border();
                _ = target.SetBinding(PreviousProperty, new Binding { RelativeSource = RelativeSource.PreviousData });
                targets.Add(target);
                return target;
            },
        },
    };

    /// <summary>Counts real parent-context event registrations.</summary>
    /// <param name="owner">The observed ancestor.</param>
    /// <returns>The retained event-handler count.</returns>
    private static int CountParentObservers(FrameworkElement owner) =>
        ((Delegate?)typeof(FrameworkElement).GetField("NameScopeParentChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(owner))?.GetInvocationList().Length ?? 0;

    /// <summary>Counts real occurrence registrations in the collection view's scheduling delegate.</summary>
    /// <param name="owner">The observed item owner.</param>
    /// <returns>The retained event-handler count.</returns>
    private static int CountItemObservers(ItemsControl owner)
    {
        var handlers = (Delegate?)typeof(CollectionView).GetField("CollectionChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(owner.Items);
        var registrationType = typeof(ItemsControl).GetNestedType("RelativeSourceRegistration", BindingFlags.NonPublic);
        var count = 0;
        foreach (var handler in handlers?.GetInvocationList() ?? [])
        {
            if (handler.Target?.GetType() == registrationType)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Creates and removes a genuinely bound visual without retaining it in the test frame.</summary>
    /// <param name="owner">The deliberately surviving former ancestor.</param>
    /// <returns>A weak reference to the removed target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateRemovedTarget(Border owner)
    {
        var target = new Border();
        owner.Child = target;
        _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), 1) });
        owner.Child = null;
        return new(target);
    }

    /// <summary>Verifies ancestor matching includes subclasses.</summary>
    private sealed class DerivedBorder : Border;

    /// <summary>Provides deterministic measurement for tab header layout.</summary>
    private sealed class RelativeTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Runs an application callback during a real binding transfer.</summary>
    private sealed class ReenteringConverter : IValueConverter
    {
        /// <summary>Gets or sets the application callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            Callback?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }

    /// <summary>Publishes ordinary item property changes through the binding's actual source subscription.</summary>
    private sealed class ObservableItem : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the observed item value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = string.Empty;
    }

    /// <summary>Exposes the protected logical-child producer without visual ownership.</summary>
    private sealed class LogicalHost : FrameworkElement
    {
        /// <summary>Adopts a real logical child.</summary>
        /// <param name="child">The adopted element.</param>
        internal void Attach(FrameworkElement child) => AddLogicalChild(child);

        /// <summary>Removes a real logical child.</summary>
        /// <param name="child">The removed element.</param>
        internal void Detach(FrameworkElement child) => RemoveLogicalChild(child);
    }

    /// <summary>Exposes the protected visual-child producer without logical ownership.</summary>
    private sealed class VisualHost : FrameworkElement
    {
        /// <summary>Adopts a real visual child.</summary>
        /// <param name="child">The adopted element.</param>
        internal void Attach(FrameworkElement child) => AddChildVisual(child);

        /// <summary>Removes a real visual child.</summary>
        /// <param name="child">The removed element.</param>
        internal void Detach(FrameworkElement child) => RemoveChildVisual(child);
    }

    /// <summary>Publishes a genuine reset after replacing source storage.</summary>
    private sealed class ResetSource : ObservableCollection<object?>
    {
        /// <summary>Replaces source contents and publishes the reset notification.</summary>
        /// <param name="values">The new source occurrences.</param>
        internal void Reset(object?[] values)
        {
            Items.Clear();
            foreach (var value in values)
            {
                Items.Add(value);
            }

            OnCollectionChanged(new(System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
        }
    }
}
