// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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
        new(null));

    /// <summary>Identifies the CommandParameter dependency property.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(ThumbButtonInfo),
        new(null));

    /// <summary>Identifies the CommandTarget dependency property.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        nameof(CommandTarget),
        typeof(IInputElement),
        typeof(ThumbButtonInfo),
        new(null));

    /// <summary>Identifies the Description dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ThumbButtonInfo),
        new(null));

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
        new(false));

    /// <summary>Identifies the IsEnabled dependency property.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(ThumbButtonInfo),
        new(true));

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

    /// <summary>Raises the click event for the button. The taskbar integration calls this when the button is clicked.</summary>
    internal void RaiseClick() => _click?.Invoke(this, EventArgs.Empty);

    /// <summary>Creates a new button description for the freezable infrastructure.</summary>
    /// <returns>A new button description.</returns>
    protected override Freezable CreateInstanceCore() => new ThumbButtonInfo();
}

#nullable restore annotations
