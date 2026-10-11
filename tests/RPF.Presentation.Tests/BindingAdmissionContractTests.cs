// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks per-property admission through genuine source construction callbacks.</summary>
public sealed class BindingAdmissionContractTests
{
    /// <summary>The superseded source value.</summary>
    private const string ObsoleteText = "obsolete";

    /// <summary>The replacement source value.</summary>
    private const string CurrentText = "current";

    /// <summary>The unrelated property's transferred value.</summary>
    private const double BoundOpacity = 0.6;

    /// <summary>Checks native-confirmed getter and event-add detach outcomes without returning an obsolete candidate.</summary>
    /// <remarks>Native WPF returns no candidate when these callbacks retire the initial binding.</remarks>
    /// <param name="eventAdd">Whether the callback runs from producer registration rather than its getter.</param>
    /// <param name="replace">Whether the callback installs a replacement rather than cancelling.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ConstructionCallbacksPreserveCurrentAdmission(bool eventAdd, bool replace)
    {
        var source = new Producer(ObsoleteText);
        var replacement = new Producer(CurrentText);
        var target = new TextBlock();
        Action callback = () =>
        {
            source.OnAdd = null;
            source.OnRead = null;
            if (replace)
            {
                _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = replacement });
                return;
            }

            BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        };
        source.OnAdd = eventAdd ? callback : null;
        source.OnRead = eventAdd ? null : callback;
        BindingExpressionBase? candidate = null;
        var failure = Capture(() => candidate = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = source }));
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        var value = target.Text;
        var retained = source.Subscribers;
        var replacementRetained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(retained).IsEqualTo(0);
        await Assert.That(failure?.GetType()).IsEqualTo(eventAdd ? typeof(NullReferenceException) : typeof(InvalidOperationException));
        await Assert.That(candidate).IsNull();
        await Assert.That(current is not null).IsEqualTo(replace);
        await Assert.That(current?.ParentBinding.Source).IsSameReferenceAs(replace ? replacement : null);
        await Assert.That(value).IsEqualTo(replace ? CurrentText : string.Empty);
        await Assert.That(replacementRetained).IsEqualTo(replace ? 1 : 0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks callbacks affecting another property do not cancel a valid pending attachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnrelatedPropertyAdmissionDoesNotCancelTheCandidate()
    {
        var source = new Producer(ObsoleteText);
        var target = new TextBlock();
        var otherSource = new Control { Opacity = BoundOpacity };
        source.OnRead = () =>
        {
            source.OnRead = null;
            _ = target.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { Source = otherSource });
        };
        using var candidate = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = source });
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        var value = target.Text;
        var opacity = target.Opacity;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        BindingOperations.ClearBinding(target, UIElement.OpacityProperty);
        await Assert.That(ReferenceEquals(candidate, current)).IsTrue();
        await Assert.That(value).IsEqualTo(ObsoleteText);
        await Assert.That(opacity).IsEqualTo(BoundOpacity);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks producer construction failure preserves its original error and an already installed replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructionFailurePreservesReplacementAndFirstError()
    {
        var expected = new InvalidOperationException("original source construction failure");
        var source = new Producer(ObsoleteText);
        var replacement = new Producer(CurrentText);
        var target = new TextBlock();
        source.OnAdd = () =>
        {
            _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = replacement });
            throw expected;
        };
        var failure = Capture(() => target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = source }));
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        var value = target.Text;
        var retained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(current?.ParentBinding.Source).IsSameReferenceAs(replacement);
        await Assert.That(value).IsEqualTo(CurrentText);
        await Assert.That(retained).IsEqualTo(1);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks removal callbacks preserve the latest binding, literal assignment or cancellation even when cleanup fails.</summary>
    /// <param name="replace">Whether the callback attaches a replacement.</param>
    /// <param name="literal">Whether the callback assigns a literal instead of clearing.</param>
    /// <param name="throwOnRemove">Whether the real producer removal also fails.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    public async Task ClearingPreservesRemovalCallbackWinner(bool replace, bool literal, bool throwOnRemove)
    {
        var source = new Producer(ObsoleteText) { ThrowOnRemove = throwOnRemove };
        var replacement = new Producer(CurrentText);
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = source });
        source.OnRemove = () =>
        {
            if (replace)
            {
                _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = replacement });
            }
            else if (literal)
            {
                target.SetValue(TextBlock.TextProperty, CurrentText);
            }
            else
            {
                BindingOperations.ClearBinding(target, TextBlock.TextProperty);
            }
        };
        var failure = Capture(() => BindingOperations.ClearBinding(target, TextBlock.TextProperty));
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        var value = target.Text;
        var retained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(failure).IsSameReferenceAs(throwOnRemove ? source.RemoveFailure : null);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(current is not null).IsEqualTo(replace);
        await Assert.That(value).IsEqualTo(replace || literal ? CurrentText : string.Empty);
        await Assert.That(retained).IsEqualTo(replace ? 1 : 0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks superseded retirement rejects a new candidate before its producer is registered.</summary>
    /// <param name="replace">Whether retirement replaces the binding rather than cancelling.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetirementCancellationDoesNotConstructAnUnownedCandidate(bool replace)
    {
        var source = new Producer(ObsoleteText);
        var candidate = new Producer(ObsoleteText);
        var replacement = new Producer(CurrentText);
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = source });
        source.OnRemove = () =>
        {
            if (replace)
            {
                _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = replacement });
                return;
            }

            BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        };
        var failure = Capture(() => target.SetBinding(TextBlock.TextProperty, new Binding(nameof(Producer.Text)) { Source = candidate }));
        var current = target.GetBindingExpression(TextBlock.TextProperty);
        var value = target.Text;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(candidate.Adds).IsEqualTo(0);
        await Assert.That(candidate.Subscribers).IsEqualTo(0);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(current is not null).IsEqualTo(replace);
        await Assert.That(value).IsEqualTo(replace ? CurrentText : string.Empty);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Captures the same observable public exception.</summary>
    /// <param name="operation">The genuine public operation.</param>
    /// <returns>The observed exception or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Runs application code during actual event registration and source reads.</summary>
    /// <param name="text">The retained source value.</param>
    private sealed class Producer(string text) : INotifyPropertyChanged
    {
        /// <summary>The genuinely retained source handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _handlers += value;
                OnAdd?.Invoke();
            }

            remove
            {
                _handlers -= value;
                OnRemove?.Invoke();
                if (!ThrowOnRemove)
                {
                    return;
                }

                throw RemoveFailure;
            }
        }

        /// <summary>Gets or sets the application registration callback.</summary>
        public Action? OnAdd { get; set; }

        /// <summary>Gets or sets the application getter callback.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets or sets the application removal callback.</summary>
        public Action? OnRemove { get; set; }

        /// <summary>Gets the actual event registration count.</summary>
        public int Adds { get; private set; }

        /// <summary>Gets whether source removal throws after application code.</summary>
        public bool ThrowOnRemove { get; init; }

        /// <summary>Gets the original source removal error.</summary>
        public InvalidOperationException RemoveFailure { get; } = new("original producer removal failure");

        /// <summary>Gets the actual source value after application code returns.</summary>
        public string Text
        {
            get
            {
                OnRead?.Invoke();
                return text;
            }
        }

        /// <summary>Gets the actual retained source handler count.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;
    }
}
