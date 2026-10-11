// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using BenchmarkDotNet.Attributes;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures the translation of a key press that matches none of the gestures of the commands bound on an element.</summary>
public class KeyGestureBenchmarks
{
    /// <summary>The number of function keys the gestures cycle through.</summary>
    private const int FunctionKeys = 12;

    /// <summary>The element that owns the command bindings.</summary>
    private readonly Border _element = new();

    /// <summary>The key press raised on the element.</summary>
    private readonly KeyEventArgs _press = new(Key.A) { RoutedEvent = Keyboard.KeyDownEvent };

    /// <summary>Gets or sets the number of bound commands.</summary>
    [Params(40)]
    public int Commands { get; set; }

    /// <summary>Binds the commands and their gestures outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        for (var index = 0; index < Commands; index++)
        {
            var command = new RoutedCommand();
            _ = command.InputGestures.Add(new KeyGesture(Key.F1 + (index % FunctionKeys), ModifierKeys.Control));
            _ = _element.CommandBindings.Add(new(command, static (_, _) => { }, static (_, e) => e.CanExecute = true));
        }

        _ = PressUnmatchedKey();
    }

    /// <summary>Raises a key press that no gesture matches.</summary>
    /// <returns>Whether the press was handled, which it never is.</returns>
    [Benchmark]
    public bool PressUnmatchedKey()
    {
        _press.Handled = false;
        _element.RaiseEvent(_press);
        return _press.Handled;
    }
}
