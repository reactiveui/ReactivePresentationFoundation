// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Provides command registrations for a nonvisual input element.</summary>
public partial class ContentElement
{
    /// <summary>Stores bindings only after the collection is requested.</summary>
    private Input.CommandBindingCollection? _commandBindings;

    /// <summary>Stores input bindings only after the collection is requested.</summary>
    private Input.InputBindingCollection? _inputBindings;

    /// <summary>Gets the command handlers associated with this element.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Input.CommandBindingCollection CommandBindings
    {
        get
        {
            VerifyAccess();
            return _commandBindings ??= new();
        }
    }

    /// <summary>Gets the gesture-to-command mappings associated with this element.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Input.InputBindingCollection InputBindings
    {
        get
        {
            VerifyAccess();
            Input.CommandManager.EnsureInitialized();
            return _inputBindings ??= new();
        }
    }

    /// <summary>Reports whether the existing input-binding collection should be serialized.</summary>
    /// <returns>Whether the collection contains any bindings.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInputBindings() => _inputBindings is { Count: > 0 };

    /// <summary>Reports whether the existing command-binding collection should be serialized.</summary>
    /// <returns>Whether the collection contains any bindings.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeCommandBindings() => _commandBindings is { Count: > 0 };

    /// <summary>Captures registered command bindings without creating an empty collection.</summary>
    /// <returns>The binding snapshot.</returns>
    internal Input.CommandBinding[] CaptureCommandBindings() => _commandBindings?.Snapshot() ?? [];

    /// <summary>Captures registered input bindings without creating an empty collection.</summary>
    /// <returns>The binding snapshot.</returns>
    internal Input.InputBinding[] CaptureInputBindings() => _inputBindings?.Snapshot() ?? [];
}
