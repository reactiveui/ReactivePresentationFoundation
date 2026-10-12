// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides window behavior.</summary>
public partial class Window : Controls.ContentControl
{
    /// <summary>The initial client width before an explicit size is assigned.</summary>
    private const int DefaultClientWidth = 800;

    /// <summary>The initial client height before an explicit size is assigned.</summary>
    private const int DefaultClientHeight = 600;

    /// <summary>Stores owned windows.</summary>
    private readonly WindowCollection _ownedWindows = new();

    /// <summary>Stores the host.</summary>
    private RPF.Presentation.IWindowHost? _host;

    /// <summary>Stores the application that registered the window.</summary>
    private Application? _application;

    /// <summary>Stores the owning window.</summary>
    private Window? _owner;

    /// <summary>Stores whether close completed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="Window"/> class.</summary>
    public Window()
    {
        Width = DefaultClientWidth;
        Height = DefaultClientHeight;
        Invalidated += HandleInvalidated;
    }

    /// <summary>Notifies subscribers when the closed changes.</summary>
    public event EventHandler? Closed;

    /// <summary>Gets the windows owned by this window.</summary>
    public WindowCollection OwnedWindows => _ownedWindows;

    /// <summary>Gets or sets the owner that closes this window when it closes.</summary>
    public Window? Owner
    {
        get => _owner;
        set => SetOwner(value);
    }

    /// <summary>Gets or sets the title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the topmost.</summary>
    public bool Topmost
    {
        get => field;
        set
        {
            field = value;
            if (_host is null)
            {
                return;
            }

            _host.Topmost = value;
        }
    }

    /// <summary>Gets the native host.</summary>
    public object? NativeHost => _host;

    /// <summary>Gets the is visible.</summary>
    public bool IsVisible { get; private set; }

    /// <summary>Performs the show operation.</summary>
    public void Show()
    {
        VerifyAccess();
        if (_closed)
        {
            throw new InvalidOperationException("A closed window cannot be shown again.");
        }

        if (IsVisible)
        {
            return;
        }

        UpdateLayout();
        _host = (RPF.Presentation.PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Register a presentation host factory before showing a window.")).Create(this);
        try
        {
            _application = Application.CurrentOrNull;
            _application?.RegisterWindow(this);
            IsVisible = true;
            _host.Topmost = Topmost;
            _host.Show();
            if (!_closed)
            {
                SetPresentationConnected(true);
            }

            _host?.Invalidate();
        }
        catch
        {
            CloseForShutdown();
            throw;
        }
    }

    /// <summary>Performs the close operation.</summary>
    public void Close()
    {
        VerifyAccess();
        CloseCore(false);
    }

    /// <summary>Performs the set client size operation.</summary>
    /// <param name = "size">The size value.</param>
    public void SetClientSize(Size size)
    {
        Width = size.Width;
        Height = size.Height;
        UpdateLayout();
    }

    /// <summary>Performs the pump host operation.</summary>
    internal void PumpHost()
    {
        _host?.Pump();
        if (_host?.IsOpen != false)
        {
            return;
        }

        CloseForShutdown();
    }

    /// <summary>Closes regardless of cancellation during owner or application shutdown.</summary>
    internal void CloseForShutdown() => CloseCore(true);

    /// <summary>Draws the window background behind its content.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawRectangle(Background, null, new(0, 0, RenderSize.Width, RenderSize.Height));

    /// <summary>Closes the host and unregisters the completed window.</summary>
    /// <param name="force">Whether cancellation is ignored.</param>
    /// <param name="raiseClosing">Whether the closing event is raised.</param>
    private void CloseCore(bool force, bool raiseClosing = true)
    {
        VerifyAccess();
        if (_closed)
        {
            return;
        }

        if (!CanClose(force, raiseClosing))
        {
            return;
        }

        _closed = true;
        foreach (Window owned in _ownedWindows.Snapshot())
        {
            owned.CloseCore(true, false);
        }

        _owner?._ownedWindows.Remove(this);
        _owner = null;
        IsVisible = false;
        var host = _host;
        _host = null;
        host?.Dispose();
        SetPresentationConnected(false);
        Closed?.Invoke(this, EventArgs.Empty);
        var application = _application;
        _application = null;
        application?.UnregisterWindow(this);
    }

    /// <summary>Raises the cancellation event when requested.</summary>
    /// <param name="force">Whether cancellation is ignored.</param>
    /// <param name="raiseClosing">Whether the event is raised.</param>
    /// <returns>Whether close can continue.</returns>
    private bool CanClose(bool force, bool raiseClosing)
    {
        if (!raiseClosing)
        {
            return true;
        }

        var closing = new CancelEventArgs();
        Closing?.Invoke(this, closing);
        return force || !closing.Cancel;
    }

    /// <summary>Validates and records a window owner.</summary>
    /// <param name="value">The new owner.</param>
    private void SetOwner(Window? value)
    {
        VerifyAccess();
        value?.VerifyAccess();
        for (var ancestor = value; ancestor is not null; ancestor = ancestor._owner)
        {
            if (ReferenceEquals(ancestor, this))
            {
                throw new ArgumentException("Window ownership cannot contain a cycle.", nameof(value));
            }
        }

        if (value is { IsVisible: false })
        {
            throw new InvalidOperationException("An owner must be shown before ownership is assigned.");
        }

        _owner?._ownedWindows.Remove(this);
        _owner = value;
        _owner?._ownedWindows.Add(this);
    }

    /// <summary>Performs the handle invalidated operation.</summary>
    /// <param name = "sender">The sender value.</param>
    /// <param name = "args">The args value.</param>
    private void HandleInvalidated(object? sender, EventArgs args) => _host?.Invalidate();
}
