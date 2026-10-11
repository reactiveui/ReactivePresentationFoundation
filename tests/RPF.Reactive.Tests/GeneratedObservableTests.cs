// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Navigation;

namespace RPF.Reactive.Tests;

/// <summary>Checks the typed observables generated for the properties and events of the WPF types.</summary>
public sealed class GeneratedObservableTests
{
    /// <summary>A changed opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>An opacity set after the subscription ended.</summary>
    private const double QuarterOpacity = 0.25;

    /// <summary>A grid row.</summary>
    private const int SecondRow = 2;

    /// <summary>A grid row set after the subscription ended.</summary>
    private const int ThirdRow = 3;

    /// <summary>The data context set while observing.</summary>
    private const string Context = "context";

    /// <summary>The value a page function returns.</summary>
    private const string Result = "result";

    /// <summary>The data contexts the data context observable reports.</summary>
    private static readonly object?[] ExpectedContexts = [Context];

    /// <summary>A dependency property observable is typed as the property, starts with the current value and stops when disposed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PropertyObservableIsTypedAndDetaches()
    {
        List<double> values = [];
        await OnUiThread(() =>
        {
            var border = new Border();
            IObservable<double> opacity = border.ObserveOpacity();
            var subscription = opacity.Subscribe(values.Add);
            border.Opacity = HalfOpacity;
            subscription.Dispose();
            border.Opacity = QuarterOpacity;
        });

        await Assert.That(values).IsEquivalentTo([1, HalfOpacity], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>An attached property observable is a static member of the owner that observes the property on an element.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AttachedPropertyIsObservedThroughItsOwner()
    {
        List<int> rows = [];
        await OnUiThread(() =>
        {
            var button = new Button();
            var subscription = Grid.ObserveRow(button).Subscribe(rows.Add);
            Grid.SetRow(button, SecondRow);
            subscription.Dispose();
            Grid.SetRow(button, ThirdRow);
        });

        await Assert.That(rows).IsEquivalentTo([0, SecondRow], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A routed event observable receives the event's arguments and removes its handler when disposed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RoutedEventObservableDeliversArgumentsUntilDisposed()
    {
        List<RoutedEvent> received = [];
        await OnUiThread(() =>
        {
            var toggle = new ToggleButton();
            var subscription = toggle.ObserveChecked().Subscribe(args => received.Add(args.RoutedEvent));
            toggle.IsChecked = true;
            toggle.IsChecked = false;
            subscription.Dispose();
            toggle.IsChecked = true;
        });

        await Assert.That(received).IsEquivalentTo([ToggleButton.CheckedEvent], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>An event whose arguments are a struct is observed with the arguments' type.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClrEventObservableDeliversStructArguments()
    {
        List<object?> contexts = [];
        await OnUiThread(() =>
        {
            var element = new Border();
            using var subscription = element.ObserveDataContextChanged().Subscribe(args => contexts.Add(args.NewValue));
            element.DataContext = Context;
        });

        await Assert.That(contexts).IsEquivalentTo(ExpectedContexts, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>An attached event observable is a static member of the owner that adds its handler to an element.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AttachedEventIsObservedThroughItsOwner()
    {
        var count = 0;
        await OnUiThread(() =>
        {
            var element = new Border();
            var subscription = FocusManager.ObserveGotFocus(element).Subscribe(_ => count++);
            var focus = new RoutedEventArgs(FocusManager.GotFocusEvent, element);
            element.RaiseEvent(focus);
            subscription.Dispose();
            element.RaiseEvent(new(FocusManager.GotFocusEvent, element));
        });

        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>A static event observable is a static member of the owner.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task StaticEventIsObservedThroughItsOwner()
    {
        var count = 0;
        await OnUiThread(() =>
        {
            var subscription = ComponentDispatcher.ObserveThreadIdle().Subscribe(_ => count++);
            ComponentDispatcher.RaiseIdle();
            subscription.Dispose();
            ComponentDispatcher.RaiseIdle();
        });

        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>An event of a generic type is observed with the type's arguments.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GenericTypeEventIsObserved()
    {
        if (typeof(PageFunction<string>).Assembly.GetName().Name == "PresentationFramework")
        {
            Skip.Test("WPF raises Return only for a page function hosted by a navigation service.");
        }

        List<string> results = [];
        await OnUiThread(() =>
        {
            var page = new ReturningPage();
            using var subscription = page.ObserveReturn().Subscribe(args => results.Add(args.Result));
            page.Finish(Result);
        });

        await Assert.That(results).IsEquivalentTo([Result], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The ribbon assembly has typed observables of its own properties.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RibbonPropertyIsObservable()
    {
        List<bool> states = [];
        await OnUiThread(() =>
        {
            var ribbon = new Ribbon();
            using var subscription = ribbon.ObserveShowQuickAccessToolBarOnTop().Subscribe(states.Add);
            ribbon.ShowQuickAccessToolBarOnTop = false;
        });

        await Assert.That(states).IsEquivalentTo([true, false], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Runs an action on a new thread, which owns the elements it creates.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A task that completes when the action has run.</returns>
    private static Task OnUiThread(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>A page function that returns a value on request.</summary>
    private sealed class ReturningPage : PageFunction<string>
    {
        /// <summary>Returns a value.</summary>
        /// <param name="value">The value.</param>
        public void Finish(string value) => OnReturn(new(value));
    }
}
