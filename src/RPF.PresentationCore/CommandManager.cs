// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;

namespace System.Windows.Input;

/// <summary>Coordinates command routing and dispatcher-scoped eligibility notifications.</summary>
public sealed class CommandManager
{
    /// <summary>Identifies tunneling command eligibility queries.</summary>
    public static readonly RoutedEvent PreviewCanExecuteEvent = EventManager.RegisterRoutedEvent(
        "PreviewCanExecute",
        RoutingStrategy.Tunnel,
        typeof(CanExecuteRoutedEventHandler),
        typeof(CommandManager));

    /// <summary>Identifies bubbling command eligibility queries.</summary>
    public static readonly RoutedEvent CanExecuteEvent = EventManager.RegisterRoutedEvent(
        "CanExecute",
        RoutingStrategy.Bubble,
        typeof(CanExecuteRoutedEventHandler),
        typeof(CommandManager));

    /// <summary>Identifies tunneling command execution.</summary>
    public static readonly RoutedEvent PreviewExecutedEvent = EventManager.RegisterRoutedEvent(
        "PreviewExecuted",
        RoutingStrategy.Tunnel,
        typeof(ExecutedRoutedEventHandler),
        typeof(CommandManager));

    /// <summary>Identifies bubbling command execution.</summary>
    public static readonly RoutedEvent ExecutedEvent = EventManager.RegisterRoutedEvent(
        "Executed",
        RoutingStrategy.Bubble,
        typeof(ExecutedRoutedEventHandler),
        typeof(CommandManager));

    /// <summary>Guards class binding registration and snapshots.</summary>
    private static readonly MediaFrameLock ClassBindingLock = new();

    /// <summary>Stores bindings associated with element classes.</summary>
    private static readonly Dictionary<Type, List<CommandBinding>> ClassBindings = [];

    /// <summary>Stores gesture bindings associated with element classes.</summary>
    private static readonly Dictionary<Type, List<InputBinding>> ClassInputBindings = [];

    /// <summary>Retains each dispatcher's independent command coordinator.</summary>
    [ThreadStatic]
    private static CommandManager? _current;

    /// <summary>Retains requery subscriptions for this coordinator's dispatcher.</summary>
    private readonly RequeryState _requeryState = new();

    /// <summary>Installs routing hooks through the existing class-handler mechanism.</summary>
    static CommandManager()
    {
        foreach (var type in new[] { typeof(UIElement), typeof(ContentElement), typeof(UIElement3D) })
        {
            EventManager.RegisterClassHandler(type, PreviewCanExecuteEvent, new CanExecuteRoutedEventHandler(OnCanExecute));
            EventManager.RegisterClassHandler(type, CanExecuteEvent, new CanExecuteRoutedEventHandler(OnCanExecute));
            EventManager.RegisterClassHandler(type, PreviewExecutedEvent, new ExecutedRoutedEventHandler(OnExecuted));
            EventManager.RegisterClassHandler(type, ExecutedEvent, new ExecutedRoutedEventHandler(OnExecuted));
        }

        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.KeyDownEvent, new KeyEventHandler(OnKeyDown));
        EventManager.RegisterClassHandler(typeof(ContentElement), ContentElement.KeyDownEvent, new KeyEventHandler(OnKeyDown));
        EventManager.RegisterClassHandler(typeof(UIElement3D), UIElement3D.KeyDownEvent, new KeyEventHandler(OnKeyDown));
    }

    /// <summary>Initializes a new instance of the <see cref="CommandManager"/> class.</summary>
    private CommandManager()
    {
    }

    /// <summary>Occurs when commands should refresh their eligibility on the current dispatcher.</summary>
    public static event EventHandler? RequerySuggested
    {
        add
        {
            if (value is null)
            {
                return;
            }

            (_current ??= new())._requeryState.Add(value);
        }

        remove
        {
            if (value is null)
            {
                return;
            }

            _current?._requeryState.Remove(value);
        }
    }

    /// <summary>Queues one eligibility notification on the current dispatcher.</summary>
    public static void InvalidateRequerySuggested() => (_current ??= new())._requeryState.Invalidate();

    /// <summary>Registers command handlers shared by an element class.</summary>
    /// <param name="type">The element class.</param>
    /// <param name="commandBinding">The shared command binding.</param>
    public static void RegisterClassCommandBinding(Type type, CommandBinding commandBinding)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(commandBinding);
        lock (ClassBindingLock)
        {
            ref var bindings = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(ClassBindings, type, out _);
            bindings ??= [];
            bindings.Add(commandBinding);
        }
    }

    /// <summary>Registers gesture bindings shared by an element class.</summary>
    /// <param name="type">The element class.</param>
    /// <param name="inputBinding">The shared gesture binding.</param>
    public static void RegisterClassInputBinding(Type type, InputBinding inputBinding)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(inputBinding);
        lock (ClassBindingLock)
        {
            ref var bindings = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(ClassInputBindings, type, out _);
            bindings ??= [];
            bindings.Add(inputBinding);
            if (!inputBinding.IsFrozen)
            {
                inputBinding.Freeze();
            }
        }
    }

    /// <summary>Adds a bubbling eligibility handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void AddCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler) => AddHandler(element, CanExecuteEvent, handler);

    /// <summary>Removes a bubbling eligibility handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void RemoveCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler) => RemoveHandler(element, CanExecuteEvent, handler);

    /// <summary>Adds a tunneling eligibility handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void AddPreviewCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler) => AddHandler(element, PreviewCanExecuteEvent, handler);

    /// <summary>Removes a tunneling eligibility handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void RemovePreviewCanExecuteHandler(UIElement element, CanExecuteRoutedEventHandler handler) => RemoveHandler(element, PreviewCanExecuteEvent, handler);

    /// <summary>Adds a bubbling execution handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void AddExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler) => AddHandler(element, ExecutedEvent, handler);

    /// <summary>Removes a bubbling execution handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void RemoveExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler) => RemoveHandler(element, ExecutedEvent, handler);

    /// <summary>Adds a tunneling execution handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void AddPreviewExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler) => AddHandler(element, PreviewExecutedEvent, handler);

    /// <summary>Removes a tunneling execution handler.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="handler">The callback.</param>
    public static void RemovePreviewExecutedHandler(UIElement element, ExecutedRoutedEventHandler handler) => RemoveHandler(element, PreviewExecutedEvent, handler);

    /// <summary>Forces registration of command class handlers before input is raised.</summary>
    internal static void EnsureInitialized() => _ = PreviewCanExecuteEvent;

    /// <summary>Attaches a typed handler to an element.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="routedEvent">The command event.</param>
    /// <param name="handler">The callback.</param>
    private static void AddHandler(UIElement element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.AddHandler(routedEvent, handler);
    }

    /// <summary>Detaches a typed handler from an element.</summary>
    /// <param name="element">The handler owner.</param>
    /// <param name="routedEvent">The command event.</param>
    /// <param name="handler">The callback.</param>
    private static void RemoveHandler(UIElement element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.RemoveHandler(routedEvent, handler);
    }

    /// <summary>Dispatches a routed eligibility query to matching bindings.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="e">The eligibility state.</param>
    private static void OnCanExecute(object sender, CanExecuteRoutedEventArgs e) => InvokeBindings(sender, e.Command, e);

    /// <summary>Dispatches routed execution to matching bindings.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="e">The execution state.</param>
    private static void OnExecuted(object sender, ExecutedRoutedEventArgs e) => InvokeBindings(sender, e.Command, e);

    /// <summary>Translates one physical key into at most one command invocation.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="e">The physical key state.</param>
    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        if (sender is not IInputElement routeTarget)
        {
            return;
        }

        if (TryInputBindings(sender, routeTarget, e, out var commandTarget, out var parameter))
        {
            return;
        }

        _ = TryCommandGestures(sender, commandTarget ?? routeTarget, parameter, e);
    }

    /// <summary>Attempts translation through explicit input bindings.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="target">The original command target.</param>
    /// <param name="input">The physical key.</param>
    /// <param name="commandTarget">The target from the last matching input binding.</param>
    /// <param name="parameter">The parameter from the last matching input binding.</param>
    /// <returns>Whether a binding matched.</returns>
    private static bool TryInputBindings(object sender, IInputElement target, KeyEventArgs input, out IInputElement? commandTarget, out object? parameter)
    {
        var local = sender switch
        {
            UIElement visual => visual.GetInputBindingsInternal(),
            UIElement3D visual3D => visual3D.GetInputBindingsInternal(),
            _ => ((ContentElement)sender).GetInputBindingsInternal(),
        };
        var binding = local?.FindMatch(sender, input);
        var command = binding?.Command;
        commandTarget = binding?.CommandTarget;
        parameter = binding?.CommandParameter;
        if (command is null)
        {
            binding = FindClassInputBinding(sender, input);
            if (binding is not null)
            {
                command = binding.Command;
                commandTarget = binding.CommandTarget;
                parameter = binding.CommandParameter;
            }
        }

        if (command is null)
        {
            return false;
        }

        ExecuteInputBinding(command, parameter, commandTarget ?? target, input);
        return true;
    }

    /// <summary>Attempts translation through gestures owned by routed commands.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="target">The original command target.</param>
    /// <param name="parameter">The parameter from the matching input binding, if any.</param>
    /// <param name="input">The physical key.</param>
    /// <returns>Whether a gesture matched.</returns>
    private static bool TryCommandGestures(object sender, IInputElement target, object? parameter, KeyEventArgs input)
    {
        if (FindGestureCommand(sender, input) is not { } command)
        {
            return false;
        }

        ExecuteInputBinding(command, parameter, target, input);
        return true;
    }

    /// <summary>Finds the first command bound on a route element, instance bindings before class bindings, that has a gesture matching a key.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="input">The physical key.</param>
    /// <returns>The command, or null when no gesture matches.</returns>
    /// <remarks>As in WPF, the bindings and gestures are matched in place; the command runs after the match, outside the class binding lock.</remarks>
    private static RoutedCommand? FindGestureCommand(object sender, KeyEventArgs input)
    {
        if (GetCommandBindings(sender) is { } instanceBindings)
        {
            for (var index = 0; index < instanceBindings.Count; index++)
            {
                if (MatchGesture(instanceBindings[index], sender, input) is { } command)
                {
                    return command;
                }
            }
        }

        lock (ClassBindingLock)
        {
            for (var type = sender.GetType(); type is not null; type = type.BaseType)
            {
                if (!ClassBindings.TryGetValue(type, out var registered))
                {
                    continue;
                }

                for (var index = 0; index < registered.Count; index++)
                {
                    if (MatchGesture(registered[index], sender, input) is { } command)
                    {
                        return command;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>Checks whether the routed command of a binding has a gesture matching a key.</summary>
    /// <param name="binding">The command binding.</param>
    /// <param name="sender">The current route target.</param>
    /// <param name="input">The physical key.</param>
    /// <returns>The routed command, or null when it has no matching gesture.</returns>
    private static RoutedCommand? MatchGesture(CommandBinding binding, object sender, KeyEventArgs input)
    {
        if (binding.Command is not RoutedCommand command)
        {
            return null;
        }

        var gestures = command.InputGestures;
        for (var index = 0; index < gestures.Count; index++)
        {
            if (gestures[index].Matches(sender, input))
            {
                return command;
            }
        }

        return null;
    }

    /// <summary>Executes a translated binding and applies the routed command's continuation choice.</summary>
    /// <param name="command">The matched command.</param>
    /// <param name="parameter">The command parameter.</param>
    /// <param name="target">The command target.</param>
    /// <param name="input">The input event to mark.</param>
    private static void ExecuteInputBinding(ICommand command, object? parameter, IInputElement target, KeyEventArgs input)
    {
        if (ReferenceEquals(command, ApplicationCommands.NotACommand))
        {
            return;
        }

        var continueRouting = false;
        var canExecute = command is RoutedCommand routed
            ? routed.CanExecute(parameter, target, out continueRouting)
            : command.CanExecute(parameter);
        if (canExecute)
        {
            continueRouting = false;
            if (command is RoutedCommand routedCommand)
            {
                routedCommand.Execute(parameter, target);
            }
            else
            {
                command.Execute(parameter);
            }
        }

        input.Handled = !continueRouting;
    }

    /// <summary>Searches a live class registration group in last-declared-first order.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="input">The input event.</param>
    /// <returns>The first matching binding, if any.</returns>
    private static InputBinding? FindClassInputBinding(object sender, KeyEventArgs input)
    {
        lock (ClassBindingLock)
        {
            for (var type = sender.GetType(); type is not null; type = type.BaseType)
            {
                if (ClassInputBindings.TryGetValue(type, out var registered))
                {
                    var binding = FindClassInputBinding(registered, sender, input);
                    if (binding is not null)
                    {
                        return binding;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>Searches one live class registration group in last-declared-first order.</summary>
    /// <param name="bindings">The class registration group.</param>
    /// <param name="sender">The route element.</param>
    /// <param name="input">The input event.</param>
    /// <returns>The first matching binding, if any.</returns>
    [SuppressMessage("Style", "RCS1146", Justification = "WPF reads the virtual Gesture property twice, which can be observable.")]
    private static InputBinding? FindClassInputBinding(List<InputBinding> bindings, object sender, KeyEventArgs input)
    {
        for (var index = bindings.Count - 1; index >= 0; index--)
        {
            var binding = bindings[index];
            if (binding.Command is not null && binding.Gesture is not null && binding.Gesture.Matches(sender, input))
            {
                return binding;
            }
        }

        return null;
    }

    /// <summary>Gets the existing instance command bindings of a route element without creating a collection.</summary>
    /// <param name="sender">The route element.</param>
    /// <returns>The existing collection, if any.</returns>
    private static CommandBindingCollection? GetCommandBindings(object sender) => sender switch
    {
        UIElement visual => visual.GetCommandBindingsInternal(),
        UIElement3D visual3D => visual3D.GetCommandBindingsInternal(),
        _ => ((ContentElement)sender).GetCommandBindingsInternal(),
    };

    /// <summary>Evaluates instance bindings before class bindings in derived-first order.</summary>
    /// <param name="sender">The current route target.</param>
    /// <param name="command">The routed command identity.</param>
    /// <param name="e">The routed command state.</param>
    /// <remarks>The matching bindings are captured before the first one runs, and only a second match allocates.</remarks>
    private static void InvokeBindings(object sender, ICommand command, RoutedEventArgs e)
    {
        CommandBinding? first = null;
        List<CommandBinding>? matches = null;
        if (GetCommandBindings(sender) is { } instanceBindings)
        {
            for (var index = 0; index < instanceBindings.Count; index++)
            {
                AddMatch(instanceBindings[index], command, ref first, ref matches);
            }
        }

        lock (ClassBindingLock)
        {
            for (var type = sender.GetType(); type is not null; type = type.BaseType)
            {
                if (ClassBindings.TryGetValue(type, out var registered))
                {
                    for (var index = 0; index < registered.Count; index++)
                    {
                        AddMatch(registered[index], command, ref first, ref matches);
                    }
                }
            }
        }

        if (matches is null)
        {
            first?.Invoke(sender, e);
            return;
        }

        for (var index = 0; index < matches.Count; index++)
        {
            matches[index].Invoke(sender, e);
            if (e.Handled)
            {
                return;
            }
        }
    }

    /// <summary>Records a binding of the queried command, keeping a single match without a list.</summary>
    /// <param name="binding">The candidate binding.</param>
    /// <param name="command">The routed command identity.</param>
    /// <param name="first">The first match.</param>
    /// <param name="matches">Every match in order, once there is more than one.</param>
    private static void AddMatch(CommandBinding binding, ICommand command, ref CommandBinding? first, ref List<CommandBinding>? matches)
    {
        if (!ReferenceEquals(binding.Command, command))
        {
            return;
        }

        if (first is null)
        {
            first = binding;
            return;
        }

        matches ??= [first];
        matches.Add(binding);
    }

    /// <summary>Stores weak requery handlers and coalesces dispatcher notifications.</summary>
    private sealed class RequeryState
    {
        /// <summary>Stores callbacks without retaining controls or view models.</summary>
        private readonly List<WeakReference<EventHandler>> _handlers = [];

        /// <summary>Stores the dispatcher owning these callbacks.</summary>
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        /// <summary>Prevents duplicate queued notifications.</summary>
        private bool _pending;

        /// <summary>Caches the queued notification callback.</summary>
        private Action? _raise;

        /// <summary>Adds a weak callback.</summary>
        /// <param name="handler">The callback retained by its owner.</param>
        internal void Add(EventHandler handler) => _handlers.Add(new(handler));

        /// <summary>Removes the last matching callback and dead registrations.</summary>
        /// <param name="handler">The callback to remove.</param>
        internal void Remove(EventHandler handler)
        {
            for (var index = _handlers.Count - 1; index >= 0; index--)
            {
                if (!_handlers[index].TryGetTarget(out var existing))
                {
                    _handlers.RemoveAt(index);
                }
                else if (existing == handler)
                {
                    _handlers.RemoveAt(index);
                    break;
                }
            }
        }

        /// <summary>Queues a coalesced notification.</summary>
        internal void Invalidate()
        {
            if (_pending || _dispatcher.HasShutdownStarted)
            {
                return;
            }

            _pending = true;
            _ = _dispatcher.BeginInvoke(_raise ??= Raise, DispatcherPriority.Background);
        }

        /// <summary>Invokes a stable callback snapshot outside collection enumeration.</summary>
        private void Raise()
        {
            _pending = false;
            var handlers = ArrayPool<EventHandler>.Shared.Rent(_handlers.Count);
            var count = 0;
            try
            {
                for (var index = _handlers.Count - 1; index >= 0; index--)
                {
                    if (_handlers[index].TryGetTarget(out var handler))
                    {
                        handlers[count] = handler;
                        count++;
                    }
                    else
                    {
                        _handlers.RemoveAt(index);
                    }
                }

                for (var index = count - 1; index >= 0; index--)
                {
                    handlers[index](null, EventArgs.Empty);
                }
            }
            finally
            {
                // Pooled arrays must not keep the weakly held callbacks alive.
                ArrayPool<EventHandler>.Shared.Return(handlers, clearArray: true);
            }
        }
    }
}
