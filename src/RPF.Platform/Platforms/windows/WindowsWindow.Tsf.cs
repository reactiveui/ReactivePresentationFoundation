// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Text Services Framework part of a Win32 window, which is off unless the application opts in and which leaves the IMM32 path as the fallback.</summary>
internal sealed unsafe partial class WindowsWindow
{
    /// <summary>The name of the <see cref="AppContext"/> switch that turns the Text Services Framework text store on.</summary>
    internal const string TextServicesSwitch = "RPF.Platform.UseTextServicesFramework";

    /// <summary>Stores the text services of the window, or null while they are off or unavailable.</summary>
    private TsfSession? _tsf;

    /// <summary>Stores the thread manager of the window, which the session uses.</summary>
    private ITsfApi? _tsfApi;

    /// <summary>Stores whether creating the session failed, so that it is not tried again.</summary>
    private bool _tsfFailed;

    /// <summary>Gets or sets the factory of the thread manager, which tests replace.</summary>
    internal static Func<ITsfApi?> TsfApiFactory { get; set; } = static () => Win32TsfApi.Create();

    /// <summary>Gets a value indicating whether the application turned the text store on.</summary>
    internal static bool IsTextServicesEnabled => AppContext.TryGetSwitch(TextServicesSwitch, out var enabled) && enabled;

    /// <summary>Gets the text services of the window, or null.</summary>
    internal TsfSession? TextServices => _tsf;

    /// <summary>Asks the text services whether the selection can be reconverted, and starts the reconversion.</summary>
    /// <param name="reconvert">Whether to start the reconversion, or only to ask.</param>
    /// <returns>True when the text services can reconvert the selection; false when they are off.</returns>
    internal bool ReconvertSelection(bool reconvert) => _tsf?.QueryReconversion(reconvert) ?? false;

    /// <summary>Starts or stops the text services as the focused control asks.</summary>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    private void UpdateTextServices(bool enabled)
    {
        if (_tsf is null && enabled && !_tsfFailed && IsTextServicesEnabled)
        {
            StartTextServices();
        }

        _tsf?.SetEnabled(enabled, false);
    }

    /// <summary>Creates the session of the window.</summary>
    private void StartTextServices()
    {
        _tsfApi = TsfApiFactory();
        _tsf = _tsfApi is null ? null : TsfSession.TryCreate(_tsfApi, Handle, (input) => _imeDecoder.Enqueue(in input), ClientToScreen, ClientArea);
        if (_tsf is not null)
        {
            return;
        }

        _tsfFailed = true;
        _tsfApi?.Dispose();
        _tsfApi = null;
    }

    /// <summary>Ends the text services of the window.</summary>
    private void StopTextServices()
    {
        _tsf?.Dispose();
        _tsfApi?.Dispose();
        _tsf = null;
        _tsfApi = null;
    }

    /// <summary>Converts a rectangle of the client area to screen pixels.</summary>
    /// <param name="client">The rectangle in client pixels.</param>
    /// <returns>The rectangle in screen pixels.</returns>
    private NativeRect ClientToScreen(NativeRect client)
    {
        NativePoint origin = default;
        _ = UnsafeNativeMethods.ClientToScreen(Handle, &origin);
        return new() { Left = client.Left + origin.X, Top = client.Top + origin.Y, Right = client.Right + origin.X, Bottom = client.Bottom + origin.Y };
    }

    /// <summary>Gets the client area of the window in screen pixels.</summary>
    /// <returns>The client area.</returns>
    private NativeRect ClientArea()
    {
        NativeRect area = default;
        _ = UnsafeNativeMethods.GetClientRect(Handle, &area);
        return ClientToScreen(area);
    }
}
