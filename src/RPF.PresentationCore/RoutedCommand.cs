// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Routes command eligibility and execution through an input target's ancestors.</summary>
[System.ComponentModel.TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
[System.Windows.Markup.ValueSerializer("System.Windows.Input.CommandValueSerializer, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
public class RoutedCommand : ICommand
{
    /// <summary>Stores the command's lazily requested default gestures.</summary>
    private InputGestureCollection? _inputGestures;

    /// <summary>Initializes a new instance of the <see cref="RoutedCommand"/> class.</summary>
    public RoutedCommand()
    {
        CommandManager.EnsureInitialized();
        Name = string.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedCommand"/> class.</summary>
    /// <param name="name">The command name.</param>
    /// <param name="ownerType">The declaring type.</param>
    public RoutedCommand(string name, Type ownerType)
        : this(name, ownerType, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RoutedCommand"/> class.</summary>
    /// <param name="name">The command name.</param>
    /// <param name="ownerType">The declaring type.</param>
    /// <param name="inputGestures">The default gestures.</param>
    public RoutedCommand(string name, Type ownerType, InputGestureCollection? inputGestures)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(ownerType);
        Name = name;
        OwnerType = ownerType;
        _inputGestures = inputGestures;
        CommandManager.EnsureInitialized();
    }

    /// <summary>Occurs when command sources should refresh execution eligibility.</summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>Gets the declared command name.</summary>
    public string Name { get; }

    /// <summary>Gets the declaring type, or null for an unnamed command.</summary>
    public Type? OwnerType { get; }

    /// <summary>Gets the command's default input gestures.</summary>
    public InputGestureCollection InputGestures => _inputGestures ??= new();

    /// <summary>Queries handlers starting at an explicit target or the focused element.</summary>
    /// <param name="parameter">The value supplied to handlers.</param>
    /// <param name="target">The route origin, or null to use keyboard focus.</param>
    /// <returns>Whether a handler permits execution.</returns>
    public bool CanExecute(object? parameter, IInputElement? target)
        => CanExecute(parameter, target, out _);

    /// <summary>Routes execution starting at an explicit target or the focused element.</summary>
    /// <param name="parameter">The value supplied to handlers.</param>
    /// <param name="target">The route origin, or null to use keyboard focus.</param>
    public void Execute(object? parameter, IInputElement? target)
    {
        var inputTarget = ResolveTarget(target);
        if (inputTarget is null)
        {
            return;
        }

        var args = new ExecutedRoutedEventArgs(this, parameter) { RoutedEvent = CommandManager.PreviewExecutedEvent };
        Raise(inputTarget, args);
        if (args.Handled)
        {
            return;
        }

        args.RoutedEvent = CommandManager.ExecutedEvent;
        Raise(inputTarget, args);
    }

    /// <inheritdoc/>
    bool ICommand.CanExecute(object? parameter) => CanExecute(parameter, null);

    /// <inheritdoc/>
    void ICommand.Execute(object? parameter) => Execute(parameter, null);

    /// <summary>Queries handlers while preserving the command's input-routing instruction.</summary>
    /// <param name="parameter">The value supplied to handlers.</param>
    /// <param name="target">The route origin, or null to use keyboard focus.</param>
    /// <param name="continueRouting">Whether the initiating input should continue routing.</param>
    /// <returns>Whether a handler permits execution.</returns>
    internal bool CanExecute(object? parameter, IInputElement? target, out bool continueRouting)
    {
        var inputTarget = ResolveTarget(target);
        if (inputTarget is null)
        {
            continueRouting = false;
            return false;
        }

        var args = new CanExecuteRoutedEventArgs(this, parameter) { RoutedEvent = CommandManager.PreviewCanExecuteEvent };
        Raise(inputTarget, args);
        if (!args.Handled)
        {
            args.RoutedEvent = CommandManager.CanExecuteEvent;
            Raise(inputTarget, args);
        }

        continueRouting = args.ContinueRouting;
        return args.CanExecute;
    }

    /// <summary>Checks supported input targets and resolves the focus fallback.</summary>
    /// <param name="target">The explicit target.</param>
    /// <returns>The supported route origin, or null when focus is absent.</returns>
    private static IInputElement? ResolveTarget(IInputElement? target)
    {
        if (target is not null and not UIElement and not ContentElement)
        {
            throw new InvalidOperationException("A command target must be a UIElement or ContentElement.");
        }

        return target ?? Keyboard.FocusedElement;
    }

    /// <summary>Composes command routing with the target's routed-event implementation.</summary>
    /// <param name="target">The route origin.</param>
    /// <param name="args">The command event state.</param>
    private static void Raise(IInputElement target, RoutedEventArgs args)
    {
        if (target is UIElement visual)
        {
            visual.RaiseEvent(args);
        }
        else
        {
            ((ContentElement)target).RaiseEvent(args);
        }
    }
}
