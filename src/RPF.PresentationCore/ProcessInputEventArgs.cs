// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes an input item that the input manager is processing, and the inputs staged behind it.</summary>
public class ProcessInputEventArgs : NotifyInputEventArgs
{
    /// <summary>Stores the staged inputs waiting to be processed, in order.</summary>
    private readonly List<StagingAreaInputItem> _pending = [];

    /// <summary>Initializes a new instance of the <see cref="ProcessInputEventArgs"/> class.</summary>
    /// <param name="inputManager">The input manager that is processing the item.</param>
    /// <param name="stagingItem">The staged item being processed.</param>
    internal ProcessInputEventArgs(InputManager inputManager, StagingAreaInputItem stagingItem)
        : base(inputManager, stagingItem)
    {
    }

    /// <summary>Gets the next staged input without removing it.</summary>
    /// <returns>The next staged input, or null when none is waiting.</returns>
    public StagingAreaInputItem PeekInput() => _pending.Count == 0 ? null : _pending[0];

    /// <summary>Removes and returns the next staged input.</summary>
    /// <returns>The next staged input, or null when none is waiting.</returns>
    public StagingAreaInputItem PopInput()
    {
        if (_pending.Count == 0)
        {
            return null;
        }

        var next = _pending[0];
        _pending.RemoveAt(0);
        return next;
    }

    /// <summary>Stages a new input after the inputs already waiting.</summary>
    /// <param name="input">The input to stage.</param>
    /// <param name="promote">The staged item whose data the new item inherits, or null.</param>
    /// <returns>The staged item created for the input.</returns>
    public StagingAreaInputItem PushInput(InputEventArgs input, StagingAreaInputItem promote)
    {
        ArgumentNullException.ThrowIfNull(input);
        var item = new StagingAreaInputItem(input);
        if (promote is not null)
        {
            foreach (var key in promote.DataKeys)
            {
                item.SetData(key, promote.GetData(key));
            }
        }

        _pending.Add(item);
        return item;
    }

    /// <summary>Stages an existing item after the inputs already waiting.</summary>
    /// <param name="input">The item to stage.</param>
    /// <returns>The staged item.</returns>
    public StagingAreaInputItem PushInput(StagingAreaInputItem input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _pending.Add(input);
        return input;
    }
}

/// <summary>Represents a method that receives an input item during processing.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The processing data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF ProcessInputEventHandler delegate name.")]
public delegate void ProcessInputEventHandler(object sender, ProcessInputEventArgs e);

#nullable restore annotations
