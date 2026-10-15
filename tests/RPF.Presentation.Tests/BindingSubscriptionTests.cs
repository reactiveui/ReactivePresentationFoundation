// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies binding notification lifetimes.</summary>
public sealed class BindingSubscriptionTests
{
    /// <summary>The replacement text.</summary>
    private const string SecondText = "second";

    /// <summary>The initial text.</summary>
    private const string InitialText = "initial";

    /// <summary>The notification text.</summary>
    private const string ChangedText = "changed";

    /// <summary>The detached source text.</summary>
    private const string DetachedText = "detached";

    /// <summary>Verifies unchanged dependency values do not request another frame.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnchangedNotificationKeepsVisualValid()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock();
        using var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Model.Text)) { Source = source });
        var invalidations = 0;
        target.Invalidated += (_, _) => invalidations++;
        source.SetTextAndNotify(InitialText, nameof(Model.Text));
        var unchanged = invalidations;
        source.Text = ChangedText;
        var changed = invalidations;
        var value = target.Text;
        await Assert.That(unchanged).IsEqualTo(0);
        await Assert.That(changed).IsGreaterThan(0);
        await Assert.That(value).IsEqualTo(ChangedText);
    }

    /// <summary>Verifies the retained source transfers to a plain CLR target property.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task PlainTargetPropertyReceivesNotifications()
    {
        var source = new Model { Text = InitialText };
        var target = new ClrTarget();
        var expression = target.SetBinding(nameof(ClrTarget.Text), new(nameof(Model.Text)) { Source = source });
        source.Text = ChangedText;
        var value = target.Text;
        expression.Dispose();
        await Assert.That(value).IsEqualTo(ChangedText);
        await Assert.That(source.Additions).IsEqualTo(1);
    }

    /// <summary>Verifies a notification resolves the leaf once before transfer.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LeafNotificationReadsSourceOnce()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Model.Text)) { Source = source });
        var before = source.Reads;
        source.Text = ChangedText;
        var reads = source.Reads - before;
        var value = target.Text;
        expression.Dispose();
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(value).IsEqualTo(ChangedText);
    }

    /// <summary>Verifies missing contexts detach listeners and later contexts restore them.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NullContextDetachesAndRestoresSubscription()
    {
        const int attachmentCount = 2;
        var source = new Model { Text = InitialText };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Model.Text)));
        target.DataContext = source;
        target.DataContext = null;
        source.Text = DetachedText;
        var detached = target.Text;
        target.DataContext = source;
        var restored = target.Text;
        var additions = source.Additions;
        var removals = source.Removals;
        expression.Dispose();
        expression.Dispose();
        await Assert.That(detached).IsEqualTo(string.Empty);
        await Assert.That(restored).IsEqualTo(DetachedText);
        await Assert.That(additions).IsEqualTo(attachmentCount);
        await Assert.That(removals).IsEqualTo(1);
        await Assert.That(source.Removals).IsEqualTo(attachmentCount);
    }

    /// <summary>Verifies dependency property intermediate replacements observe the current leaf.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task DependencyPropertyIntermediateTracksReplacement()
    {
        var first = new Model { Text = "first" };
        var second = new Model { Text = SecondText };
        var root = new ContentControl { Content = first };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Content.Text") { Source = root });
        first.Text = "updated";
        root.Content = second;
        first.Text = "stale";
        second.Text = "current";
        var value = target.Text;
        expression.Dispose();
        await Assert.That(value).IsEqualTo("current");
        await Assert.That(first.Removals).IsEqualTo(1);
        await Assert.That(second.Additions).IsEqualTo(1);
        await Assert.That(second.Removals).IsEqualTo(1);
    }

    /// <summary>Verifies replacements detach only the replaced path owners.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NestedReplacementKeepsRootSubscription()
    {
        var first = new Model { Text = "first" };
        var second = new Model { Text = SecondText };
        var root = new Model { Child = first };
        var target = new TextBlock { DataContext = root };
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Child.Text"));
        first.Text = "updated";
        root.Child = second;
        first.Text = "stale";
        var replaced = target.Text;
        root.Child = null;
        second.Text = DetachedText;
        var unavailable = target.Text;
        root.Child = first;
        first.Text = "restored";
        var restored = target.Text;
        var rootAdditions = root.Additions;
        var rootRemovals = root.Removals;
        expression.Dispose();
        await Assert.That(replaced).IsEqualTo(SecondText);
        await Assert.That(unavailable).IsEqualTo(string.Empty);
        await Assert.That(restored).IsEqualTo("restored");
        await Assert.That(rootAdditions).IsEqualTo(1);
        await Assert.That(rootRemovals).IsEqualTo(0);
        await Assert.That(second.Removals).IsEqualTo(1);
        await Assert.That(root.Removals).IsEqualTo(1);
    }

    /// <summary>Verifies notifications for every property refresh the leaf without replacing listeners.</summary>
    /// <param name="name">The notification property name.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments("")]
    [Arguments(null)]
    public async Task AllPropertyNotificationKeepsSubscription(string? name)
    {
        var source = new Model();
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Model.Text)) { Source = source });
        source.SetTextAndNotify("all", name);
        var value = target.Text;
        var additions = source.Additions;
        expression.Dispose();
        await Assert.That(value).IsEqualTo("all");
        await Assert.That(additions).IsEqualTo(1);
    }

    /// <summary>Verifies repeated transfers keep the existing source subscription.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LeafNotificationsKeepSubscription()
    {
        var source = new Model { Text = InitialText };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Model.Text)) { Source = source });
        const int notificationCount = 10;
        for (var index = 0; index < notificationCount; index++)
        {
            source.Text = ChangedText;
        }

        expression.UpdateTarget();
        var additions = source.Additions;
        var removals = source.Removals;
        var value = target.Text;
        expression.Dispose();
        await Assert.That(value).IsEqualTo(ChangedText);
        await Assert.That(additions).IsEqualTo(1);
        await Assert.That(removals).IsEqualTo(0);
        await Assert.That(source.Removals).IsEqualTo(1);
    }

    /// <summary>Provides a target property without a dependency property.</summary>
    private sealed class ClrTarget : FrameworkElement
    {
        /// <summary>Gets or sets the transferred text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Provides observable text with subscription counters.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>Stores the text.</summary>
        private string _text = string.Empty;

        /// <summary>Stores the notification listeners.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Additions++;
                _changed += value;
            }

            remove
            {
                Removals++;
                _changed -= value;
            }
        }

        /// <summary>Gets the added subscription count.</summary>
        public int Additions { get; private set; }

        /// <summary>Gets the removed subscription count.</summary>
        public int Removals { get; private set; }

        /// <summary>Gets the text read count.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets or sets the text.</summary>
        public string Text
        {
            get
            {
                Reads++;
                return _text;
            }
            set
            {
                _text = value;
                _changed?.Invoke(this, new(nameof(Text)));
            }
        }

        /// <summary>Gets or sets the nested source.</summary>
        public Model? Child
        {
            get => field;
            set
            {
                field = value;
                _changed?.Invoke(this, new(nameof(Child)));
            }
        }

        /// <summary>Changes text and publishes the requested notification.</summary>
        /// <param name="value">The text.</param>
        /// <param name="name">The notification name.</param>
        public void SetTextAndNotify(string value, string? name)
        {
            _text = value;
            _changed?.Invoke(this, new(name));
        }
    }
}
