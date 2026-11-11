// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Provides WPF-specific entry points for loading XAML node readers.</summary>
[SuppressMessage("Naming", "RCS1047", Justification = "WPF exposes LoadAsync and CancelAsync with these exact names.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF exposes LoadAsync and CancelAsync with these exact names.")]
public partial class XamlReader
{
    /// <summary>Tracks the dispatcher operation that will raise the pending completion event.</summary>
    private DispatcherOperation _pendingCompletion;

    /// <summary>Raised when an asynchronous load completes or is canceled.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes AsyncCompletedEventHandler.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes AsyncCompletedEventHandler.")]
    public event AsyncCompletedEventHandler LoadCompleted;

    /// <summary>Loads XAML from a stream and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream) => LoadAsync(stream, null, false);

    /// <summary>Loads XAML from a stream, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, bool useRestrictiveXamlReader) => LoadAsync(stream, null, useRestrictiveXamlReader);

    /// <summary>Loads XAML from an XML reader and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(XmlReader reader) => LoadAsync(reader, false);

    /// <summary>Loads XAML from an XML reader, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="reader">The XML reader containing XAML.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(XmlReader reader, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return Complete(() => Load(reader, useRestrictiveXamlReader));
    }

    /// <summary>Loads XAML from a stream using parser context information and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, ParserContext parserContext) => LoadAsync(stream, parserContext, false);

    /// <summary>Loads XAML from a stream using parser context information, optionally restricted, and raises <see cref="LoadCompleted"/> when finished.</summary>
    /// <param name="stream">The stream containing XAML.</param>
    /// <param name="parserContext">The parser context, or null to use defaults.</param>
    /// <param name="useRestrictiveXamlReader">Whether to block types outside the safe allow list.</param>
    /// <returns>The root object.</returns>
    public object LoadAsync(Stream stream, ParserContext parserContext, bool useRestrictiveXamlReader)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return Complete(() => Load(stream, parserContext, useRestrictiveXamlReader));
    }

    /// <summary>Cancels a pending asynchronous load so that completion reports cancellation.</summary>
    public void CancelAsync()
    {
        var pending = _pendingCompletion;
        _pendingCompletion = null;
        if (pending is null)
        {
            return;
        }

        _ = pending.Abort();
        LoadCompleted?.Invoke(this, new(null, true, null));
    }

    /// <summary>Loads synchronously and schedules the completion notification on the current dispatcher.</summary>
    /// <param name="load">The load operation.</param>
    /// <returns>The loaded root object.</returns>
    private object Complete(Func<object> load)
    {
        var root = load();
        _pendingCompletion = Dispatcher.CurrentDispatcher.BeginInvoke(
            () =>
            {
                _pendingCompletion = null;
                LoadCompleted?.Invoke(this, new(null, false, null));
            },
            DispatcherPriority.Background);
        return root;
    }
}
