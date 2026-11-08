// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Associates an input gesture with a command.</summary>
public class InputBinding : Freezable, ICommandSource
{
    /// <summary>Identifies the command.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(InputBinding), new((object?)null));

    /// <summary>Identifies the command parameter.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(InputBinding), new((object?)null));

    /// <summary>Identifies the command target.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(InputBinding), new((object?)null));

    /// <summary>Stores the immutable gesture outside the dependency-property system.</summary>
    private InputGesture? _gesture;

    /// <summary>Initializes a new instance of the <see cref="InputBinding"/> class.</summary>
    /// <param name="command">The command to execute.</param>
    /// <param name="gesture">The gesture that invokes the command.</param>
    public InputBinding(ICommand command, InputGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(gesture);
        Command = command;
        _gesture = gesture;
    }

    /// <summary>Initializes a new instance of the <see cref="InputBinding"/> class.</summary>
    protected InputBinding()
    {
    }

    /// <summary>Gets or sets the command.</summary>
    [System.ComponentModel.TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty)!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(CommandProperty, value);
        }
    }

    /// <summary>Gets or sets the command parameter.</summary>
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    /// <summary>Gets or sets the explicit command target.</summary>
    public IInputElement? CommandTarget { get => (IInputElement?)GetValue(CommandTargetProperty); set => SetValue(CommandTargetProperty, value); }

    /// <summary>Gets or sets the input gesture.</summary>
    public virtual InputGesture? Gesture
    {
        get
        {
            ReadPreamble();
            return _gesture;
        }

        set
        {
            WritePreamble();
            if (ReferenceEquals(_gesture, value))
            {
                return;
            }

            _gesture = value;
            WritePostscript();
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new InputBinding();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable)._gesture;
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable)._gesture;
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable)._gesture;
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        _gesture = ((InputBinding)sourceFreezable)._gesture;
    }
}
