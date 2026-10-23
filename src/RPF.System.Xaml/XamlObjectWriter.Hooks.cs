// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Dispatches overridable lifecycle hooks and completes nodes on disposal.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Raises the callback after initialization begins.</summary>
    /// <param name="value">The initialized object.</param>
    protected virtual void OnAfterBeginInit(object value)
    {
        if (_settings.AfterBeginInitHandler is null)
        {
            return;
        }

        var frame = Current;
        var args = frame is not null && ReferenceEquals(frame.Instance, value)
            ? new XamlObjectEventArgs(value, _baseUri ?? _settings.SourceBamlUri, frame.StartLineNumber, frame.StartLinePosition)
            : new XamlObjectEventArgs(value, _baseUri ?? _settings.SourceBamlUri, 0, 0);
        _settings.AfterBeginInitHandler(this, args);
    }

    /// <summary>Raises the callback before properties are assigned.</summary>
    /// <param name="value">The object receiving properties.</param>
    protected virtual void OnBeforeProperties(object value) => _settings.BeforePropertiesHandler?.Invoke(this, new XamlObjectEventArgs(value));

    /// <summary>Raises the callback after properties are assigned.</summary>
    /// <param name="value">The object receiving properties.</param>
    protected virtual void OnAfterProperties(object value) => _settings.AfterPropertiesHandler?.Invoke(this, new XamlObjectEventArgs(value));

    /// <summary>Raises the callback after initialization ends.</summary>
    /// <param name="value">The initialized object.</param>
    protected virtual void OnAfterEndInit(object value) => _settings.AfterEndInitHandler?.Invoke(this, new XamlObjectEventArgs(value));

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
            if (_deferredNodes is not null && !_deferredComplete)
            {
                throw WriterError("Cannot close an incomplete deferred member subtree.");
            }

            while (Current is not null)
            {
                CheckValueBoundary();
                if (Current.Member is not null)
                {
                    WriteEndMember();
                }
                else
                {
                    WriteEndObject();
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
}
