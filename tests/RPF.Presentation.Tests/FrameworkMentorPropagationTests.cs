// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises inherited values, resources and lifetime on detached visual brush content.</summary>
public sealed class FrameworkMentorPropagationTests
{
    /// <summary>Identifies the InitialFontSize scenario value.</summary>
    private const double InitialFontSize = 19D;

    /// <summary>Identifies the UpdatedFontSize scenario value.</summary>
    private const double UpdatedFontSize = 27D;

    /// <summary>Identifies the InitialCustomValue scenario value.</summary>
    private const int InitialCustomValue = 17;

    /// <summary>Identifies the UpdatedCustomValue scenario value.</summary>
    private const int UpdatedCustomValue = 29;

    /// <summary>Identifies the InitialWidth scenario value.</summary>
    private const double InitialWidth = 13D;

    /// <summary>Identifies the UpdatedWidth scenario value.</summary>
    private const double UpdatedWidth = 23D;

    /// <summary>Identifies the ReplacementWidth scenario value.</summary>
    private const double ReplacementWidth = 31D;

    /// <summary>Identifies the ReparentedWidth scenario value.</summary>
    private const double ReparentedWidth = 29D;

    /// <summary>Both native visual context properties forward changes through the mentor without parenting the content.</summary>
    /// <param name="cache">Whether to use BitmapCacheBrush.Target.</param>
    /// <returns>The asynchronous inherited value assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MentorChangesReachActualMenteeDescendants(bool cache)
    {
        var leaf = new TextBlock();
        var visual = new Border { Child = leaf };
        object brush = cache
            ? new BitmapCacheBrush(visual) { AutoLayoutContent = false }
            : new VisualBrush(visual) { AutoLayoutContent = false };
        var initial = new object();
        var next = new object();
        var owner = new ContentControl { DataContext = initial, FontSize = InitialFontSize, Tag = brush };
        var changes = new List<object?>();
        visual.DataContextChanged += (_, args) => changes.Add(args.NewValue);
        owner.DataContext = next;
        owner.FontSize = UpdatedFontSize;

        await Assert.That(visual.DataContext).IsSameReferenceAs(next);
        await Assert.That(leaf.DataContext).IsSameReferenceAs(next);
        await Assert.That(leaf.FontSize).IsEqualTo(UpdatedFontSize);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsSameReferenceAs(next);
        await Assert.That(visual.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(visual)).IsNull();
    }

    /// <summary>An inherited custom attached property forwards changes and retires on detach.</summary>
    /// <returns>The asynchronous custom identity assertions.</returns>
    [Test]
    public async Task CustomInheritedPropertyTracksMentorAndDetach()
    {
        var property = DependencyProperty.RegisterAttached(
            "MentorValue",
            typeof(int),
            typeof(FrameworkMentorPropagationTests),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits));
        var visual = new FrameworkElement();
        var owner = new FrameworkElement();
        owner.SetValue(property, InitialCustomValue);
        owner.Tag = new VisualBrush(visual);
        var initial = visual.GetValue(property);
        owner.SetValue(property, UpdatedCustomValue);
        var updated = visual.GetValue(property);
        owner.Tag = null;

        await Assert.That(initial).IsEqualTo(InitialCustomValue);
        await Assert.That(updated).IsEqualTo(UpdatedCustomValue);
        await Assert.That(visual.GetValue(property)).IsEqualTo(0);
    }

    /// <summary>A resource expression follows live mentor scopes and replacement owners.</summary>
    /// <returns>The asynchronous resource assertions.</returns>
    [Test]
    public async Task DynamicResourceTracksMentorMutationAndReplacement()
    {
        const string resourceName = "mentor-width";
        var visual = new FrameworkElement();
        visual.SetResourceReference(FrameworkElement.WidthProperty, resourceName);
        var brush = new VisualBrush(visual);
        var first = new FrameworkElement();
        first.Resources[resourceName] = InitialWidth;
        first.Tag = brush;
        var initial = visual.Width;
        first.Resources[resourceName] = UpdatedWidth;
        var updated = visual.Width;
        first.Tag = null;
        var second = new FrameworkElement();
        second.Resources[resourceName] = ReplacementWidth;
        second.Tag = brush;

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(updated).IsEqualTo(UpdatedWidth);
        await Assert.That(visual.Width).IsEqualTo(ReplacementWidth);
        GC.KeepAlive(second);
    }

    /// <summary>A callback can retire the old mentor without a later old-source write restoring it.</summary>
    /// <returns>The asynchronous authority assertions.</returns>
    [Test]
    public async Task MentorCallbackReparentPreservesNewOwner()
    {
        var visual = new FrameworkElement();
        var brush = new VisualBrush(visual);
        var first = new FrameworkElement { DataContext = new(), Tag = brush };
        var winner = new object();
        var second = new FrameworkElement { DataContext = winner };
        visual.DataContextChanged += (_, _) =>
        {
            if (first.Tag is null)
            {
                return;
            }

            first.Tag = null;
            second.Tag = brush;
        };
        first.DataContext = new();
        first.DataContext = new();

        await Assert.That(visual.DataContext).IsSameReferenceAs(winner);
        await Assert.That(second.Tag).IsSameReferenceAs(brush);
    }

    /// <summary>A real logical owner permanently retires the brush mentor and its subscriptions.</summary>
    /// <returns>The asynchronous actual parent assertions.</returns>
    [Test]
    public async Task ActualParentRetiresMentorSubscription()
    {
        var visual = new FrameworkElement();
        var owner = new FrameworkElement { DataContext = new(), Tag = new VisualBrush(visual) };
        var winner = new object();
        var actual = new Border { DataContext = winner, Child = visual };
        owner.DataContext = new();

        await Assert.That(visual.DataContext).IsSameReferenceAs(winner);
        await Assert.That(visual.Parent).IsSameReferenceAs(actual);
    }

    /// <summary>Native WPF publishes the owner's data-context event before a throwing mentee event.</summary>
    /// <param name="cache">Whether to use BitmapCacheBrush.Target.</param>
    /// <param name="throws">Whether the mentee handler throws after recording its event.</param>
    /// <returns>The asynchronous native event order assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MenteePreservesOwnerDataContextEventOrder(bool cache, bool throws)
    {
        var visual = new FrameworkElement();
        object brush = cache ? new BitmapCacheBrush(visual) : new VisualBrush(visual);
        var owner = new FrameworkElement { DataContext = "old", Tag = brush };
        var events = new List<string>();
        var expected = new InvalidOperationException("mentee");
        Exception? failure = null;
        owner.DataContextChanged += (_, _) => events.Add("owner");
        visual.DataContextChanged += (_, _) =>
        {
            events.Add("visual");
            if (!throws)
            {
                return;
            }

            throw expected;
        };
        try
        {
            owner.DataContext = "new";
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        await Assert.That(string.Join(",", events)).IsEqualTo("owner,visual");
        await Assert.That(failure).IsSameReferenceAs(throws ? expected : null);
    }

    /// <summary>Moving the mentor eagerly refreshes resource expressions without requiring a consuming property read.</summary>
    /// <returns>The asynchronous ancestry resource assertions.</returns>
    [Test]
    public async Task MentorAncestryChangeRefreshesDynamicResource()
    {
        const int expectedTransitions = 2;
        const string resourceName = "ancestor-width";
        var visual = new ResourceElement();
        visual.SetResourceReference(FrameworkElement.WidthProperty, resourceName);
        var owner = new FrameworkElement { Tag = new VisualBrush(visual) };
        var first = new Border();
        first.Resources[resourceName] = InitialWidth;
        var second = new Border();
        second.Resources[resourceName] = ReparentedWidth;
        first.Child = owner;
        var initial = visual.Width;
        visual.WidthChanges.Clear();
        first.Child = null;
        second.Child = owner;
        var changesBeforeRead = visual.WidthChanges.ToArray();

        await Assert.That(initial).IsEqualTo(InitialWidth);
        await Assert.That(changesBeforeRead.Length).IsEqualTo(expectedTransitions);
        await Assert.That(double.IsNaN(changesBeforeRead[0])).IsTrue();
        await Assert.That(changesBeforeRead[1]).IsEqualTo(ReparentedWidth);
    }

    /// <summary>Mentor lifetime changes load and unload detached content and its actual descendants.</summary>
    /// <returns>The asynchronous lifetime assertions.</returns>
    [Test]
    public async Task MentorLifetimeLoadsAndUnloadsDetachedSubtree()
    {
        var completion = new TaskCompletionSource<(bool Loaded, bool Unloaded, int Loads, int Unloads)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var leaf = new FrameworkElement();
                var visual = new Border { Child = leaf };
                var owner = new FrameworkElement { Tag = new VisualBrush(visual) };
                var loads = 0;
                var unloads = 0;
                visual.Loaded += (_, _) => loads++;
                visual.Unloaded += (_, _) => unloads++;
                var connection = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("The presentation connection seam is missing.");
                _ = connection.Invoke(owner, [true]);
                var loaded = visual.IsLoaded && leaf.IsLoaded;
                _ = connection.Invoke(owner, [false]);
                owner.Dispatcher.Pump();
                completion.SetResult((loaded, !visual.IsLoaded && !leaf.IsLoaded, loads, unloads));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.Start();
        var result = await completion.Task;

        await Assert.That(result.Loaded).IsTrue();
        await Assert.That(result.Unloaded).IsTrue();
        await Assert.That(result.Loads).IsEqualTo(1);
        await Assert.That(result.Unloads).IsEqualTo(1);
    }

    /// <summary>Records real resource publications independently of property reads.</summary>
    private sealed class ResourceElement : FrameworkElement
    {
        /// <summary>Gets actual width changes delivered by the property engine.</summary>
        internal List<double> WidthChanges { get; } = [];

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (!ReferenceEquals(e.Property, WidthProperty))
            {
                return;
            }

            WidthChanges.Add((double)e.NewValue);
        }
    }
}
