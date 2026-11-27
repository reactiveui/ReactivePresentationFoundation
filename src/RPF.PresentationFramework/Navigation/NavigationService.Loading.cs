// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Navigation/NavigationService.cs.
using System.Net;
using System.Runtime.ExceptionServices;
using System.Windows.Documents;
using System.Windows.Threading;

namespace System.Windows.Navigation;

/// <summary>Content loading of <see cref="NavigationService"/>: compiled roots, resources, files and web documents.</summary>
public sealed partial class NavigationService
{
    /// <summary>Creates the web request that fetches a destination.</summary>
    /// <param name="destination">The destination.</param>
    /// <returns>The request, or null when none can be created for the URI.</returns>
    private static WebRequest? CreateRequest(NavigationDestination destination)
    {
        try
        {
            return XpsWebRequestHelper.CreateRequest(destination.Resolved);
        }
        catch (Exception exception) when (exception is NotSupportedException or ArgumentException or UriFormatException)
        {
            return null;
        }
    }

    /// <summary>Loads the content of a resolved destination and completes the navigation, or starts the web request that completes it.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <returns><see langword="true"/> when the navigation completed or is pending.</returns>
    private bool LoadDestination(PendingNavigation navigation) =>
        navigation.Target.Kind == NavigationDestinationKind.Web ? BeginWebLoad(navigation) : LoadLocalDestination(navigation);

    /// <summary>Loads a destination that is read from the application, the site of origin or a file.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <returns><see langword="true"/> when the content was loaded or the failure was handled.</returns>
    private bool LoadLocalDestination(PendingNavigation navigation)
    {
        WebResponse? response = null;
        long length = 0;
        object content;
        try
        {
            content = NavigationContentLoader.LoadLocal(navigation.Target, _sandboxExternalContent, out response, out length);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return HandleFailure(navigation, response, exception);
        }

        RaiseProgress(navigation.Shown, length);
        CompleteLoad(navigation, content, response);
        return true;
    }

    /// <summary>Commits the journal and presents loaded content.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <param name="content">The loaded content.</param>
    /// <param name="response">The response that delivered the content, or null.</param>
    private void CompleteLoad(PendingNavigation navigation, object content, WebResponse? response)
    {
        CommitJournal(navigation.Mode, navigation.JournalTarget, navigation.StateToSave);
        Present(navigation.Shown, content, navigation.ExtraData, navigation.Mode, GetReplayState(navigation.Mode, navigation.JournalTarget), navigation.Target, response);
    }

    /// <summary>Raises <see cref="NavigationProgress"/> for content that was read completely.</summary>
    /// <param name="uri">The URI shown to the application.</param>
    /// <param name="length">The length of the content in bytes, or a negative value when unknown.</param>
    private void RaiseProgress(Uri uri, long length)
    {
        var bytes = Math.Max(length, 0);
        NavigationProgress?.Invoke(_host.Element, new(uri, bytes, bytes, _host.Element));
        Application.ForwardNavigationProgress(_host.Element, new(uri, bytes, bytes, _host.Element));
    }

    /// <summary>Raises <see cref="NavigationFailed"/> and throws the failure when no handler handled it.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <param name="response">The response received before the failure, or null.</param>
    /// <param name="exception">The failure.</param>
    /// <returns>False when a handler handled the failure.</returns>
    private bool HandleFailure(PendingNavigation navigation, WebResponse? response, Exception exception)
    {
        response ??= (exception as WebException)?.Response;
        var element = _host.Element;
        var failure = new NavigationFailedEventArgs(navigation.Shown, navigation.ExtraData, element, navigation.Request, response, exception);
        NavigationFailed?.Invoke(element, failure);
        Application.ForwardNavigationFailed(element, failure);
        response?.Close();
        if (failure.Handled)
        {
            return false;
        }

        ExceptionDispatchInfo.Capture(exception).Throw();
        return false;
    }

    /// <summary>Starts fetching a web destination; the navigation completes on the dispatcher of the navigator.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <returns><see langword="true"/> when the request is pending.</returns>
    private bool BeginWebLoad(PendingNavigation navigation)
    {
        if (navigation.Request is null)
        {
            return HandleFailure(navigation, null, new NotSupportedException($"Navigation to '{navigation.Target.Resolved}' is not supported."));
        }

        _pending = navigation;
        var dispatcher = _host.Element.Dispatcher;
        var sandbox = _sandboxExternalContent;
        _ = Task.Run(() => FetchWeb(navigation, dispatcher, sandbox));
        return true;
    }

    /// <summary>Gets the response of a web request and reads XAML content, then hands the result to the navigator's dispatcher.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <param name="dispatcher">The dispatcher of the navigator.</param>
    /// <param name="sandbox">Whether XAML is shown in a browser instead of being parsed.</param>
    private void FetchWeb(PendingNavigation navigation, Dispatcher dispatcher, bool sandbox)
    {
        WebResponse? response = null;
        MemoryStream? body = null;
        Exception? error = null;
        var kind = NavigationContentKind.Unknown;
        try
        {
            response = XpsWebRequestHelper.GetResponse(navigation.Request!);
            kind = NavigationContentLoader.ClassifyContentType(response.ContentType);
            if (kind == NavigationContentKind.Baml || (kind == NavigationContentKind.Xaml && !sandbox))
            {
                body = new();
                using var stream = response.GetResponseStream();
                stream.CopyTo(body);
                body.Position = 0;
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            error = exception;
        }

        _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, () => CompleteWeb(navigation, response, kind, body, error));
    }

    /// <summary>Completes a web navigation on the dispatcher of the navigator.</summary>
    /// <param name="navigation">The navigation parameters.</param>
    /// <param name="response">The response, or null when the request failed.</param>
    /// <param name="kind">The kind of the content.</param>
    /// <param name="body">The content of XAML responses.</param>
    /// <param name="error">The failure of the request, or null.</param>
    private void CompleteWeb(PendingNavigation navigation, WebResponse? response, NavigationContentKind kind, MemoryStream? body, Exception? error)
    {
        if (!ReferenceEquals(_pending, navigation))
        {
            response?.Close();
            return;
        }

        _pending = null;
        object content;
        try
        {
            if (error is not null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            content = NavigationContentLoader.Convert(body ?? Stream.Null, kind, navigation.Target, null, _sandboxExternalContent);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _ = HandleFailure(navigation, response, exception);
            return;
        }

        RaiseProgress(navigation.Shown, response!.ContentLength);
        CompleteLoad(navigation, content, response);
    }

    /// <summary>Stops the web request that is pending and raises <see cref="NavigationStopped"/>.</summary>
    /// <param name="navigation">The pending navigation.</param>
    private void CancelPending(PendingNavigation navigation)
    {
        _pending = null;
        navigation.Request?.Abort();
        var element = _host.Element;
        NavigationStopped?.Invoke(element, new(navigation.Shown, _content, navigation.ExtraData, null, element, true));
        Application.ForwardNavigationStopped(element, new(navigation.Shown, _content, navigation.ExtraData, null, element, true));
    }
}
