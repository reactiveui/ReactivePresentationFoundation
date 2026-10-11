// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;

#nullable disable annotations
namespace System.Windows.Documents;

/// <summary>Connects a hyperlink to clicks, commands and its base URI.</summary>
public partial class Hyperlink : ICommandSource, IUriContext
{
    /// <summary>Identifies the bubbling click event.</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(nameof(Click), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Hyperlink));

    /// <summary>Identifies the command invoked by a click.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(Hyperlink),
        new(static (owner, e) => ((Hyperlink)owner).OnCommandChanged((ICommand)e.OldValue, (ICommand)e.NewValue)));

    /// <summary>Identifies the parameter of the command.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(Hyperlink),
        new(static (owner, _) => ((Hyperlink)owner).UpdateCanExecute()));

    /// <summary>Identifies the target of the command.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        nameof(CommandTarget),
        typeof(IInputElement),
        typeof(Hyperlink),
        new(static (owner, _) => ((Hyperlink)owner).UpdateCanExecute()));

    /// <summary>Stores the handler of the command's can-execute notifications.</summary>
    private EventHandler<EventArgs> _canExecuteChanged;

    /// <summary>Stores whether the command currently allows execution.</summary>
    private bool _canExecute = true;

    /// <summary>Occurs when the hyperlink is clicked.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF declares Hyperlink.Click as RoutedEventHandler; the public API must match.")]
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    /// <summary>Gets or sets the command invoked by a click.</summary>
    public ICommand Command { get => (ICommand)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    /// <summary>Gets or sets the parameter of the command.</summary>
    public object CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    /// <summary>Gets or sets the element on which a routed command executes.</summary>
    public IInputElement CommandTarget { get => (IInputElement)GetValue(CommandTargetProperty); set => SetValue(CommandTargetProperty, value); }

    /// <summary>Gets or sets the base URI used to resolve a relative destination.</summary>
    protected virtual Uri BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <inheritdoc/>
    protected override bool IsEnabledCore => base.IsEnabledCore && _canExecute;

    /// <summary>Gets whether this hyperlink is in a rich text box that can be edited, where a click needs the Control key.</summary>
    private bool IsEditable => RootDocument?.FormattingOwner is RichTextBox { IsReadOnly: false };

    /// <inheritdoc/>
    Uri IUriContext.BaseUri { get => BaseUri; set => BaseUri = value; }

    /// <summary>Raises the click event, navigates and executes the command.</summary>
    protected virtual void OnClick()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            ContentElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        DoNavigation(this);
        RaiseEvent(new(ClickEvent, this));
        ExecuteCommand();
    }

    /// <inheritdoc/>
    /// <param name="e">The key data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!e.Handled && e.Key == Key.Enter)
        {
            OnKeyDown(this, e);
        }
        else
        {
            base.OnKeyDown(e);
        }
    }

    /// <inheritdoc/>
    /// <param name="e">The mouse button data.</param>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonDown(e);
        if (!IsEnabled || (IsEditable && (Keyboard.Modifiers & ModifierKeys.Control) == 0))
        {
            return;
        }

        OnMouseLeftButtonDown(this, e);
    }

    /// <inheritdoc/>
    /// <param name="e">The mouse button data.</param>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonUp(e);
        OnMouseLeftButtonUp(this, e);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new HyperlinkAutomationPeer(this);

    /// <summary>Executes the command when it allows execution.</summary>
    private void ExecuteCommand()
    {
        if (Command is not { } command)
        {
            return;
        }

        var parameter = CommandParameter;
        if (command is RoutedCommand routed)
        {
            var target = CommandTarget ?? this;
            if (routed.CanExecute(parameter, target))
            {
                routed.Execute(parameter, target);
            }
        }
        else if (command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }
    }

    /// <summary>Moves the can-execute subscription to a new command.</summary>
    /// <param name="oldCommand">The previous command.</param>
    /// <param name="newCommand">The new command.</param>
    private void OnCommandChanged(ICommand oldCommand, ICommand newCommand)
    {
        if (oldCommand is not null && _canExecuteChanged is not null)
        {
            CanExecuteChangedEventManager.RemoveHandler(oldCommand, _canExecuteChanged);
        }

        if (newCommand is not null)
        {
            _canExecuteChanged ??= (_, _) => UpdateCanExecute();
            CanExecuteChangedEventManager.AddHandler(newCommand, _canExecuteChanged);
        }

        UpdateCanExecute();
    }

    /// <summary>Re-evaluates whether the command allows execution and refreshes the enabled state.</summary>
    private void UpdateCanExecute()
    {
        var command = Command;
        var parameter = CommandParameter;
        _canExecute = command is null ||
            (command is RoutedCommand routed ? routed.CanExecute(parameter, CommandTarget ?? this) : command.CanExecute(parameter));
        CoerceValue(IsEnabledProperty);
    }
}
