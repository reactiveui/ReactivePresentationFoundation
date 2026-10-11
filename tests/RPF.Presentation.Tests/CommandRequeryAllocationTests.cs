// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation of a routed command requery and the order in which command bindings run.</summary>
[NotInParallel]
public sealed class CommandRequeryAllocationTests
{
    /// <summary>The number of buttons whose commands are bound on their panel.</summary>
    private const int Commands = 50;

    /// <summary>The number of requeries that warm the paths up.</summary>
    private const int WarmUp = 20;

    /// <summary>The number of measured requeries.</summary>
    private const int Requeries = 100;

    /// <summary>
    /// The largest allocation per command and requery, in bytes. Each query allocates its routed event arguments, about 80 bytes. Copying
    /// every binding of each element on the route allocated about 1,850 bytes per command before the bindings were matched in place, and
    /// recoercing IsEnabled for an unchanged answer about 420 bytes more.
    /// </summary>
    private const double BytesPerCommandBound = 160;

    /// <summary>The longest wait for a scenario on its own dispatcher thread.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>A requery of buttons whose commands are bound on their panel allocates no copies of the panel's bindings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARequeryDoesNotCopyTheBindingsOfTheRoute()
    {
        var (queries, bytes) = await RunOnDispatcherThread(static () =>
        {
            var panel = new StackPanel();
            var queries = 0;
            for (var index = 0; index < Commands; index++)
            {
                var command = new RoutedCommand(index.ToString(CultureInfo.InvariantCulture), typeof(CommandRequeryAllocationTests));
                _ = panel.CommandBindings.Add(new(command, null, (_, e) =>
                {
                    queries++;
                    e.CanExecute = true;
                }));
                _ = panel.Children.Add(new Button { Command = command });
            }

            for (var index = 0; index < WarmUp; index++)
            {
                Requery(panel);
            }

            queries = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < Requeries; index++)
            {
                Requery(panel);
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            return (queries, bytes / (double)Requeries / Commands);
        });

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Requery: {bytes:F1} bytes per command");
        await Assert.That(queries).IsEqualTo(Requeries * Commands);
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerCommandBound);
    }

    /// <summary>A requery of menu items whose answers do not change recoerces none of them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARequeryOfUnchangedMenuItemsDoesNotRecoerceThem()
    {
        var (queries, bytes) = await RunOnDispatcherThread(static () =>
        {
            var menu = new Menu();
            var queries = 0;
            for (var index = 0; index < Commands; index++)
            {
                var command = new RoutedCommand(index.ToString(CultureInfo.InvariantCulture), typeof(CommandRequeryAllocationTests));
                _ = menu.CommandBindings.Add(new(command, null, (_, e) =>
                {
                    queries++;
                    e.CanExecute = true;
                }));
                _ = menu.Items.Add(new MenuItem { Command = command });
            }

            for (var index = 0; index < WarmUp; index++)
            {
                Requery(menu);
            }

            queries = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < Requeries; index++)
            {
                Requery(menu);
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            return (queries, bytes / (double)Requeries / Commands);
        });

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Menu item requery: {bytes:F1} bytes per command");
        await Assert.That(queries).IsEqualTo(Requeries * Commands);
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerCommandBound);
    }

    /// <summary>A requery that changes the answer of a bound command still disables and enables its menu item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARequeryThatChangesTheAnswerTogglesTheMenuItem()
    {
        var states = await RunOnDispatcherThread(static () =>
        {
            var menu = new Menu();
            var command = new RoutedCommand();
            var allowed = true;
            _ = menu.CommandBindings.Add(new(command, null, (_, e) => e.CanExecute = allowed));
            var item = new MenuItem { Command = command };
            _ = menu.Items.Add(item);
            Requery(menu);
            var states = new List<bool> { item.IsEnabled };
            allowed = false;
            Requery(menu);
            states.Add(item.IsEnabled);
            Requery(menu);
            states.Add(item.IsEnabled);
            allowed = true;
            Requery(menu);
            states.Add(item.IsEnabled);
            return states;
        });

        await Assert.That(string.Join(',', states)).IsEqualTo("True,False,False,True");
    }

    /// <summary>Instance bindings of one command run before class bindings, in order, until one handles the query.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingsOfOneCommandRunInOrderUntilOneHandlesTheQuery()
    {
        var calls = await RunOnDispatcherThread(static () =>
        {
            var calls = new List<string>();
            var element = new OrderedBindingElement();
            _ = element.CommandBindings.Add(new(new RoutedCommand(), null, (_, _) => calls.Add("other")));
            _ = element.CommandBindings.Add(new(OrderedBindingElement.Probe, null, (_, _) => calls.Add("first")));
            _ = element.CommandBindings.Add(new(OrderedBindingElement.Probe, null, (_, e) =>
            {
                calls.Add("second");
                e.CanExecute = true;
            }));
            _ = element.CommandBindings.Add(new(OrderedBindingElement.Probe, null, (_, _) => calls.Add("third")));
            OrderedBindingElement.Calls = calls;
            var allowed = OrderedBindingElement.Probe.CanExecute(null, element);
            calls.Add(allowed ? "allowed" : "denied");
            calls.Add("---");
            element.CommandBindings.Clear();
            _ = OrderedBindingElement.Probe.CanExecute(null, element);
            OrderedBindingElement.Calls = null;
            return calls;
        });

        await Assert.That(string.Join(',', calls)).IsEqualTo("first,second,allowed,---,class,class");
    }

    /// <summary>A binding that a handler adds while a query runs takes part in the next query only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABindingAddedDuringAQueryRunsInTheNextQuery()
    {
        var calls = await RunOnDispatcherThread(static () =>
        {
            var calls = new List<string>();
            var element = new Border();
            var command = new RoutedCommand();
            var added = false;
            _ = element.CommandBindings.Add(new(command, null, (_, _) =>
            {
                calls.Add("original");
                if (!added)
                {
                    added = true;
                    _ = element.CommandBindings.Add(new(command, null, (_, _) => calls.Add("added")));
                }
            }));
            _ = command.CanExecute(null, element);
            calls.Add("---");
            _ = command.CanExecute(null, element);
            return calls;
        });

        await Assert.That(string.Join(',', calls)).IsEqualTo("original,---,original,added");
    }

    /// <summary>A requery that changes the answer of a bound command still disables and enables its button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARequeryThatChangesTheAnswerTogglesTheButton()
    {
        var states = await RunOnDispatcherThread(static () =>
        {
            var panel = new StackPanel();
            var command = new RoutedCommand();
            var allowed = true;
            _ = panel.CommandBindings.Add(new(command, null, (_, e) => e.CanExecute = allowed));
            var button = new Button { Command = command };
            _ = panel.Children.Add(button);
            Requery(panel);
            var states = new List<bool> { button.IsEnabled };
            allowed = false;
            Requery(panel);
            states.Add(button.IsEnabled);
            Requery(panel);
            states.Add(button.IsEnabled);
            allowed = true;
            Requery(panel);
            states.Add(button.IsEnabled);
            return states;
        });

        await Assert.That(string.Join(',', states)).IsEqualTo("True,False,False,True");
    }

    /// <summary>Suggests a requery and runs the queued notifications.</summary>
    /// <param name="element">An element on the dispatcher thread.</param>
    private static void Requery(UIElement element)
    {
        CommandManager.InvalidateRequerySuggested();
        element.Dispatcher.Pump();
    }

    /// <summary>Runs a scenario on a new thread with its own dispatcher.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The scenario result.</returns>
    private static Task<T> RunOnDispatcherThread<T>(Func<T> scenario)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(scenario());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task.WaitAsync(Timeout);
    }

    /// <summary>An element whose class binds the probe command twice.</summary>
    private sealed class OrderedBindingElement : Border
    {
        /// <summary>Initializes static members of the <see cref="OrderedBindingElement"/> class.</summary>
        static OrderedBindingElement()
        {
            CommandManager.RegisterClassCommandBinding(typeof(OrderedBindingElement), new(Probe, null, static (_, _) => Calls?.Add("class")));
            CommandManager.RegisterClassCommandBinding(typeof(OrderedBindingElement), new(Probe, null, static (_, _) => Calls?.Add("class")));
        }

        /// <summary>Gets the command bound by the instance and the class.</summary>
        public static RoutedCommand Probe { get; } = new();

        /// <summary>Gets or sets the list that records the class handler calls.</summary>
        public static List<string>? Calls { get; set; }
    }
}
