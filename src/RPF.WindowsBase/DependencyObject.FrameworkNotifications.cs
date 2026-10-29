// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies exact accepted metadata delivery without granting continuation or mutation rights.</summary>
public partial class DependencyObject
{
    /// <summary>Retains only the metadata callback currently executing on this thread.</summary>
    [ThreadStatic]
    private static ValuePublicationPhase? _deliveringFrameworkNotification;

    /// <summary>Preserves historical delivery and restores the enclosing delivery even after callback failure.</summary>
    /// <param name="change">The actual accepted changed value.</param>
    /// <param name="phase">The exact accepting publication, independent of its later validity.</param>
    private void NotifyAcceptedFrameworkMetadata(DependencyPropertyChangedEventArgs change, ValuePublicationPhase? phase)
    {
        var previous = _deliveringFrameworkNotification;
        _deliveringFrameworkNotification = phase;
        try
        {
            change.Property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
        }
        finally
        {
            _deliveringFrameworkNotification = previous;
        }
    }
}
