// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Publishes the read-only pointer, stylus, touch and keyboard state of a three-dimensional input element.</summary>
public partial class UIElement3D
{
    /// <summary>Identifies the read-only IsMouseDirectlyOver dependency property.</summary>
    public static readonly DependencyProperty IsMouseDirectlyOverProperty;

    /// <summary>Identifies the read-only IsKeyboardFocusWithin dependency property.</summary>
    public static readonly DependencyProperty IsKeyboardFocusWithinProperty;

    /// <summary>Identifies the read-only IsMouseCaptured dependency property.</summary>
    public static readonly DependencyProperty IsMouseCapturedProperty;

    /// <summary>Identifies the read-only IsMouseCaptureWithin dependency property.</summary>
    public static readonly DependencyProperty IsMouseCaptureWithinProperty;

    /// <summary>Identifies the read-only IsStylusDirectlyOver dependency property.</summary>
    public static readonly DependencyProperty IsStylusDirectlyOverProperty;

    /// <summary>Identifies the read-only IsStylusCaptured dependency property.</summary>
    public static readonly DependencyProperty IsStylusCapturedProperty;

    /// <summary>Identifies the read-only IsStylusCaptureWithin dependency property.</summary>
    public static readonly DependencyProperty IsStylusCaptureWithinProperty;

    /// <summary>Identifies the read-only IsKeyboardFocused dependency property.</summary>
    public static readonly DependencyProperty IsKeyboardFocusedProperty;

    /// <summary>Identifies the read-only IsMouseOver dependency property.</summary>
    public static readonly DependencyProperty IsMouseOverProperty;

    /// <summary>Identifies the read-only IsStylusOver dependency property.</summary>
    public static readonly DependencyProperty IsStylusOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesDirectlyOver dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesDirectlyOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesOver dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesOverProperty;

    /// <summary>Identifies the read-only AreAnyTouchesCaptured dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesCapturedProperty;

    /// <summary>Identifies the read-only AreAnyTouchesCapturedWithin dependency property.</summary>
    public static readonly DependencyProperty AreAnyTouchesCapturedWithinProperty;

    /// <summary>Authorizes publication of IsStylusDirectlyOver.</summary>
    internal static readonly DependencyPropertyKey IsStylusDirectlyOverPropertyKey;

    /// <summary>Authorizes publication of IsStylusCaptured.</summary>
    internal static readonly DependencyPropertyKey IsStylusCapturedPropertyKey;

    /// <summary>Authorizes publication of IsStylusCaptureWithin.</summary>
    internal static readonly DependencyPropertyKey IsStylusCaptureWithinPropertyKey;

    /// <summary>Authorizes publication of IsStylusOver.</summary>
    internal static readonly DependencyPropertyKey IsStylusOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesDirectlyOver.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesDirectlyOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesOver.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesOverPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesCaptured.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedPropertyKey;

    /// <summary>Authorizes publication of AreAnyTouchesCapturedWithin.</summary>
    internal static readonly DependencyPropertyKey AreAnyTouchesCapturedWithinPropertyKey;

    /// <summary>Retains the observers of IsMouseDirectlyOver changes.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseDirectlyOverChangedHandlers;

    /// <summary>Retains the observers of IsKeyboardFocusWithin changes.</summary>
    private DependencyPropertyChangedEventHandler? _isKeyboardFocusWithinChangedHandlers;

    /// <summary>Retains the observers of IsMouseCaptured changes.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseCapturedChangedHandlers;

    /// <summary>Retains the observers of IsMouseCaptureWithin changes.</summary>
    private DependencyPropertyChangedEventHandler? _isMouseCaptureWithinChangedHandlers;

    /// <summary>Retains the observers of IsStylusDirectlyOver changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusDirectlyOverChangedHandlers;

    /// <summary>Retains the observers of IsStylusCaptured changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCapturedChangedHandlers;

    /// <summary>Retains the observers of IsStylusCaptureWithin changes.</summary>
    private DependencyPropertyChangedEventHandler? _isStylusCaptureWithinChangedHandlers;

    /// <summary>Retains the observers of IsKeyboardFocused changes.</summary>
    private DependencyPropertyChangedEventHandler? _isKeyboardFocusedChangedHandlers;

    /// <summary>Initializes static members of the <see cref="UIElement3D"/> class.</summary>
    static UIElement3D()
    {
        IsMouseDirectlyOverProperty = UIElement.IsMouseDirectlyOverProperty.AddOwner(typeof(UIElement3D));
        UIElement.IsMouseDirectlyOverPropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, IsMouseDirectlyOver_Changed));
        IsKeyboardFocusWithinProperty = UIElement.IsKeyboardFocusWithinProperty.AddOwner(typeof(UIElement3D));
        UIElement.IsKeyboardFocusWithinPropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, IsKeyboardFocusWithin_Changed));
        IsMouseCapturedProperty = UIElement.IsMouseCapturedProperty.AddOwner(typeof(UIElement3D));
        UIElement.IsMouseCapturedPropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, IsMouseCaptured_Changed));
        IsMouseCaptureWithinProperty = UIElement.IsMouseCaptureWithinProperty.AddOwner(typeof(UIElement3D));
        UIElement.IsMouseCaptureWithinPropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, IsMouseCaptureWithin_Changed));
        IsStylusDirectlyOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusDirectlyOver), typeof(bool), typeof(UIElement3D), new(false, IsStylusDirectlyOver_Changed));
        IsStylusDirectlyOverProperty = IsStylusDirectlyOverPropertyKey.DependencyProperty;
        IsStylusCapturedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusCaptured), typeof(bool), typeof(UIElement3D), new(false, IsStylusCaptured_Changed));
        IsStylusCapturedProperty = IsStylusCapturedPropertyKey.DependencyProperty;
        IsStylusCaptureWithinPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusCaptureWithin), typeof(bool), typeof(UIElement3D), new(false, IsStylusCaptureWithin_Changed));
        IsStylusCaptureWithinProperty = IsStylusCaptureWithinPropertyKey.DependencyProperty;
        IsKeyboardFocusedProperty = UIElement.IsKeyboardFocusedProperty.AddOwner(typeof(UIElement3D));
        UIElement.IsKeyboardFocusedPropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, IsKeyboardFocused_Changed));
        IsMouseOverProperty = UIElement.IsMouseOverProperty.AddOwner(typeof(UIElement3D));
        IsStylusOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusOver), typeof(bool), typeof(UIElement3D), new(false));
        IsStylusOverProperty = IsStylusOverPropertyKey.DependencyProperty;
        AreAnyTouchesDirectlyOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesDirectlyOver), typeof(bool), typeof(UIElement3D), new(false));
        AreAnyTouchesDirectlyOverProperty = AreAnyTouchesDirectlyOverPropertyKey.DependencyProperty;
        AreAnyTouchesOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesOver), typeof(bool), typeof(UIElement3D), new(false));
        AreAnyTouchesOverProperty = AreAnyTouchesOverPropertyKey.DependencyProperty;
        AreAnyTouchesCapturedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesCaptured), typeof(bool), typeof(UIElement3D), new(false));
        AreAnyTouchesCapturedProperty = AreAnyTouchesCapturedPropertyKey.DependencyProperty;
        AreAnyTouchesCapturedWithinPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesCapturedWithin), typeof(bool), typeof(UIElement3D), new(false));
        AreAnyTouchesCapturedWithinProperty = AreAnyTouchesCapturedWithinPropertyKey.DependencyProperty;
        RegisterCoreMetadata();
        RegisterInputClassHandlers();
    }

    /// <summary>Occurs when IsMouseDirectlyOver changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsMouseDirectlyOverChanged
    {
        add => _isMouseDirectlyOverChangedHandlers += value;
        remove => _isMouseDirectlyOverChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsKeyboardFocusWithin changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsKeyboardFocusWithinChanged
    {
        add => _isKeyboardFocusWithinChangedHandlers += value;
        remove => _isKeyboardFocusWithinChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsMouseCaptured changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsMouseCapturedChanged
    {
        add => _isMouseCapturedChangedHandlers += value;
        remove => _isMouseCapturedChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsMouseCaptureWithin changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsMouseCaptureWithinChanged
    {
        add => _isMouseCaptureWithinChangedHandlers += value;
        remove => _isMouseCaptureWithinChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsStylusDirectlyOver changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusDirectlyOverChanged
    {
        add => _isStylusDirectlyOverChangedHandlers += value;
        remove => _isStylusDirectlyOverChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsStylusCaptured changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusCapturedChanged
    {
        add => _isStylusCapturedChangedHandlers += value;
        remove => _isStylusCapturedChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsStylusCaptureWithin changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsStylusCaptureWithinChanged
    {
        add => _isStylusCaptureWithinChangedHandlers += value;
        remove => _isStylusCaptureWithinChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Occurs when IsKeyboardFocused changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsKeyboardFocusedChanged
    {
        add => _isKeyboardFocusedChangedHandlers += value;
        remove => _isKeyboardFocusedChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Gets a value indicating the IsMouseDirectlyOver state.</summary>
    public bool IsMouseDirectlyOver => (bool)GetValue(IsMouseDirectlyOverProperty)!;

    /// <summary>Gets a value indicating the IsKeyboardFocusWithin state.</summary>
    public bool IsKeyboardFocusWithin => (bool)GetValue(IsKeyboardFocusWithinProperty)!;

    /// <summary>Gets a value indicating the IsMouseCaptured state.</summary>
    public bool IsMouseCaptured => (bool)GetValue(IsMouseCapturedProperty)!;

    /// <summary>Gets a value indicating the IsMouseCaptureWithin state.</summary>
    public bool IsMouseCaptureWithin => (bool)GetValue(IsMouseCaptureWithinProperty)!;

    /// <summary>Gets a value indicating the IsStylusDirectlyOver state.</summary>
    public bool IsStylusDirectlyOver => (bool)GetValue(IsStylusDirectlyOverProperty)!;

    /// <summary>Gets a value indicating the IsStylusCaptured state.</summary>
    public bool IsStylusCaptured => (bool)GetValue(IsStylusCapturedProperty)!;

    /// <summary>Gets a value indicating the IsStylusCaptureWithin state.</summary>
    public bool IsStylusCaptureWithin => (bool)GetValue(IsStylusCaptureWithinProperty)!;

    /// <summary>Gets a value indicating the IsKeyboardFocused state.</summary>
    public bool IsKeyboardFocused => (bool)GetValue(IsKeyboardFocusedProperty)!;

    /// <summary>Gets a value indicating the IsMouseOver state.</summary>
    public bool IsMouseOver => (bool)GetValue(IsMouseOverProperty)!;

    /// <summary>Gets a value indicating the IsStylusOver state.</summary>
    public bool IsStylusOver => (bool)GetValue(IsStylusOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesDirectlyOver state.</summary>
    public bool AreAnyTouchesDirectlyOver => (bool)GetValue(AreAnyTouchesDirectlyOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesOver state.</summary>
    public bool AreAnyTouchesOver => (bool)GetValue(AreAnyTouchesOverProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesCaptured state.</summary>
    public bool AreAnyTouchesCaptured => (bool)GetValue(AreAnyTouchesCapturedProperty)!;

    /// <summary>Gets a value indicating the AreAnyTouchesCapturedWithin state.</summary>
    public bool AreAnyTouchesCapturedWithin => (bool)GetValue(AreAnyTouchesCapturedWithinProperty)!;

    /// <summary>Publishes a read-only state value.</summary>
    /// <param name="key">The property key.</param>
    /// <param name="value">The new state.</param>
    internal void SetState(DependencyPropertyKey key, bool value) => SetDerivedReadOnlyBoolean(key, _ => value);

    /// <summary>Invoked when IsMouseDirectlyOver changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsMouseDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsKeyboardFocusWithin changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsMouseCaptured changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsMouseCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsMouseCaptureWithin changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsMouseCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsStylusDirectlyOver changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusDirectlyOverChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsStylusCaptured changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusCapturedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsStylusCaptureWithin changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsStylusCaptureWithinChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Invoked when IsKeyboardFocused changes.</summary>
    /// <param name="e">The property change data.</param>
    protected virtual void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Dispatches a committed IsMouseDirectlyOver change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsMouseDirectlyOver_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsMouseDirectlyOverChanged(args);
        element._isMouseDirectlyOverChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsKeyboardFocusWithin change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsKeyboardFocusWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsKeyboardFocusWithinChanged(args);
        element._isKeyboardFocusWithinChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsMouseCaptured change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsMouseCaptured_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsMouseCapturedChanged(args);
        element._isMouseCapturedChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsMouseCaptureWithin change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsMouseCaptureWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsMouseCaptureWithinChanged(args);
        element._isMouseCaptureWithinChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsStylusDirectlyOver change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusDirectlyOver_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsStylusDirectlyOverChanged(args);
        element._isStylusDirectlyOverChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsStylusCaptured change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusCaptured_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsStylusCapturedChanged(args);
        element._isStylusCapturedChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsStylusCaptureWithin change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsStylusCaptureWithin_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsStylusCaptureWithinChanged(args);
        element._isStylusCaptureWithinChangedHandlers?.Invoke(element, args);
    }

    /// <summary>Dispatches a committed IsKeyboardFocused change.</summary>
    /// <param name="owner">The element whose property changed.</param>
    /// <param name="args">The committed change.</param>
    private static void IsKeyboardFocused_Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var element = (UIElement3D)owner;
        element.OnIsKeyboardFocusedChanged(args);
        element._isKeyboardFocusedChangedHandlers?.Invoke(element, args);
    }
}
