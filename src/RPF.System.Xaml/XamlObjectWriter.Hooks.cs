// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Dispatches overridable lifecycle hooks and completes nodes on disposal.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Whether node completion is running inside disposal.</summary>
    private bool _inDispose;

    /// <summary>Raises the callback after initialization begins.</summary>
    /// <param name="value">The initialized object.</param>
    protected virtual void OnAfterBeginInit(object value)
    {
        if (_initializationRuntime is null || _settings.AfterBeginInitHandler is null)
        {
            return;
        }

        var args = new XamlObjectEventArgs(value, _baseUri ?? _settings.SourceBamlUri, _startObjectLineNumber, _startObjectLinePosition);
        _settings.AfterBeginInitHandler(this, args);
    }

    /// <summary>Raises the callback before properties are assigned.</summary>
    /// <param name="value">The object receiving properties.</param>
    protected virtual void OnBeforeProperties(object value)
    {
        if (_initializationRuntime is null)
        {
            return;
        }

        _settings.BeforePropertiesHandler?.Invoke(this, new XamlObjectEventArgs(value));
    }

    /// <summary>Raises the callback after properties are assigned.</summary>
    /// <param name="value">The object receiving properties.</param>
    protected virtual void OnAfterProperties(object value)
    {
        if (_initializationRuntime is null)
        {
            return;
        }

        _settings.AfterPropertiesHandler?.Invoke(this, new XamlObjectEventArgs(value));
    }

    /// <summary>Raises the callback after initialization ends.</summary>
    /// <param name="value">The initialized object.</param>
    protected virtual void OnAfterEndInit(object value)
    {
        if (_initializationRuntime is null)
        {
            return;
        }

        _settings.AfterEndInitHandler?.Invoke(this, new XamlObjectEventArgs(value));
    }

    /// <summary>Allows an assignment handler to consume a property value.</summary>
    /// <param name="eventSender">The object receiving the property.</param>
    /// <param name="member">The assigned member.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the handler consumed the assignment.</returns>
    protected virtual bool OnSetValue(object eventSender, XamlMember member, object value)
    {
        if (_settings.XamlSetValueHandler is null)
        {
            return false;
        }

        var args = new XamlSetValueEventArgs(member, value);
        _settings.XamlSetValueHandler(eventSender, args);
        return args.Handled;
    }

    /// <summary>Completes outstanding nodes and releases the writer.</summary>
    /// <param name="disposing">Whether managed resources are being released.</param>
    protected override void Dispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            _inDispose = true;
            if (_deferredNodes is not null && !_deferredComplete)
            {
                throw WriterError("Cannot close an incomplete deferred member subtree.");
            }

            if (_scopeDepth > 1 || Current.Type is not null)
            {
                while (_scopeDepth > 0)
                {
                    if (Current.Member is not null)
                    {
                        WriteEndMember();
                    }

                    WriteEndObject();
                }
            }

            _initializationRuntime = null;
        }
        finally
        {
            base.Dispose(disposing);
            _inDispose = false;
        }
    }
}
