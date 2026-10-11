// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Input;

/// <content>Resolves built-in control commands without reflection metadata.</content>
public sealed partial class CommandConverter
{
    /// <summary>Finds a public command on an exact built-in control owner.</summary>
    /// <param name="owner">The resolved owner type.</param>
    /// <param name="name">The public member name.</param>
    /// <returns>The control command, or null when it is not known.</returns>
    private static RoutedCommand? GetControlCommand(Type? owner, string name)
    {
        if (owner == typeof(ScrollBar))
        {
            return GetScrollBarCommand(name);
        }

        return owner == typeof(Slider) ? GetSliderCommand(name) : null;
    }

    /// <summary>Finds a public scroll-bar command field.</summary>
    /// <param name="name">The field name.</param>
    /// <returns>The command, or null when absent.</returns>
    private static RoutedCommand? GetScrollBarCommand(string name) => name switch
    {
        nameof(ScrollBar.LineUpCommand) => ScrollBar.LineUpCommand,
        nameof(ScrollBar.LineDownCommand) => ScrollBar.LineDownCommand,
        nameof(ScrollBar.LineLeftCommand) => ScrollBar.LineLeftCommand,
        nameof(ScrollBar.LineRightCommand) => ScrollBar.LineRightCommand,
        nameof(ScrollBar.PageUpCommand) => ScrollBar.PageUpCommand,
        nameof(ScrollBar.PageDownCommand) => ScrollBar.PageDownCommand,
        nameof(ScrollBar.PageLeftCommand) => ScrollBar.PageLeftCommand,
        nameof(ScrollBar.PageRightCommand) => ScrollBar.PageRightCommand,
        nameof(ScrollBar.ScrollToEndCommand) => ScrollBar.ScrollToEndCommand,
        nameof(ScrollBar.ScrollToHomeCommand) => ScrollBar.ScrollToHomeCommand,
        nameof(ScrollBar.ScrollToRightEndCommand) => ScrollBar.ScrollToRightEndCommand,
        nameof(ScrollBar.ScrollToLeftEndCommand) => ScrollBar.ScrollToLeftEndCommand,
        nameof(ScrollBar.ScrollToTopCommand) => ScrollBar.ScrollToTopCommand,
        nameof(ScrollBar.ScrollToBottomCommand) => ScrollBar.ScrollToBottomCommand,
        nameof(ScrollBar.ScrollToHorizontalOffsetCommand) => ScrollBar.ScrollToHorizontalOffsetCommand,
        nameof(ScrollBar.ScrollToVerticalOffsetCommand) => ScrollBar.ScrollToVerticalOffsetCommand,
        nameof(ScrollBar.DeferScrollToHorizontalOffsetCommand) => ScrollBar.DeferScrollToHorizontalOffsetCommand,
        nameof(ScrollBar.DeferScrollToVerticalOffsetCommand) => ScrollBar.DeferScrollToVerticalOffsetCommand,
        nameof(ScrollBar.ScrollHereCommand) => ScrollBar.ScrollHereCommand,
        _ => null,
    };

    /// <summary>Finds a public slider command property.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The command, or null when absent.</returns>
    private static RoutedCommand? GetSliderCommand(string name) => name switch
    {
        nameof(Slider.DecreaseLarge) => Slider.DecreaseLarge,
        nameof(Slider.DecreaseSmall) => Slider.DecreaseSmall,
        nameof(Slider.IncreaseLarge) => Slider.IncreaseLarge,
        nameof(Slider.IncreaseSmall) => Slider.IncreaseSmall,
        nameof(Slider.MaximizeValue) => Slider.MaximizeValue,
        nameof(Slider.MinimizeValue) => Slider.MinimizeValue,
        _ => null,
    };
}
