// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides window behavior.</summary>
public class Window : Controls.ContentControl
{
    /// <summary>The initial client width before an explicit size is assigned.</summary>
    private const int DefaultClientWidth = 800;

    /// <summary>The initial client height before an explicit size is assigned.</summary>
    private const int DefaultClientHeight = 600;

    /// <summary>Stores the host.</summary>
    private RPF.Presentation.IWindowHost? _host;

    /// <summary>Initializes a new instance of the <see cref="Window"/> class.</summary>
    public Window()
    {
        Width = DefaultClientWidth;
        Height = DefaultClientHeight;
        Invalidated += HandleInvalidated;
    }

    /// <summary>Notifies subscribers when the closed changes.</summary>
    public event EventHandler? Closed;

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

    /// <summary>Gets whether the window has completed layout and opened its presentation host.</summary>
    public bool IsLoaded => IsVisible;

    /// <summary>Performs the show operation.</summary>
    public void Show()
    {
        VerifyAccess();
        if (IsVisible)
        {
            return;
        }

        UpdateLayout();
        _host = (RPF.Presentation.PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Register a presentation host factory before showing a window.")).Create(this);
        _host.Topmost = Topmost;
        _host.Show();
        IsVisible = true;
        _host.Invalidate();
    }

    /// <summary>Performs the close operation.</summary>
    public void Close()
    {
        VerifyAccess();
        if (!IsVisible && _host is null)
        {
            return;
        }

        IsVisible = false;
        var host = _host;
        _host = null;
        host?.Dispose();
        Closed?.Invoke(this, EventArgs.Empty);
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

        Close();
    }

    /// <summary>Performs the handle invalidated operation.</summary>
    /// <param name = "sender">The sender value.</param>
    /// <param name = "args">The args value.</param>
    private void HandleInvalidated(object? sender, EventArgs args) => _host?.Invalidate();
}
