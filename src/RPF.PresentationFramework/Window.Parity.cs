// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides the WPF window properties, events and activation members.</summary>
public partial class Window
{
    /// <summary>Identifies the Title dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(Window),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the Topmost dependency property.</summary>
    public static readonly DependencyProperty TopmostProperty = DependencyProperty.Register(
        nameof(Topmost),
        typeof(bool),
        typeof(Window),
        new FrameworkPropertyMetadata(false, static (d, e) => ((Window)d)._host?.Topmost = (bool)e.NewValue));

    /// <summary>Identifies the Left dependency property.</summary>
    public static readonly DependencyProperty LeftProperty = DependencyProperty.Register(
        nameof(Left),
        typeof(double),
        typeof(Window),
        new FrameworkPropertyMetadata(double.NaN, static (d, _) => ((Window)d).OnLeftOrTopValueChanged()));

    /// <summary>Identifies the Top dependency property.</summary>
    public static readonly DependencyProperty TopProperty = DependencyProperty.Register(
        nameof(Top),
        typeof(double),
        typeof(Window),
        new FrameworkPropertyMetadata(double.NaN, static (d, _) => ((Window)d).OnLeftOrTopValueChanged()));

    /// <summary>Identifies the Icon dependency property.</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(ImageSource),
        typeof(Window),
        new FrameworkPropertyMetadata(null, static (d, e) => ((Window)d).OnIconValueChanged((ImageSource)e.NewValue)));

    /// <summary>Identifies the ResizeMode dependency property.</summary>
    public static readonly DependencyProperty ResizeModeProperty = DependencyProperty.Register(
        nameof(ResizeMode),
        typeof(ResizeMode),
        typeof(Window),
        new FrameworkPropertyMetadata(ResizeMode.CanResize, static (d, _) => ((Window)d).UpdateNativeChrome()),
        static value => Enum.IsDefined((ResizeMode)value));

    /// <summary>Identifies the WindowStyle dependency property.</summary>
    public static readonly DependencyProperty WindowStyleProperty = DependencyProperty.Register(
        nameof(WindowStyle),
        typeof(WindowStyle),
        typeof(Window),
        new FrameworkPropertyMetadata(WindowStyle.SingleBorderWindow, static (d, _) => ((Window)d).UpdateNativeChrome(), static (d, value) => ((Window)d).CoerceWindowStyle((WindowStyle)value)),
        static value => Enum.IsDefined((WindowStyle)value));

    /// <summary>Identifies the SizeToContent dependency property.</summary>
    public static readonly DependencyProperty SizeToContentProperty = DependencyProperty.Register(
        nameof(SizeToContent),
        typeof(SizeToContent),
        typeof(Window),
        new FrameworkPropertyMetadata(SizeToContent.Manual, static (d, _) => ((Window)d).OnSizeToContentValueChanged()),
        static value => Enum.IsDefined((SizeToContent)value));

    /// <summary>Identifies the ShowInTaskbar dependency property.</summary>
    public static readonly DependencyProperty ShowInTaskbarProperty = DependencyProperty.Register(
        nameof(ShowInTaskbar),
        typeof(bool),
        typeof(Window),
        new FrameworkPropertyMetadata(true, static (d, _) => ((Window)d).UpdateNativeChrome()));

    /// <summary>Identifies the ShowActivated dependency property.</summary>
    public static readonly DependencyProperty ShowActivatedProperty = DependencyProperty.Register(
        nameof(ShowActivated),
        typeof(bool),
        typeof(Window),
        new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the AllowsTransparency dependency property.</summary>
    public static readonly DependencyProperty AllowsTransparencyProperty = DependencyProperty.Register(
        nameof(AllowsTransparency),
        typeof(bool),
        typeof(Window),
        new FrameworkPropertyMetadata(false, (PropertyChangedCallback)null, static (d, value) => ((Window)d).CoerceAllowsTransparency(value)));

    /// <summary>Identifies the TaskbarItemInfo dependency property.</summary>
    public static readonly DependencyProperty TaskbarItemInfoProperty = DependencyProperty.Register(
        nameof(TaskbarItemInfo),
        typeof(TaskbarItemInfo),
        typeof(Window),
        new FrameworkPropertyMetadata(null, static (d, e) => ((Window)d).OnTaskbarItemInfoChanged(e)));

    /// <summary>Identifies the IsActive dependency property.</summary>
    public static readonly DependencyProperty IsActiveProperty = RegisterIsActive();

    /// <summary>Identifies the DpiChanged routed event.</summary>
    public static readonly RoutedEvent DpiChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(DpiChanged),
        RoutingStrategy.Bubble,
        typeof(DpiChangedEventHandler),
        typeof(Window));

    /// <summary>Stores the IsActive read-only property key.</summary>
    private static DependencyPropertyKey _isActiveKey;

    /// <summary>Stores the startup location.</summary>
    private WindowStartupLocation _windowStartupLocation;

    /// <summary>Stores the result of the dialog.</summary>
    private bool? _dialogResult;

    /// <summary>Records whether the window was opened with <see cref="ShowDialog"/>.</summary>
    private bool _showingAsDialog;

    /// <summary>Records whether <see cref="ContentRendered"/> was raised.</summary>
    private bool _contentRendered;

    /// <summary>Occurs when the window becomes the foreground window.</summary>
    public event EventHandler Activated;

    /// <summary>Occurs when the window stops being the foreground window.</summary>
    public event EventHandler Deactivated;

    /// <summary>Occurs after the window content has been rendered.</summary>
    public event EventHandler ContentRendered;

    /// <summary>Occurs when the window position changes.</summary>
    public event EventHandler LocationChanged;

    /// <summary>Occurs when the window state changes.</summary>
    public event EventHandler StateChanged;

    /// <summary>Occurs when the display DPI of the window changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF requires the canonical DpiChangedEventHandler delegate.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF requires the canonical DpiChangedEventHandler delegate.")]
    public event DpiChangedEventHandler DpiChanged
    {
        add => AddHandler(DpiChangedEvent, value);
        remove => RemoveHandler(DpiChangedEvent, value);
    }

    /// <summary>Gets or sets the window title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets whether the window appears above all non-topmost windows.</summary>
    public bool Topmost
    {
        get => (bool)GetValue(TopmostProperty);
        set => SetValue(TopmostProperty, value);
    }

    /// <summary>Gets or sets the position of the window's left edge.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double Left
    {
        get => (double)GetValue(LeftProperty);
        set => SetValue(LeftProperty, value);
    }

    /// <summary>Gets or sets the position of the window's top edge.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double Top
    {
        get => (double)GetValue(TopProperty);
        set => SetValue(TopProperty, value);
    }

    /// <summary>Gets or sets the window icon.</summary>
    public ImageSource Icon
    {
        get => (ImageSource)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Gets or sets how the user can resize the window.</summary>
    public ResizeMode ResizeMode
    {
        get => (ResizeMode)GetValue(ResizeModeProperty);
        set => SetValue(ResizeModeProperty, value);
    }

    /// <summary>Gets or sets the border style of the window.</summary>
    public WindowStyle WindowStyle
    {
        get => (WindowStyle)GetValue(WindowStyleProperty);
        set => SetValue(WindowStyleProperty, value);
    }

    /// <summary>Gets or sets whether the window sizes itself to fit its content.</summary>
    public SizeToContent SizeToContent
    {
        get => (SizeToContent)GetValue(SizeToContentProperty);
        set => SetValue(SizeToContentProperty, value);
    }

    /// <summary>Gets or sets whether the window has a taskbar button.</summary>
    public bool ShowInTaskbar
    {
        get => (bool)GetValue(ShowInTaskbarProperty);
        set => SetValue(ShowInTaskbarProperty, value);
    }

    /// <summary>Gets or sets whether the window is activated when first shown.</summary>
    public bool ShowActivated
    {
        get => (bool)GetValue(ShowActivatedProperty);
        set => SetValue(ShowActivatedProperty, value);
    }

    /// <summary>Gets or sets whether the client area supports transparency.</summary>
    /// <exception cref="InvalidOperationException">The window already has a native window.</exception>
    public bool AllowsTransparency
    {
        get => (bool)GetValue(AllowsTransparencyProperty);
        set => SetValue(AllowsTransparencyProperty, value);
    }

    /// <summary>Gets or sets the taskbar item information.</summary>
    public TaskbarItemInfo TaskbarItemInfo
    {
        get => (TaskbarItemInfo)GetValue(TaskbarItemInfoProperty);
        set => SetValue(TaskbarItemInfoProperty, value);
    }

    /// <summary>Gets whether the window is the active window.</summary>
    public bool IsActive => (bool)GetValue(IsActiveProperty);

    /// <summary>Gets or sets the position the window uses when it is first shown.</summary>
    /// <exception cref="InvalidEnumArgumentException">The value is not a defined location.</exception>
    [DefaultValue(WindowStartupLocation.Manual)]
    public WindowStartupLocation WindowStartupLocation
    {
        get => _windowStartupLocation;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(WindowStartupLocation));
            }

            _windowStartupLocation = value;
        }
    }

    /// <summary>Gets the size and location of the window before it was minimized or maximized, or an empty rectangle before the window is shown and after it is closed.</summary>
    public Rect RestoreBounds
    {
        get
        {
            VerifyAccess();
            return ComputeRestoreBounds();
        }
    }

    /// <summary>Gets or sets the dialog result of a window opened with <see cref="ShowDialog"/>.</summary>
    /// <exception cref="InvalidOperationException">The window was not opened with <see cref="ShowDialog"/>.</exception>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [TypeConverter(typeof(DialogResultConverter))]
    public bool? DialogResult
    {
        get => _dialogResult;
        set
        {
            VerifyAccess();
            if (!_showingAsDialog)
            {
                throw new InvalidOperationException("DialogResult can be set only for a window opened with ShowDialog.");
            }

            ApplyDialogResult(value);
        }
    }

    /// <summary>Gets the window that contains an element.</summary>
    /// <param name="dependencyObject">The element whose window is requested.</param>
    /// <returns>The containing window, or null when the element is not in a window.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dependencyObject"/> is null.</exception>
    public static Window GetWindow(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        for (var current = dependencyObject; current is not null; current = GetParentObject(current))
        {
            if (current is Window window)
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>Opens the window and returns only when it closes.</summary>
    /// <returns>The value of <see cref="DialogResult"/>.</returns>
    /// <exception cref="InvalidOperationException">The window is already visible or has been closed.</exception>
    public bool? ShowDialog()
    {
        VerifyAccess();
        if (IsVisible || _showingAsDialog)
        {
            throw new InvalidOperationException("ShowDialog cannot be called on a window that is already visible.");
        }

        _dialogResult = null;
        _showingAsDialog = true;
        EnsureDialogCommand();
        var frame = new DispatcherFrame();
        EventHandler stop = (_, _) => frame.Continue = false;
        Closed += stop;
        try
        {
            Show();
            if (!_closed && Application.CurrentOrNull?.IsApplicationShutdownAdmitted != true)
            {
                // Components on the thread, such as hosted interop, learn that the thread is modal while the dialog is shown.
                try
                {
                    Interop.ComponentDispatcher.PushModal();
                    Dispatcher.PushFrame(frame);
                }
                finally
                {
                    Interop.ComponentDispatcher.PopModal();
                }
            }
        }
        finally
        {
            Closed -= stop;
            _showingAsDialog = false;
        }

        return _dialogResult;
    }

    /// <summary>Hides the window without closing it.</summary>
    public void Hide()
    {
        VerifyAccess();
        if (_closed)
        {
            return;
        }

        Visibility = Visibility.Hidden;
        SetActive(false);
    }

    /// <summary>Attempts to bring the window to the foreground and activate it.</summary>
    /// <returns>True when the window was activated.</returns>
    public bool Activate()
    {
        VerifyAccess();
        if (_closed || _host is null || Visibility != Visibility.Visible)
        {
            return false;
        }

        SetActive(true);
        return true;
    }

    /// <summary>Starts an operating system move of the window; it does nothing when the platform host cannot move windows or no pointer press is in progress.</summary>
    public void DragMove()
    {
        VerifyAccess();
        _ = _host is RPF.Presentation.IWindowStateHost host && host.BeginNativeMove();
    }

    /// <summary>Raises the <see cref="Activated"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivated(EventArgs e) => Activated?.Invoke(this, e);

    /// <summary>Raises the <see cref="Deactivated"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDeactivated(EventArgs e) => Deactivated?.Invoke(this, e);

    /// <summary>Raises the <see cref="ContentRendered"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnContentRendered(EventArgs e) => ContentRendered?.Invoke(this, e);

    /// <summary>Raises the <see cref="LocationChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnLocationChanged(EventArgs e) => LocationChanged?.Invoke(this, e);

    /// <summary>Raises the <see cref="StateChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStateChanged(EventArgs e) => StateChanged?.Invoke(this, e);

    /// <summary>Raises the <see cref="Closing"/> event.</summary>
    /// <param name="e">The cancelable event data.</param>
    protected virtual void OnClosing(CancelEventArgs e) => Closing?.Invoke(this, e);

    /// <summary>Raises <see cref="DpiChanged"/> when the window is shown at another scale, for example after it moved to another output.</summary>
    /// <param name="oldDpi">The scale before the change.</param>
    /// <param name="newDpi">The scale after the change.</param>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) => RaiseEvent(new DpiChangedEventArgs(oldDpi, newDpi, DpiChangedEvent, this));

    /// <summary>Substitutes a fallback for an unset value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fallback">The fallback used when the value is not a number.</param>
    /// <returns>The value or the fallback.</returns>
    private static double Finite(double value, double fallback) => double.IsNaN(value) ? fallback : value;

    /// <summary>Registers the read-only IsActive property and retains its key.</summary>
    /// <returns>The IsActive property.</returns>
    private static DependencyProperty RegisterIsActive()
    {
        _isActiveKey = DependencyProperty.RegisterReadOnly(nameof(IsActive), typeof(bool), typeof(Window), new FrameworkPropertyMetadata(false));
        return _isActiveKey.DependencyProperty;
    }

    /// <summary>Gets the logical or visual parent used to find the containing window.</summary>
    /// <param name="current">The element.</param>
    /// <returns>The parent, or null.</returns>
    private static DependencyObject GetParentObject(DependencyObject current)
    {
        var parent = current is Visual visual ? VisualTreeHelper.GetParent(visual) : null;
        return parent ?? (current as FrameworkElement)?.Parent ?? (current as FrameworkContentElement)?.Parent;
    }

    /// <summary>Records the dialog result and closes the dialog when it changes.</summary>
    /// <param name="value">The new result.</param>
    private void ApplyDialogResult(bool? value)
    {
        if (_dialogResult == value)
        {
            return;
        }

        _dialogResult = value;
        Close();
    }

    /// <summary>Records an activation change and raises the matching event.</summary>
    /// <param name="active">Whether the window is active.</param>
    private void SetActive(bool active)
    {
        if (IsActive == active)
        {
            return;
        }

        SetValue(_isActiveKey, active);
        Application.CurrentOrNull?.NotifyWindowActivation(active);
        if (active)
        {
            OnActivated(EventArgs.Empty);
            return;
        }

        OnDeactivated(EventArgs.Empty);
    }

    /// <summary>Raises <see cref="ContentRendered"/> the first time the window is shown.</summary>
    private void NotifyContentRendered()
    {
        if (_contentRendered)
        {
            return;
        }

        _contentRendered = true;
        OnContentRendered(EventArgs.Empty);
    }
}
