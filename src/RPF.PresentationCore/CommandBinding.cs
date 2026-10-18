// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Associates a command with routed eligibility and execution handlers.</summary>
public class CommandBinding
{
    /// <summary>Initializes a new instance of the <see cref="CommandBinding"/> class.</summary>
    public CommandBinding()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CommandBinding"/> class.</summary>
    /// <param name="command">The associated command.</param>
    public CommandBinding(ICommand command)
        : this(command, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CommandBinding"/> class.</summary>
    /// <param name="command">The associated command.</param>
    /// <param name="executed">The execution handler.</param>
    public CommandBinding(ICommand command, ExecutedRoutedEventHandler? executed)
        : this(command, executed, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CommandBinding"/> class.</summary>
    /// <param name="command">The associated command.</param>
    /// <param name="executed">The execution handler.</param>
    /// <param name="canExecute">The eligibility handler.</param>
    public CommandBinding(ICommand command, ExecutedRoutedEventHandler? executed, CanExecuteRoutedEventHandler? canExecute)
    {
        Command = command;
        Executed = executed;
        CanExecute = canExecute;
    }

    /// <summary>Occurs during tunneling eligibility queries.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the CanExecuteRoutedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the CanExecuteRoutedEventHandler delegate identity.")]
    public event CanExecuteRoutedEventHandler? PreviewCanExecute;

    /// <summary>Occurs during bubbling eligibility queries.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the CanExecuteRoutedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the CanExecuteRoutedEventHandler delegate identity.")]
    public event CanExecuteRoutedEventHandler? CanExecute;

    /// <summary>Occurs before bubbling command execution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the ExecutedRoutedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the ExecutedRoutedEventHandler delegate identity.")]
    public event ExecutedRoutedEventHandler? PreviewExecuted;

    /// <summary>Occurs during bubbling command execution.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical WPF contract requires the ExecutedRoutedEventHandler delegate identity.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical WPF contract requires the ExecutedRoutedEventHandler delegate identity.")]
    public event ExecutedRoutedEventHandler? Executed;

    /// <summary>Gets or sets the associated command.</summary>
    public ICommand Command
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = null!;

    /// <summary>Invokes the handler for a matching routed query or execution.</summary>
    /// <param name="sender">The binding owner.</param>
    /// <param name="e">The routed command state.</param>
    internal void Invoke(object sender, RoutedEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        if (e is CanExecuteRoutedEventArgs query)
        {
            OnCanExecute(sender, query);
        }
        else if (e is ExecutedRoutedEventArgs execution)
        {
            var handler = ReferenceEquals(e.RoutedEvent, CommandManager.PreviewExecutedEvent) ? PreviewExecuted : Executed;
            if (handler is not null && CheckCanExecute(sender, execution))
            {
                handler(sender, execution);
                e.Handled = true;
            }
        }
    }

    /// <summary>Invokes the matching query handler and claims successful queries.</summary>
    /// <param name="sender">The binding owner.</param>
    /// <param name="e">The eligibility state.</param>
    private void OnCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        if (ReferenceEquals(e.RoutedEvent, CommandManager.PreviewCanExecuteEvent))
        {
            if (PreviewCanExecute is not { } previewHandler)
            {
                return;
            }

            previewHandler(sender, e);
        }
        else if (CanExecute is { } handler)
        {
            handler(sender, e);
        }
        else if (Executed is not null)
        {
            e.CanExecute = true;
        }

        if (!e.CanExecute)
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Checks this binding's bubbling eligibility handler before execution.</summary>
    /// <param name="sender">The binding owner.</param>
    /// <param name="e">The execution state.</param>
    /// <returns>Whether this binding permits execution.</returns>
    private bool CheckCanExecute(object sender, ExecutedRoutedEventArgs e)
    {
        var eligibility = new CanExecuteRoutedEventArgs(e.Command, e.Parameter)
        {
            RoutedEvent = CommandManager.CanExecuteEvent,
            Source = e.OriginalSource,
        };
        eligibility.Source = e.Source;
        OnCanExecute(sender, eligibility);
        return eligibility.CanExecute;
    }
}
