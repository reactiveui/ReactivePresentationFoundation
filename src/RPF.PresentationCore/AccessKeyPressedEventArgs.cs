// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes an access key press and the element or scope it targets.</summary>
public class AccessKeyPressedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AccessKeyPressedEventArgs"/> class.</summary>
    public AccessKeyPressedEventArgs() => RoutedEvent = AccessKeyManager.AccessKeyPressedEvent;

    /// <summary>Initializes a new instance of the <see cref="AccessKeyPressedEventArgs"/> class.</summary>
    /// <param name="key">The pressed access key.</param>
    public AccessKeyPressedEventArgs(string key)
        : this() => Key = key;

    /// <summary>Gets the pressed access key.</summary>
    public string Key { get; }

    /// <summary>Gets or sets the scope in which the access key was pressed.</summary>
    public object Scope { get; set; }

    /// <summary>Gets or sets the element that the access key targets.</summary>
    public UIElement Target { get; set; }

    /// <summary>Invokes an <see cref="AccessKeyPressedEventHandler"/> with this event data.</summary>
    /// <param name="genericHandler">The handler to invoke, which must be an <see cref="AccessKeyPressedEventHandler"/>.</param>
    /// <param name="genericTarget">The target of the event.</param>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (AccessKeyPressedEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

/// <summary>Represents a method that handles an access key press.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The access key event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF AccessKeyPressedEventHandler delegate name.")]
public delegate void AccessKeyPressedEventHandler(object sender, AccessKeyPressedEventArgs e);

#nullable restore annotations
