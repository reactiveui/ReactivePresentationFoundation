// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies binding expression tests.</summary>
public sealed class BindingExpressionTests
{
    /// <summary>The background text used in binding assertions.</summary>
    private const string BackgroundText = "background";

    /// <summary>The changed text used in binding assertions.</summary>
    private const string ChangedText = "changed";

    /// <summary>The Text used in binding assertions.</summary>
    private const string TextText = "Text";

    /// <summary>The initial text used in binding assertions.</summary>
    private const string InitialText = "initial";

    /// <summary>Verifies native dependency property binding updates and disposes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeDependencyPropertyBindingUpdatesAndDisposes()
    {
        var source = new TextBlock
        {
            Text = InitialText
        };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText) { Source = source });
        var initial = target.Text;
        source.SetValue(TextBlock.TextProperty, ChangedText);
        var changed = target.Text;
        binding.Dispose();
        source.Text = "detached";
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(changed).IsEqualTo(ChangedText);
        await Assert.That(target.Text).IsEqualTo(ChangedText);
    }

    /// <summary>Verifies data context replacement detaches previous notifications.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DataContextReplacementDetachesPreviousNotifications()
    {
        var first = new Model
        {
            Text = "first"
        };
        var second = new Model
        {
            Text = "second"
        };
        var target = new TextBlock
        {
            DataContext = first
        };
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText));
        first.Text = "updated";
        var updated = target.Text;
        target.DataContext = second;
        first.Text = "stale";
        var replaced = target.Text;
        second.Text = "current";
        var current = target.Text;
        binding.Dispose();
        await Assert.That(updated).IsEqualTo("updated");
        await Assert.That(replaced).IsEqualTo("second");
        await Assert.That(current).IsEqualTo("current");
    }

    /// <summary>Verifies background notifications queue to owner and disposed bindings ignore queued work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BackgroundNotificationsQueueToOwnerAndDisposedBindingsIgnoreQueuedWork()
    {
        var model = new Model
        {
            Text = InitialText
        };
        var target = new TextBlock();
        var binding = target.SetBinding(TextBlock.TextProperty, new Binding(TextText) { Source = model });
        var thread = new Thread(() => model.Text = BackgroundText);
        thread.Start();
        thread.Join();
        var beforePump = target.Text;
        target.Dispatcher.Pump();
        var afterPump = target.Text;
        var next = new Thread(() => model.Text = "ignored");
        next.Start();
        next.Join();
        binding.Dispose();
        target.Dispatcher.Pump();
        var afterDispose = target.Text;
        await Assert.That(beforePump).IsEqualTo(InitialText);
        await Assert.That(afterPump).IsEqualTo(BackgroundText);
        await Assert.That(afterDispose).IsEqualTo(BackgroundText);
    }

    /// <summary>Provides property notifications for binding tests.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>Occurs when model text changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the model text and notifies listeners.</summary>
        public string Text
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        } = string.Empty;
    }
}
