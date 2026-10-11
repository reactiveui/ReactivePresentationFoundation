// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/ThumbButtonInfo.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Describes a button shown on the taskbar thumbnail of a window.</summary>
public sealed class ThumbButtonInfo : Freezable, ICommandSource
{
    /// <summary>Identifies the Command dependency property.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(ThumbButtonInfo),
        new(null, static (d, e) => ((ThumbButtonInfo)d).OnCommandChanged(e)));

    /// <summary>Identifies the CommandParameter dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(ThumbButtonInfo),
        new(null, static (d, _) => ((ThumbButtonInfo)d).UpdateCanExecute()));

    /// <summary>Identifies the CommandTarget dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        nameof(CommandTarget),
        typeof(IInputElement),
        typeof(ThumbButtonInfo),
        new(null, static (d, _) => ((ThumbButtonInfo)d).UpdateCanExecute()));

    /// <summary>Identifies the Description dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ThumbButtonInfo),
        new(string.Empty, null, static (_, value) => CoerceDescription((string)value)));

    /// <summary>Identifies the DismissWhenClicked dependency property.</summary>
    public static readonly DependencyProperty DismissWhenClickedProperty = DependencyProperty.Register(
        nameof(DismissWhenClicked),
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(false));

    /// <summary>Identifies the ImageSource dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
        nameof(ImageSource),
        typeof(ImageSource),
        typeof(ThumbButtonInfo),
        new(null));

    /// <summary>Identifies the IsBackgroundVisible dependency property.</summary>
    public static readonly DependencyProperty IsBackgroundVisibleProperty = DependencyProperty.Register(
        nameof(IsBackgroundVisible),
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(true));

    /// <summary>Identifies the IsEnabled dependency property.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(true, null, static (d, value) => ((ThumbButtonInfo)d).CoerceIsEnabledValue((bool)value)));

    /// <summary>Identifies the IsInteractive dependency property.</summary>
    public static readonly DependencyProperty IsInteractiveProperty = DependencyProperty.Register(
        nameof(IsInteractive),
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(true));

    /// <summary>Identifies the Visibility dependency property.</summary>
    public static readonly DependencyProperty VisibilityProperty = DependencyProperty.Register(
        nameof(Visibility),
        typeof(Visibility),
        typeof(ThumbButtonInfo),
        new(Visibility.Visible));

    /// <summary>The longest description the native button structure holds, including its terminating character.</summary>
    private const int MaximumDescriptionLength = 260;

    /// <summary>Identifies the private property that records whether the command can run, which IsEnabled follows.</summary>
    private static readonly DependencyProperty CanExecuteProperty = DependencyProperty.Register(
        "_CanExecute",
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(true, static (d, _) => d.CoerceValue(IsEnabledProperty)));

    /// <summary>Stores the handlers for the click event.</summary>
    private EventHandler _click;

    /// <summary>Occurs when the button is clicked on the taskbar thumbnail.</summary>
    public event EventHandler Click
    {
        add => _click += value;
        remove => _click -= value;
    }

    /// <summary>Gets or sets the command that runs when the button is clicked.</summary>
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the parameter passed to the command.</summary>
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets the element on which the command runs.</summary>
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    /// <summary>Gets or sets the tooltip text of the button.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets whether the thumbnail closes when the button is clicked.</summary>
    public bool DismissWhenClicked
    {
        get => (bool)GetValue(DismissWhenClickedProperty);
        set => SetValue(DismissWhenClickedProperty, value);
    }

    /// <summary>Gets or sets the image shown on the button.</summary>
    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets or sets whether the button's background is shown.</summary>
    public bool IsBackgroundVisible
    {
        get => (bool)GetValue(IsBackgroundVisibleProperty);
        set => SetValue(IsBackgroundVisibleProperty, value);
    }

    /// <summary>Gets or sets whether the button is enabled.</summary>
    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>Gets or sets whether the button responds to the pointer.</summary>
    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    /// <summary>Gets or sets whether the button is visible.</summary>
    public Visibility Visibility
    {
        get => (Visibility)GetValue(VisibilityProperty);
        set => SetValue(VisibilityProperty, value);
    }

    /// <summary>Gets or sets whether the command can run, which decides whether the button is enabled.</summary>
    private bool CanExecute
    {
        get => (bool)GetValue(CanExecuteProperty);
        set => SetValue(CanExecuteProperty, value);
    }

    /// <summary>Raises the click event and runs the command. The taskbar integration calls this when the button is clicked.</summary>
    internal void InvokeClick()
    {
        _click?.Invoke(this, EventArgs.Empty);
        InvokeCommand();
    }

    /// <summary>Creates a new button description for the freezable infrastructure.</summary>
    /// <returns>A new button description.</returns>
    protected override Freezable CreateInstanceCore() => new ThumbButtonInfo();

    /// <summary>Shortens a description to what the native button structure holds.</summary>
    /// <param name="text">The requested text.</param>
    /// <returns>The text that applies.</returns>
    private static string CoerceDescription(string text) => text?.Length >= MaximumDescriptionLength ? text[..(MaximumDescriptionLength - 1)] : text;

    /// <summary>Lets the button be enabled only while its command can run.</summary>
    /// <param name="enabled">The requested value.</param>
    /// <returns>The value that applies.</returns>
    private object CoerceIsEnabledValue(bool enabled) => enabled && CanExecute;

    /// <summary>Moves the command hooks from the old command to the new one.</summary>
    /// <param name="e">The change.</param>
    private void OnCommandChanged(DependencyPropertyChangedEventArgs e)
    {
        var oldCommand = (ICommand)e.OldValue;
        var newCommand = (ICommand)e.NewValue;
        if (oldCommand == newCommand)
        {
            return;
        }

        Hook(oldCommand, false);
        Hook(newCommand, true);
    }

    /// <summary>Starts or stops following whether a command can run.</summary>
    /// <param name="command">The command, or null for none.</param>
    /// <param name="attach">Whether to start following it.</param>
    private void Hook(ICommand command, bool attach)
    {
        if (command is null)
        {
            return;
        }

        if (attach)
        {
            CanExecuteChangedEventManager.AddHandler(command, OnCanExecuteChanged);
        }
        else
        {
            CanExecuteChangedEventManager.RemoveHandler(command, OnCanExecuteChanged);
        }

        UpdateCanExecute();
    }

    /// <summary>Runs the command when it can run.</summary>
    private void InvokeCommand()
    {
        var command = Command;
        if (command is null)
        {
            return;
        }

        var parameter = CommandParameter;
        var target = CommandTarget;
        var routed = command as RoutedCommand;
        if (!(routed is not null ? routed.CanExecute(parameter, target) : command.CanExecute(parameter)))
        {
            return;
        }

        if (routed is not null)
        {
            routed.Execute(parameter, target);
            return;
        }

        command.Execute(parameter);
    }

    /// <summary>Updates whether the button is enabled when the command changes whether it can run.</summary>
    /// <param name="sender">The command.</param>
    /// <param name="e">The event data.</param>
    private void OnCanExecuteChanged(object sender, EventArgs e) => UpdateCanExecute();

    /// <summary>Asks the command whether it can run.</summary>
    private void UpdateCanExecute()
    {
        var command = Command;
        CanExecute = command is null || (command is RoutedCommand routed ? routed.CanExecute(CommandParameter, CommandTarget) : command.CanExecute(CommandParameter));
    }
}

#nullable restore annotations
