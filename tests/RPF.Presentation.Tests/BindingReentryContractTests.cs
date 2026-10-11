// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks genuine application callbacks cannot revive retired transfers or subscriptions.</summary>
public sealed class BindingReentryContractTests
{
    /// <summary>The obsolete source value.</summary>
    private const string ObsoleteText = "obsolete";

    /// <summary>The replacement source value.</summary>
    private const string CurrentText = "current";

    /// <summary>The foreign thread completion timeout.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>Checks converter retirement cannot publish over a current replacement or cleared target.</summary>
    /// <param name="replace">Whether the callback replaces the binding instead of clearing it.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterRetirementPreservesCurrentTarget(bool replace)
    {
        var target = new TextBlock();
        var original = new TextBlock { Text = ObsoleteText };
        var replacement = new TextBlock { Text = CurrentText };
        var converter = new CallbackConverter(() =>
        {
            if (replace)
            {
                _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = replacement });
                return;
            }

            BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        });
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = original, Converter = converter };
        var retired = target.SetBinding(TextBlock.TextProperty, definition);
        var value = target.Text;
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        original.Text = "retired-change";
        var later = target.Text;
        await Assert.That(value).IsEqualTo(replace ? CurrentText : string.Empty);
        await Assert.That(later).IsEqualTo(value);
        await Assert.That(ReferenceEquals(current, retired)).IsFalse();
        await Assert.That(current is not null).IsEqualTo(replace);
        await Assert.That(() => retired.UpdateTarget()).Throws<InvalidOperationException>();
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
    }

    /// <summary>Checks a user path getter cannot reacquire a leaf subscription after clearing its expression.</summary>
    /// <param name="mode">The actual transfer mode exercised by context refresh.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.OneWayToSource)]
    public async Task GetterRetirementCannotReacquireLeafSubscriptions(BindingMode mode)
    {
        var leaf = new Producer();
        var root = new GetterRoot(leaf);
        var target = new TextBlock { Text = ObsoleteText };
        BindingBase definition = new Binding("Child.Text") { Source = root, Mode = mode };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var subscribed = leaf.Subscribers;
        root.OnRead = () => BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        if (mode == BindingMode.OneWayToSource)
        {
            expression.UpdateTarget();
        }
        else
        {
            ((BindingExpression)expression).Refresh();
        }

        var retained = leaf.Subscribers;
        var value = target.Text;
        expression.Dispose();
        await Assert.That(subscribed).IsEqualTo(mode == BindingMode.OneWayToSource ? 0 : 1);
        await Assert.That(retained).IsEqualTo(0);
        await Assert.That(leaf.Subscribers).IsEqualTo(0);
        await Assert.That(value).IsEqualTo(string.Empty);
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsNull();
    }

    /// <summary>Checks rejected foreign retirement preserves the original live expression and its notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDisposeLeavesTheOwningBindingLive()
    {
        var source = new TextBlock { Text = ObsoleteText };
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                expression.Dispose();
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        source.Text = CurrentText;
        await Assert.That(joined).IsTrue();
        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(target.Text).IsEqualTo(CurrentText);
        await Assert.That(ReferenceEquals(target.GetBindingExpression(TextBlock.TextProperty), expression)).IsTrue();
    }

    /// <summary>Runs actual application replacement code before returning an obsolete converted value.</summary>
    /// <param name="callback">The retiring application callback.</param>
    private sealed class CallbackConverter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            callback();
            return ObsoleteText;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }

    /// <summary>Runs application code during a real intermediate source property read.</summary>
    /// <param name="leaf">The observed final path owner.</param>
    private sealed class GetterRoot(Producer leaf)
    {
        /// <summary>Gets or sets the application callback invoked during path evaluation.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets the actual next path segment after application code returns.</summary>
        public Producer Child
        {
            get
            {
                OnRead?.Invoke();
                return leaf;
            }
        }
    }

    /// <summary>Counts genuinely retained source event handlers.</summary>
    private sealed class Producer : INotifyPropertyChanged
    {
        /// <summary>The actual retained handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove => _handlers -= value;
        }

        /// <summary>Gets or sets the current source text.</summary>
        public string Text { get; set; } = ObsoleteText;

        /// <summary>Gets the actual retained source handler count.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;
    }
}
