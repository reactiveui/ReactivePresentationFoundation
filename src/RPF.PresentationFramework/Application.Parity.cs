// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Windows.Navigation;
using System.Windows.Resources;
using System.Windows.Threading;

namespace System.Windows;

/// <summary>Resource streams, cookies, theme mode and lifecycle notifications for <see cref="Application"/>.</summary>
public partial class Application
{
    /// <summary>The content type used when none can be inferred.</summary>
    private const string DefaultContentType = "application/octet-stream";

    /// <summary>The marker that separates an assembly name from a resource path in a pack URI.</summary>
    private const string ComponentMarker = ";component/";

    /// <summary>The client used for remote streams.</summary>
    private static readonly HttpClient RemoteClient = new();

    /// <summary>Synchronizes access to the process-wide resource assembly.</summary>
    private static readonly Lock ResourceAssemblyGate = new();

    /// <summary>The assembly that owns the application resources.</summary>
    private static Assembly _resourceAssembly;

    /// <summary>The application-scoped property bag.</summary>
    private Hashtable _properties;

    /// <summary>Whether the application is currently the active application.</summary>
    private bool _isActive;

    /// <summary>The activation subscribers.</summary>
    private EventHandler _activated;

    /// <summary>The deactivation subscribers.</summary>
    private EventHandler _deactivated;

    /// <summary>The unhandled dispatcher exception subscribers.</summary>
    private DispatcherUnhandledExceptionEventHandler _dispatcherUnhandledException;

    /// <summary>Occurs when the application becomes the foreground application.</summary>
    public event EventHandler Activated
    {
        add => _activated += value;
        remove => _activated -= value;
    }

    /// <summary>Occurs when the application stops being the foreground application.</summary>
    public event EventHandler Deactivated
    {
        add => _deactivated += value;
        remove => _deactivated -= value;
    }

    /// <summary>Occurs when an exception is thrown by the application but not handled.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares DispatcherUnhandledException with the canonical delegate.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares DispatcherUnhandledException with the canonical delegate.")]
    public event DispatcherUnhandledExceptionEventHandler DispatcherUnhandledException
    {
        add => _dispatcherUnhandledException += value;
        remove => _dispatcherUnhandledException -= value;
    }

    /// <summary>Occurs when navigation to a fragment starts.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event FragmentNavigationEventHandler FragmentNavigation;

    /// <summary>Occurs when content that was navigated to has been loaded.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event LoadCompletedEventHandler LoadCompleted;

    /// <summary>Occurs when content has been found and is being rendered.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event NavigatedEventHandler Navigated;

    /// <summary>Occurs when a new navigation is requested.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event NavigatingCancelEventHandler Navigating;

    /// <summary>Occurs when an error is raised while navigating.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event NavigationFailedEventHandler NavigationFailed;

    /// <summary>Occurs periodically during a download to report progress.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event NavigationProgressEventHandler NavigationProgress;

    /// <summary>Occurs when the StopLoading method is called, or when a new navigation is requested while the current one is in progress.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares the navigation events with their canonical delegates.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares the navigation events with their canonical delegates.")]
    public event NavigationStoppedEventHandler NavigationStopped;

    /// <summary>Gets or sets the assembly that provides the application resources.</summary>
    /// <exception cref="InvalidOperationException">A different assembly was already selected, or the process has an entry assembly.</exception>
    public static Assembly ResourceAssembly
    {
        get
        {
            lock (ResourceAssemblyGate)
            {
                return _resourceAssembly ??= Assembly.GetEntryAssembly();
            }
        }
        set
        {
            lock (ResourceAssemblyGate)
            {
                if (ReferenceEquals(_resourceAssembly, value))
                {
                    return;
                }

                if (_resourceAssembly is not null || Assembly.GetEntryAssembly() is not null)
                {
                    throw new InvalidOperationException("The resource assembly can only be set when no entry assembly exists.");
                }

                _resourceAssembly = value;
                BaseUriHelper.ResourceAssembly = value;
            }
        }
    }

    /// <summary>Gets a collection of application-scoped properties.</summary>
    public IDictionary Properties => _properties ??= [];

    /// <summary>Loads the root element of a compiled or loose XAML resource.</summary>
    /// <param name="resourceLocator">The resource location.</param>
    /// <returns>The root element.</returns>
    public static object LoadComponent(Uri resourceLocator)
    {
        ArgumentNullException.ThrowIfNull(resourceLocator);
        if (resourceLocator.IsAbsoluteUri)
        {
            throw new ArgumentException("An absolute URI is not allowed; use a URI relative to the application.", nameof(resourceLocator));
        }

        var root = Navigation.NavigationContentLoader.LoadLocal(Navigation.NavigationDestination.Resolve(resourceLocator, null), false, out var response, out _);
        response?.Close();
        return root;
    }

    /// <summary>Gets a stream for a content file that is deployed beside the application.</summary>
    /// <param name="uriContent">The content location.</param>
    /// <returns>The stream, or null when the file does not exist.</returns>
    public static StreamResourceInfo GetContentStream(Uri uriContent)
    {
        ArgumentNullException.ThrowIfNull(uriContent);
        var path = Path.Combine(AppContext.BaseDirectory, ResourcePath(uriContent));
        return File.Exists(path) ? new(File.OpenRead(path), ContentTypeOf(path)) : null;
    }

    /// <summary>Gets a stream for a resource that is embedded in the resource assembly.</summary>
    /// <param name="uriResource">The resource location.</param>
    /// <returns>The stream, or null when the resource does not exist.</returns>
    public static StreamResourceInfo GetResourceStream(Uri uriResource)
    {
        ArgumentNullException.ThrowIfNull(uriResource);
        var assembly = ResourceAssembly;
        if (assembly is null)
        {
            return null;
        }

        var path = ResourcePath(uriResource);
        var dotted = path.Replace('/', '.');
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (string.Equals(name, path, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, dotted, StringComparison.OrdinalIgnoreCase)
                || name.EndsWith('.' + dotted, StringComparison.OrdinalIgnoreCase))
            {
                return new(assembly.GetManifestResourceStream(name), ContentTypeOf(path));
            }
        }

        return null;
    }

    /// <summary>Gets a stream for a resource at the site of origin or a remote location.</summary>
    /// <param name="uriRemote">The location.</param>
    /// <returns>The stream, or null when a relative file does not exist.</returns>
    public static StreamResourceInfo GetRemoteStream(Uri uriRemote)
    {
        ArgumentNullException.ThrowIfNull(uriRemote);
        if (uriRemote.IsAbsoluteUri && Navigation.NavigationDestination.Resolve(uriRemote, null) is { Kind: Navigation.NavigationDestinationKind.SiteOfOrigin } siteOfOrigin)
        {
            var siteFile = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, siteOfOrigin.Path));
            return File.Exists(siteFile) ? new(File.OpenRead(siteFile), ContentTypeOf(siteFile)) : null;
        }

        if (!uriRemote.IsAbsoluteUri || uriRemote.IsFile)
        {
            return uriRemote.IsAbsoluteUri
                ? new(File.OpenRead(uriRemote.LocalPath), ContentTypeOf(uriRemote.LocalPath))
                : GetContentStream(uriRemote);
        }

        using HttpRequestMessage request = new(HttpMethod.Get, uriRemote);
        var response = RemoteClient.Send(request, HttpCompletionOption.ResponseHeadersRead);
        _ = response.EnsureSuccessStatusCode();
        return new(response.Content.ReadAsStream(), response.Content.Headers.ContentType?.ToString() ?? DefaultContentType);
    }

    /// <summary>Gets the cookie header for a URI from the Internet settings of Windows (WinInet), or from the in-process cookie store where there is no such provider.</summary>
    /// <param name="uri">The absolute URI.</param>
    /// <returns>The cookie string, or null when none is stored.</returns>
    public static string GetCookie(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return MS.Internal.WebSettings.GetCookie(uri);
    }

    /// <summary>Stores a cookie for a URI in the Internet settings of Windows (WinInet), or in the in-process cookie store where there is no such provider.</summary>
    /// <param name="uri">The absolute URI.</param>
    /// <param name="value">The cookie string.</param>
    public static void SetCookie(Uri uri, string value)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(value);
        _ = MS.Internal.WebSettings.SetCookie(uri, value, null);
    }

    /// <summary>Forwards a fragment navigation to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardFragmentNavigation(DependencyObject host, FragmentNavigationEventArgs e) => NavigationTarget(host)?.OnFragmentNavigation(e);

    /// <summary>Forwards a load completion to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardLoadCompleted(DependencyObject host, NavigationEventArgs e) => NavigationTarget(host)?.OnLoadCompleted(e);

    /// <summary>Forwards a completed navigation to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardNavigated(DependencyObject host, NavigationEventArgs e) => NavigationTarget(host)?.OnNavigated(e);

    /// <summary>Forwards a starting navigation to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardNavigating(DependencyObject host, NavigatingCancelEventArgs e) => NavigationTarget(host)?.OnNavigating(e);

    /// <summary>Forwards a navigation failure to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardNavigationFailed(DependencyObject host, NavigationFailedEventArgs e) => NavigationTarget(host)?.OnNavigationFailed(e);

    /// <summary>Forwards download progress to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardNavigationProgress(DependencyObject host, NavigationProgressEventArgs e) => NavigationTarget(host)?.OnNavigationProgress(e);

    /// <summary>Forwards a stopped navigation to the application when the host is its navigation window.</summary>
    /// <param name="host">The navigating element.</param>
    /// <param name="e">The event data.</param>
    internal static void ForwardNavigationStopped(DependencyObject host, NavigationEventArgs e) => NavigationTarget(host)?.OnNavigationStopped(e);

    /// <summary>Updates the application activation state after a window changed its activation.</summary>
    /// <param name="windowActive">Whether the window became active.</param>
    internal void NotifyWindowActivation(bool windowActive)
    {
        if (ParkingWindow != 0)
        {
            return;
        }

        if (windowActive)
        {
            if (_isActive)
            {
                return;
            }

            _isActive = true;
            OnActivated(EventArgs.Empty);
            return;
        }

        foreach (Window window in Windows)
        {
            if (window.IsActive)
            {
                return;
            }
        }

        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        OnDeactivated(EventArgs.Empty);
    }

    /// <summary>Raises <see cref="Activated"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnActivated(EventArgs e) => _activated?.Invoke(this, e);

    /// <summary>Raises <see cref="Deactivated"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDeactivated(EventArgs e) => _deactivated?.Invoke(this, e);

    /// <summary>Raises <see cref="FragmentNavigation"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnFragmentNavigation(FragmentNavigationEventArgs e) => FragmentNavigation?.Invoke(this, e);

    /// <summary>Raises <see cref="LoadCompleted"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnLoadCompleted(NavigationEventArgs e) => LoadCompleted?.Invoke(this, e);

    /// <summary>Raises <see cref="Navigated"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnNavigated(NavigationEventArgs e) => Navigated?.Invoke(this, e);

    /// <summary>Raises <see cref="Navigating"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnNavigating(NavigatingCancelEventArgs e) => Navigating?.Invoke(this, e);

    /// <summary>Raises <see cref="NavigationFailed"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnNavigationFailed(NavigationFailedEventArgs e) => NavigationFailed?.Invoke(this, e);

    /// <summary>Raises <see cref="NavigationProgress"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnNavigationProgress(NavigationProgressEventArgs e) => NavigationProgress?.Invoke(this, e);

    /// <summary>Raises <see cref="NavigationStopped"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnNavigationStopped(NavigationEventArgs e) => NavigationStopped?.Invoke(this, e);

    /// <summary>Resolves the application that mirrors the navigation events of a host.</summary>
    /// <param name="host">The navigating element.</param>
    /// <returns>The current application for a navigation window host; otherwise null.</returns>
    private static Application NavigationTarget(DependencyObject host) => host is NavigationWindow ? CurrentOrNull : null;

    /// <summary>Converts a resource URI into a relative path.</summary>
    /// <param name="uri">The resource URI.</param>
    /// <returns>The relative path without a leading slash.</returns>
    private static string ResourcePath(Uri uri)
    {
        var path = uri.IsAbsoluteUri ? uri.AbsolutePath : uri.OriginalString;
        path = Uri.UnescapeDataString(path);
        var marker = path.IndexOf(ComponentMarker, StringComparison.OrdinalIgnoreCase);
        if (marker >= 0)
        {
            path = path[(marker + ComponentMarker.Length)..];
        }

        return path.TrimStart('/', '\\');
    }

    /// <summary>Infers a content type from a file name.</summary>
    /// <param name="path">The file name or path.</param>
    /// <returns>The content type.</returns>
    private static string ContentTypeOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xaml" => "application/xaml+xml",
        ".xml" => "text/xml",
        ".txt" => "text/plain",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        _ => DefaultContentType,
    };

    /// <summary>Forwards a dispatcher exception to the application subscribers.</summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="e">The event data.</param>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) => _dispatcherUnhandledException?.Invoke(this, e);
}
